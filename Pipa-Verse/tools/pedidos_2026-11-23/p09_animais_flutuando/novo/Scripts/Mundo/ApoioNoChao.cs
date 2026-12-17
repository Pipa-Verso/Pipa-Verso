using UnityEngine;

namespace PipaVerse
{
    /// <summary>
    /// 23/11/2026 (P09): o corpo VISÍVEL de um bicho apoiado no chão real pela física única do mundo (<see cref="ChaoMundo"/>).
    /// A raiz continua com quem a move (NavMeshAgent, passeio próprio do gato/galinha); só o modelo (filho) sobe/desce até as patas
    /// encostarem no chão de verdade e inclina com a rampa (≤ 20°). Os clipes aprovados no Blender têm as patas na altura da raiz
    /// (chão z = 0, inclusive deitado), então raiz visual no chão = patas no chão.
    /// Regras que a foto da capivara mostrou que faltavam:
    ///  • roda TODO quadro e também PARADO: o raio é refeito quando o bicho anda 1 cm ou a cada <see cref="QUADROS_PARADO"/> quadros
    ///    (o colisor do setor pode carregar depois que o bicho nasceu) — nunca congela;
    ///  • não depende do Animator nem do LOD (Animator desligado/culling não para isto);
    ///  • no ar cai com a gravidade até encostar; abaixo do chão sobe na hora;
    ///  • sem colisor nenhum embaixo (setor ainda não carregado) fica onde está e tenta de novo.
    /// </summary>
    [DefaultExecutionOrder(10040)]   // depois da IA e do NavMeshAgent; antes do PesNoChaoNpc (10050)
    public class ApoioNoChao : MonoBehaviour
    {
        /// <summary>Quadros entre dois raios com o bicho parado.</summary>
        public static int QUADROS_PARADO = 15;

        Transform visual;
        Vector3 baseLocalPos; Quaternion baseLocalRot;
        bool inclinar; float meioComprimento;
        float yVis, vy; bool iniciado;
        Quaternion inclinacao = Quaternion.identity;
        Vector3 raioDe; int raioQuadro = -9999;
        float chaoY; Vector3 chaoNormal = Vector3.up; bool temChao;

        /// <summary>Último chão achado (m) e se havia colisor embaixo — lidos pelo censo.</summary>
        public float ChaoY => chaoY;
        public bool TemChao => temChao;
        /// <summary>Altura da raiz do modelo acima do chão real (m; 0 = apoiado). NaN sem chão.</summary>
        public float Folga => temChao && visual != null ? visual.position.y - chaoY : float.NaN;
        public Transform Visual => visual;

        /// <summary>
        /// Liga ao modelo <paramref name="modelo"/> (filho da raiz). <paramref name="quadrupede"/>: inclina com a rampa medindo o chão
        /// na frente e atrás (<paramref name="comprimento"/> m de corpo).
        /// </summary>
        public ApoioNoChao Usar(Transform modelo, bool quadrupede, float comprimento)
        {
            visual = modelo; inclinar = quadrupede; meioComprimento = Mathf.Max(0.05f, comprimento * 0.5f);
            baseLocalPos = modelo.localPosition; baseLocalRot = modelo.localRotation;
            iniciado = false; raioQuadro = -9999;
            AcharPatas();
            return this;
        }

        // ------------------------------------------------------------------ 24/11/2026 (P09, Play: quati/tatu/cão em rampa e chão
        // irregular com 3–12 cm de folga e até −7 cm enterrado medindo SÓ pelo centro): cada PATA mede o chão embaixo dela; a pata mais
        // baixa em relação ao chão dela encosta na malha (como o PesNoChaoNpc faz com os pés das pessoas). Patas = em cada quadrante do
        // corpo (frente/trás × esquerda/direita) o osso mais baixo na pose de repouso (chão z = 0 no Blender), sem rabo.
        Transform[] patas = new Transform[0];
        float[] solaPata = new float[0];
        Vector3[] patRaioDe; float[] patChao; bool[] patTem; int[] patQuadro;
        /// <summary>Correção máxima por pata (m) em um quadro — acima disso o raio pegou outra coisa (degrau, muro): fica o do centro.</summary>
        public static float PATA_CORRECAO_MAX = 0.20f;
        /// <summary>Último ajuste das patas (m; + sobe). Lido pelo censo.</summary>
        public float AjustePatas { get; private set; }

