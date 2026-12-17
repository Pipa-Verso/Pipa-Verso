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
            MedirBarriga();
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

        int[] quadPata = new int[0]; bool calibrado; Vector3 posAntes;
        float barriga = float.NaN;   // altura do ponto mais baixo do CORPO (fora das patas) acima da raiz do modelo, medida na calibração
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
        }

        /// <summary>
        /// 24/11/2026 (P09, 2ª volta): folga da barriga na pose de REPOUSO do modelo (em pé, patas no chão z = 0 no Blender): o vértice mais
        /// baixo longe de todas as patas (fora de 2 × o raio da pata), acima da raiz. Medido na ligação, não no 1º quadro animado (o bicho
        /// pode nascer deitado ou comendo, com a barriga ou a cabeça no chão).
        /// </summary>
        void MedirBarriga()
        {
            barriga = float.NaN;
            if (patas.Length == 0) return;
            if (assada == null) assada = new Mesh();
            float r = Mathf.Max(0.05f, meioComprimento * 0.35f), lim2 = 4f * r * r, minC = float.MaxValue;
            foreach (var smr in visual.GetComponentsInChildren<SkinnedMeshRenderer>())
            {
                if (smr.sharedMesh == null) continue;
                smr.BakeMesh(assada, true);
                var v = assada.vertices; var M = smr.transform.localToWorldMatrix;
                for (int k = 0; k < v.Length; k++)
                {
                    var w = M.MultiplyPoint3x4(v[k]); bool longe = true;
                    for (int i = 0; i < patas.Length && longe; i++)
                    {
                        if (patas[i] == null) continue;
                        float dx = w.x - patas[i].position.x, dz = w.z - patas[i].position.z;
                        if (dx * dx + dz * dz < lim2) longe = false;
                    }
                    if (longe && w.y < minC) minC = w.y;
                }
            }
            if (minC < float.MaxValue) barriga = Mathf.Max(0f, minC - visual.position.y);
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
                float vel = (pos - posAntes).magnitude / Mathf.Max(1e-4f, Time.deltaTime); posAntes = pos;
                if (f > 0f && vel < 0.05f) f = 0f;
                // 24/11/2026 (P09, 2ª volta — capivara 17,5 cm DENTRO de uma pedra da margem): pedra/lombada embaixo do corpo põe o centro no alto
                // e as patas (em volta dela) mandavam baixar — a barriga entrava na pedra. Baixar nunca passa da folga da barriga (nada entra em nada).
                if (f > 0f && !float.IsNaN(barriga))
                {
                    // só quando há algo MAIS ALTO embaixo do corpo do que embaixo das patas (pedra, lombada, meio-fio entre as patas)
                    float chaoPatas = float.MaxValue;
                    for (int i = 0; i < patas.Length; i++) if (patTem[i]) chaoPatas = Mathf.Min(chaoPatas, patChao[i]);
                    if (chaoPatas < float.MaxValue && chaoY - chaoPatas > 0.02f) f = Mathf.Min(f, Mathf.Max(0f, barriga + (yVis - chaoY)));
                }
                if (f != float.MaxValue && Mathf.Abs(f) <= PATA_CORRECAO_MAX)
                {
                    AjustePatas = -f;
                    visual.localPosition += new Vector3(0f, -f / esc, 0f);
                }
            }
        }
    }
}