        void AcharPatas()
        {
            var smr = visual.GetComponentInChildren<SkinnedMeshRenderer>();
            if (smr == null || smr.bones == null || smr.bones.Length == 0) { patas = new Transform[0]; return; }
            var raiz = visual; float baseY = raiz.position.y;
            var melhor = new Transform[4]; var alt = new float[4] { float.MaxValue, float.MaxValue, float.MaxValue, float.MaxValue };
            foreach (var b in smr.bones)
            {
                if (b == null) continue;
                var n = b.name.ToLowerInvariant();
                if (n.Contains("rabo") || n.Contains("tail") || n.Contains("cauda") || n.Contains("orelha") || n.Contains("ear")) continue;
                var l = raiz.InverseTransformPoint(b.position);
                int quad = (l.x >= 0f ? 1 : 0) + (l.z >= 0f ? 2 : 0);
                float h = b.position.y - baseY;
                if (h < alt[quad]) { alt[quad] = h; melhor[quad] = b; }
            }
            var lp = new System.Collections.Generic.List<Transform>(); var ls = new System.Collections.Generic.List<float>(); var lq = new System.Collections.Generic.List<int>();
            float menor = Mathf.Min(Mathf.Min(alt[0], alt[1]), Mathf.Min(alt[2], alt[3]));
            for (int i = 0; i < 4; i++)
                if (melhor[i] != null && alt[i] - menor < 0.08f) { lp.Add(melhor[i]); ls.Add(Mathf.Max(0f, alt[i])); lq.Add(i); }   // só ossos de apoio (perto do chão)
            // 24/11/2026 (P09, Play): na galinha a "pata" de trás saía a CANELA (pai dos dedos): ao bicar a canela desce e o corpo subia 2 cm.
            // Osso que é ancestral de outra pata escolhida sai (fica só a ponta: dedos).
            for (int i = lp.Count - 1; i >= 0; i--)
            {
                bool ancestral = false;
                for (int j = 0; j < lp.Count && !ancestral; j++) if (j != i && lp[j].IsChildOf(lp[i])) ancestral = true;
                if (ancestral) { lp.RemoveAt(i); ls.RemoveAt(i); lq.RemoveAt(i); }
            }
            patas = lp.ToArray(); solaPata = ls.ToArray(); quadPata = lq.ToArray(); calibrado = false;
            patRaioDe = new Vector3[patas.Length]; patChao = new float[patas.Length]; patTem = new bool[patas.Length]; patQuadro = new int[patas.Length];
            for (int i = 0; i < patQuadro.Length; i++) patQuadro[i] = -9999;
        }

        int[] quadPata = new int[0]; bool calibrado;
        static Mesh assada;

        /// <summary>
        /// 24/11/2026 (P09, Play: galinha andando/bicando com o osso "pata" 1,6–3,3 cm fora da sola de verdade): a sola de cada pata é
        /// medida UMA vez na MALHA (BakeMesh, no 1º quadro com pose): o vértice mais baixo do quadrante daquela pata; sola = osso − vértice.
        /// </summary>
        void CalibrarSolas()
        {
            calibrado = true;
            if (assada == null) assada = new Mesh();
            // só os vértices da própria pata: perto do osso no plano (raio pelo tamanho do bicho) e abaixo dele — o bico da galinha
            // bicando caía no quadrante da frente e punha a sola 2 cm abaixo do pé (medido no Play: galinhas 2,0 cm no ar)
            float r = Mathf.Max(0.05f, meioComprimento * 0.35f), r2 = r * r;
            var minP = new float[patas.Length]; for (int i = 0; i < minP.Length; i++) minP[i] = float.MaxValue;
            foreach (var smr in visual.GetComponentsInChildren<SkinnedMeshRenderer>())
            {
                if (smr.sharedMesh == null || !smr.gameObject.activeInHierarchy) continue;
                smr.BakeMesh(assada, true);
                var v = assada.vertices; var M = smr.transform.localToWorldMatrix;
                for (int k = 0; k < v.Length; k++)
                {
                    var w = M.MultiplyPoint3x4(v[k]);
                    // cada vértice conta só para a pata MAIS PERTO dele (no plano): o outro pé da galinha, a 5–8 cm, não entra
                    // (medido no Play: galinhas 1–2,5 cm no ar com o pé vizinho dentro do raio)
                    int perto = -1; float dPerto = float.MaxValue;
                    for (int i = 0; i < patas.Length; i++)
                    {
                        if (patas[i] == null) continue;
                        var b = patas[i].position; float dx = w.x - b.x, dz = w.z - b.z, d2 = dx * dx + dz * dz;
                        if (d2 < dPerto) { dPerto = d2; perto = i; }
                    }
                    if (perto >= 0 && dPerto <= r2 && w.y <= patas[perto].position.y + 0.01f && w.y < minP[perto]) minP[perto] = w.y;
                }
            }
            for (int i = 0; i < patas.Length; i++)
                if (patas[i] != null && minP[i] < float.MaxValue) solaPata[i] = Mathf.Max(0f, patas[i].position.y - minP[i]);
            CalibrarCorpo();
        }

        // ------------------------------------------------------------------ 25/11/2026 (P09, vaga 3 — Play: cachorro da missão +5,9 cm
        // "Provocando" e pug +1,9/2,1 cm "Parado" no chão plano [a regra "parado, a pata só sobe" deixava o corpo no ar]; o mesmo cachorro
        // +18,6 cm na Escada_1461 [o limite da barriga medido em pé, de 24/11, travava a descida quando o centro caía num degrau mais alto];
        // cão de rua −9,9 cm com os dedos dentro do espelho do degrau). Agora:
        //  • CORPO: cada osso que não é pata ganha o raio dele na malha (osso − vértice mais baixo dos que ficam mais perto dele) na
        //    calibração; a cada quadro a folga do corpo = menor (osso − raio − chão embaixo dele, pelo plano do chão do centro). Baixar o
        //    corpo pelas patas nunca passa dessa folga (deitado: barriga no chão → não baixa; em pé: baixa o que precisar), parado ou não;
        //    folga negativa (rabo, peito, barriga dentro de pedra/degrau) SOBE o corpo.
        //  • PONTA da pata: além do raio no osso, um raio na ponta (o vértice mais baixo da pata, guardado no espaço do osso); o chão da
        //    pata é o mais alto dos dois (os dedos sobre o degrau seguinte contam).
        //  • PERNA (escada/degrau): pata que no clipe está APOIADA (a até 3 cm da mais baixa) e ficou acima do chão dela desce pelo IK de
        //    dois ossos (Pegada.cs IK.DoisOssos) até IK_MAX, no mesmo plano de dobra da perna; a pata no ar (balanço) não é puxada.
        Transform[] corpoOssos = new Transform[0]; float[] corpoRaio = new float[0];
        Vector3[] pontaLocal = new Vector3[0];
        Transform[] pernaA = new Transform[0], pernaB = new Transform[0], pernaC = new Transform[0];
        /// <summary>Folga do corpo no último quadro (m) e quantas patas o IK desceu — lidos pelo censo.</summary>
        public float FolgaCorpo { get; private set; } = float.NaN;
        public int PatasIK { get; private set; }
        /// <summary>m que o IK pode descer uma pata apoiada (degrau de escada ~18 cm: o resto fica no corpo).</summary>
        public static float IK_MAX = 0.12f;

        void CalibrarCorpo()
        {
            var smr = visual.GetComponentInChildren<SkinnedMeshRenderer>();
            if (smr == null || smr.bones == null) return;
            var lista = new System.Collections.Generic.List<Transform>();
            foreach (var bo in smr.bones)
            {
                if (bo == null) continue; bool ehPata = false;
                foreach (var pa in patas) if (pa != null && (bo == pa || (pa.IsChildOf(bo) && Vector3.Distance(bo.position, pa.position) < 0.06f))) { ehPata = true; break; }
                if (!ehPata) lista.Add(bo);
            }
            corpoOssos = lista.ToArray(); var minO = new float[corpoOssos.Length]; for (int i = 0; i < minO.Length; i++) minO[i] = float.MaxValue;
            var minPata = new float[patas.Length]; var pontaW = new Vector3[patas.Length]; for (int i = 0; i < patas.Length; i++) minPata[i] = float.MaxValue;
            foreach (var sm in visual.GetComponentsInChildren<SkinnedMeshRenderer>())
            {
                if (sm.sharedMesh == null || !sm.gameObject.activeInHierarchy) continue;
                sm.BakeMesh(assada, true); var v = assada.vertices; var M = sm.transform.localToWorldMatrix;
                for (int k = 0; k < v.Length; k++)
                {
                    var w = M.MultiplyPoint3x4(v[k]); int o = -1, pi = -1; float d = float.MaxValue;
                    for (int i = 0; i < corpoOssos.Length; i++) { float e = (w - corpoOssos[i].position).sqrMagnitude; if (e < d) { d = e; o = i; pi = -1; } }
                    for (int i = 0; i < patas.Length; i++) { if (patas[i] == null) continue; float e = (w - patas[i].position).sqrMagnitude; if (e < d) { d = e; pi = i; o = -1; } }
                    if (o >= 0 && w.y < minO[o]) minO[o] = w.y;
                    if (pi >= 0 && w.y < minPata[pi]) { minPata[pi] = w.y; pontaW[pi] = w; }
                }
            }
            corpoRaio = new float[corpoOssos.Length];
            for (int i = 0; i < corpoOssos.Length; i++) corpoRaio[i] = minO[i] < float.MaxValue ? Mathf.Max(0f, corpoOssos[i].position.y - minO[i]) : float.NaN;
            pontaLocal = new Vector3[patas.Length];
            for (int i = 0; i < patas.Length; i++) pontaLocal[i] = patas[i] != null && minPata[i] < float.MaxValue ? patas[i].InverseTransformPoint(pontaW[i]) : Vector3.zero;
            // cadeia da perna de cada pata: c = 1º ancestral a ≥ 2,5 cm da pata (o "pé"); b e a = os 2 seguintes com segmento ≥ 5 cm
            pernaA = new Transform[patas.Length]; pernaB = new Transform[patas.Length]; pernaC = new Transform[patas.Length];
            for (int i = 0; i < patas.Length; i++)
            {
                var p = patas[i]; if (p == null) continue;
                var c = p.parent; while (c != null && c != visual && Vector3.Distance(c.position, p.position) < 0.025f) c = c.parent;
                var b = c != null ? c.parent : null; while (b != null && b != visual && Vector3.Distance(b.position, c.position) < 0.05f) b = b.parent;
                var a = b != null ? b.parent : null; while (a != null && a != visual && Vector3.Distance(a.position, b.position) < 0.05f) a = a.parent;
                if (a != null && b != null && c != null && a != visual && b != visual && c != visual) { pernaA[i] = a; pernaB[i] = b; pernaC[i] = c; }
            }
            angRepouso = new float[patas.Length];
            for (int i = 0; i < patas.Length; i++) if (pernaA[i] != null) angRepouso[i] = AnguloMeio(i, out _);   // pose da calibração (1º quadro com o clipe): a mais reta aceita
            EscolherFaixa();
        }

        /// <summary>Altura do plano do chão do centro (chaoY, chaoNormal) no ponto p.</summary>
        float PlanoChao(Vector3 p, Vector3 centro)
        {
            var n = chaoNormal.y > 0.2f ? chaoNormal : Vector3.up;
            return chaoY - (n.x * (p.x - centro.x) + n.z * (p.z - centro.z)) / n.y;
        }

        /// <summary>
        /// Menor folga do corpo (fora das patas) ao chão: osso − raio dele − chão embaixo dele. MaxValue sem calibração.
        /// 25/11/2026 (P09, Cachorro_Mandado "Cansado" −71 mm na Escada_1461, medidas/v3_vila_b.txt:44): parado na escada, o peito fica
        /// sobre o DEGRAU DE CIMA; o plano do chão do centro passa abaixo dele e não via a entrada. Agora os OSSOS_RAIO ossos mais baixos
        /// pelo plano ganham um raio de verdade (ChaoMundo.Medir no próprio x,z, o colisor mais alto até 0,3 m acima do ponto mais baixo do osso).
        /// </summary>
        float FolgaDoCorpo(Vector3 centro)
        {
            if (corpoOssos.Length == 0) return float.MaxValue;
            if (folgaPlano == null || folgaPlano.Length != corpoOssos.Length) folgaPlano = new float[corpoOssos.Length];
            for (int i = 0; i < corpoOssos.Length; i++)
            {
                if (corpoOssos[i] == null || float.IsNaN(corpoRaio[i])) { folgaPlano[i] = float.MaxValue; continue; }
                var b = corpoOssos[i].position; folgaPlano[i] = b.y - corpoRaio[i] - PlanoChao(b, centro);
            }
            float f = float.MaxValue;
            for (int k = 0; k < OSSOS_RAIO; k++)
            {
                int m = -1; float menor = float.MaxValue;
                for (int i = 0; i < folgaPlano.Length; i++) if (folgaPlano[i] < menor) { menor = folgaPlano[i]; m = i; }
                if (m < 0 || menor > 0.5f) break;
                folgaPlano[m] = float.MaxValue;
                var b = corpoOssos[m].position; var baixo = b - Vector3.up * corpoRaio[m];
                if (ChaoMundo.Medir(baixo, transform, out var yb, out _, out _, 0.3f)) f = Mathf.Min(f, baixo.y - yb);
                else f = Mathf.Min(f, menor);
            }
            return f;
        }
        float[] folgaPlano;
        /// <summary>Quantos ossos do corpo (os mais baixos) ganham raio próprio por quadro.</summary>
        public static int OSSOS_RAIO = 6;

        /// <summary>25/11/2026 (P09): pata APOIADA no clipe (a até 3 cm da mais baixa) acima do chão dela (degrau mais baixo) desce pelo IK
        /// de dois ossos até <see cref="IK_MAX"/>; pata no ar (balanço) fica como o clipe manda.</summary>
        // ------------------------------------------------------------------ 25/11/2026 (P09, CQ: LEI "nunca torcer membro" + biomecânica obrigatória)
        // FAIXA de cada junta do meio da perna (b, entre a→b e b→c): ângulo INTERNO em graus (180 = perna reta). Goniometria publicada:
        //  • cão (Jaegger, Marcellin-Little & Levine 2002, Am J Vet Res 63:979, Labrador): cotovelo 36–165°, joelho 42–162°, tarso 39–164°
        //    → faixa 42–162° (a mais estreita das três; serve para cotovelo, joelho e tarso);
        //  • gato (Jaegger, Marcellin-Little & Levine 2007, Am J Vet Res 68:822): cotovelo 22–163°, joelho 24–164°, tarso 22–167° → 24–163°;
        //  • ave (galinha, tibiotarso–tarsometatarso): 30–165° (conservador, dentro do que o clipe aprovado já usa);
        //  • demais (capivara, quati, tatu, gambá, onça): a do cão, 42–162° (conservadora; não há tabela própria em tools/animacao/biomecanica.py,
        //    que só tem limites humanos).
        // Além da faixa: a junta só dobra no SENTIDO em que o clipe já dobra (nada ao contrário), não fica mais reta que no clipe/repouso
        // (sem hiperextensão), não muda mais de IK_DELTA_MAX° em relação ao clipe, e o osso de cima (a→b) não gira mais de IK_DELTA_A_MAX°.
        // Se o alvo exige sair da faixa, o IK tenta descer menos (½, ¼); se nem assim cabe, a pata NÃO é descida (fica como o clipe; a folga
        // que sobrar aparece no censo). Subir o corpo não ajuda pata que está ACIMA do chão (afastaria mais).
        public static float IK_DELTA_MAX = 35f, IK_DELTA_A_MAX = 25f;
        float faixaMin = 42f, faixaMax = 162f;
        float[] angRepouso = new float[0];
        /// <summary>Quadros com alguma junta de pata com IK fora da faixa (deve ficar 0) e juntas conferidas — lidos pelo censo.</summary>
        public int JuntasForaQuadros { get; private set; }
        public int JuntasConferidas { get; private set; }

        void EscolherFaixa()
        {
            string t = "";
            foreach (var mb in GetComponents<MonoBehaviour>()) if (mb != null) t += mb.GetType().Name + " ";
            if (t.Contains("Gato")) { faixaMin = 24f; faixaMax = 163f; }
            else if (t.Contains("Galinha")) { faixaMin = 30f; faixaMax = 165f; }
            else { faixaMin = 42f; faixaMax = 162f; }   // cão e os demais
        }

        /// <summary>Ângulo interno na junta do meio (graus) e o sinal da dobra no plano lateral do bicho.</summary>
        float AnguloMeio(int i, out float sinal)
        {
            var a = pernaA[i].position; var b = pernaB[i].position; var c = pernaC[i].position;
            var ab = a - b; var cb = c - b;
            sinal = Mathf.Sign(Vector3.Dot(Vector3.Cross(b - a, c - b), visual.right));
            return Vector3.Angle(ab, cb);
        }

        /// <summary>A perna i está dentro da faixa, no sentido do clipe, sem hiperextensão e sem mudar demais do clipe?</summary>
        bool JuntaDentro(int i, float ang0, float sin0, Vector3 dirA0)
        {
            float ang = AnguloMeio(i, out float sin);
            if (ang < faixaMin || ang > faixaMax) return false;
            if (ang0 < 170f && sin != sin0) return false;                                       // dobrou ao contrário
            float reta = Mathf.Max(ang0, i < angRepouso.Length && angRepouso[i] > 0f ? angRepouso[i] : ang0);
            if (ang > reta + 2f) return false;                                                  // mais reta que o clipe e o repouso
            if (Mathf.Abs(ang - ang0) > IK_DELTA_MAX) return false;
            if (Vector3.Angle(dirA0, pernaB[i].position - pernaA[i].position) > IK_DELTA_A_MAX) return false;
            return true;
        }

        /// <summary>Confere AGORA as pernas que o IK mexeu neste quadro (censo e contador por quadro).</summary>
        public bool ConferirJuntas(out int fora, out int total)
        {
            fora = 0; total = 0;
            if (pernaA.Length != patas.Length || ikMexeu == null) return true;
            for (int i = 0; i < patas.Length; i++)
            {
                if (!ikMexeu[i] || pernaA[i] == null) continue;
                total++; float ang = AnguloMeio(i, out _);
                if (ang < faixaMin || ang > faixaMax) fora++;
            }
            return fora == 0;
        }
        bool[] ikMexeu;

        /// <summary>25/11/2026 (P09): pata APOIADA no clipe (a até 3 cm da mais baixa) acima do chão dela (degrau mais baixo) desce pelo IK
        /// de dois ossos até <see cref="IK_MAX"/>, DENTRO da faixa da junta (ver acima); pata no ar (balanço) fica como o clipe manda.</summary>
        void DescerPatasApoiadas()
        {
            PatasIK = 0;
            if (pernaA.Length != patas.Length) return;
            if (ikMexeu == null || ikMexeu.Length != patas.Length) ikMexeu = new bool[patas.Length];
            for (int i = 0; i < ikMexeu.Length; i++) ikMexeu[i] = false;
            var fo = new float[patas.Length]; float menor = float.MaxValue;
            for (int i = 0; i < patas.Length; i++)
            {
                fo[i] = float.MaxValue; if (patas[i] == null || !patTem[i]) continue;
                fo[i] = patas[i].position.y - solaPata[i] - patChao[i]; menor = Mathf.Min(menor, fo[i]);
            }
            if (menor == float.MaxValue) return;
            for (int i = 0; i < patas.Length; i++)
            {
                if (fo[i] == float.MaxValue || pernaA[i] == null) continue;
                if (fo[i] - menor > 0.03f || fo[i] <= ChaoMundo.TOLERANCIA) continue;   // no ar pelo clipe, ou já no chão
                var a = pernaA[i]; var b = pernaB[i]; var c = pernaC[i];
                var rA0 = a.rotation; var rB0 = b.rotation;
                float ang0 = AnguloMeio(i, out float sin0); var dirA0 = b.position - a.position;
                float desce = Mathf.Min(fo[i], IK_MAX); bool ok = false;
                for (int k = 0; k < 3 && !ok; k++, desce *= 0.5f)
                {
                    var meio = (a.position + c.position) * 0.5f; var dica = b.position + (b.position - meio).normalized * 0.2f;
                    IK.DoisOssos(a, b, c, c.position + Vector3.down * desce, dica, 1f);
                    ok = JuntaDentro(i, ang0, sin0, dirA0);
                    if (!ok) { a.rotation = rA0; b.rotation = rB0; }
                }
                if (ok) { PatasIK++; ikMexeu[i] = true; }
            }
            ConferirJuntas(out int f, out int t);
            JuntasConferidas += t; if (f > 0) JuntasForaQuadros++;
        }

        /// <summary>Folga da pata mais baixa (osso − sola − chão embaixo dela); MaxValue sem chão.</summary>
        float FolgaPatas()
        {
            float f = float.MaxValue; int q = Time.frameCount;
            for (int i = 0; i < patas.Length; i++)
            {
                var p = patas[i]; if (p == null) continue;
                var pp = p.position;
                if (q - patQuadro[i] >= QUADROS_PARADO || (pp - patRaioDe[i]).sqrMagnitude > 0.0001f)
                {
                    patRaioDe[i] = pp; patQuadro[i] = q;
                    patTem[i] = ChaoMundo.Medir(pp + Vector3.up * 0.3f, transform, out patChao[i], out _, out _, 0.5f);
                    if (pontaLocal.Length == patas.Length && pontaLocal[i] != Vector3.zero)   // 25/11: os dedos sobre o degrau seguinte também
                    {
                        var pt = p.TransformPoint(pontaLocal[i]);
                        if (ChaoMundo.Medir(pt + Vector3.up * 0.3f, transform, out var yP, out _, out _, 0.5f) && (!patTem[i] || yP > patChao[i])) { patChao[i] = yP; patTem[i] = true; }
                    }
                }
                if (!patTem[i]) continue;
                f = Mathf.Min(f, pp.y - solaPata[i] - patChao[i]);
            }
            return f;
        }

        void LateUpdate()
        {
            if (visual == null) return;
            var raiz = transform; var pos = raiz.position;
            int q = Time.frameCount;
            if (!iniciado || q - raioQuadro >= QUADROS_PARADO || (pos - raioDe).sqrMagnitude > 0.0001f)
            {
                raioDe = pos; raioQuadro = q;
                // o raio parte de cima do corpo visível OU da raiz (o que for mais alto): pega o chão mesmo se um dos dois estiver enterrado
                var de = pos; if (iniciado) de.y = Mathf.Max(pos.y, yVis);
                temChao = ChaoMundo.Medir(de, raiz, out chaoY, out chaoNormal, out _);
                if (temChao && inclinar)
                {
                    var f = raiz.forward; f.y = 0f; f.Normalize();
                    bool a = ChaoMundo.Medir(de + f * meioComprimento, raiz, out var yF, out _, out _);
                    bool b = ChaoMundo.Medir(de - f * meioComprimento, raiz, out var yT, out _, out _);
                    if (a && b && Mathf.Abs(yF - yT) < meioComprimento * 2f)
                    {
                        // inclinação da frente para trás pelos dois raios; o rolamento (de lado) pela normal do centro
                        var dirF = (new Vector3(f.x, 0f, f.z) * meioComprimento * 2f + Vector3.up * (yF - yT)).normalized;
                        var n = Vector3.Cross(dirF, raiz.right).normalized;
                        n += Vector3.Project(chaoNormal, raiz.right);
                        chaoNormal = n.normalized;
                    }
                }
            }
            if (!iniciado) { yVis = temChao ? chaoY : visual.position.y; vy = 0f; iniciado = true; }
            if (temChao) ChaoMundo.Passo(ref yVis, ref vy, chaoY, Time.deltaTime);

            var normal = inclinar && temChao ? ChaoMundo.Limitar(chaoNormal) : Vector3.up;
            var alvoInc = Quaternion.FromToRotation(Vector3.up, raiz.InverseTransformDirection(normal));
            inclinacao = Quaternion.Slerp(inclinacao, alvoInc, 1f - Mathf.Exp(-8f * Time.deltaTime));
            visual.localRotation = inclinacao * baseLocalRot;
            float esc = Mathf.Max(0.0001f, raiz.lossyScale.y);
            visual.localPosition = baseLocalPos + new Vector3(0f, (yVis - pos.y) / esc, 0f);
            // 24/11/2026 (P09): ajuste fino pela pata mais baixa (a pose do quadro já está aplicada: Animator antes do LateUpdate)
            AjustePatas = 0f;
            if (temChao && vy == 0f && patas.Length > 0)
            {
                if (!calibrado) CalibrarSolas();
                float f = FolgaPatas();
                // 24/11/2026 (P09, Play: capivara DEITADA 2 cm dentro do chão): parado, as patas podem ficar recolhidas acima do chão
                // (deitado, sentado) e quem toca o chão é a barriga — aí a pata só pode SUBIR o corpo, nunca baixar. Andando, sobe e desce.
                // 25/11/2026 (P09): baixar pelas patas nunca passa da folga do CORPO (osso a osso, na pose do quadro); folga do corpo
                // negativa sobe (nada entra em nada). Substitui a regra "parado só sobe" e o limite da barriga em pé de 24/11.
                float fc = FolgaDoCorpo(visual.position);
                FolgaCorpo = fc;
                if (f != float.MaxValue && f > 0f && fc != float.MaxValue) f = Mathf.Min(f, Mathf.Max(0f, fc));
                if (fc != float.MaxValue && fc < 0f && (f == float.MaxValue || f > fc)) f = fc;
                if (f != float.MaxValue && Mathf.Abs(f) <= PATA_CORRECAO_MAX)
                {
                    AjustePatas = -f;
                    visual.localPosition += new Vector3(0f, -f / esc, 0f);
                }
                DescerPatasApoiadas();
            }
        }
    }
}
