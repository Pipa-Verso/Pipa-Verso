using System.Collections.Generic;
using UnityEngine;

namespace PipaVerse
{
    /// <summary>
    /// 23/11/2026 (P04, Eduardo: "a gente já tinha arrumado a pose pra um NPC, porque não corrigiu de todos os NPCs que sentam em bancos
    /// e cadeiras?"): morador sentado num BANCO da cidade (LugaresCidade, pela AgendaNpc ou pelo cenário SentarBanco) com o mesmo método
    /// da cadeira de plástico (Objetos.MedirCadeira), só que quem se move é o CORPO e não o banco:
    ///  • sentado e assentado há <see cref="ESPERA_POSE"/> s, a malha do avatar (BakeMesh) é amostrada <see cref="AMOSTRAS"/> vezes no
    ///    referencial do morador (o ponto mais baixo de cada vértice, sem a subida/ida à frente já aplicadas);
    ///  • o banco é lido da MALHA do colisor dele (o "_colisor" do núcleo ou o do objeto, a mesma malha do visual) numa grade de
    ///    triângulos com raios verticais (ponto dentro = número ímpar de cascas acima; o encosto e o assento são volumes fechados);
    ///  • procura a ida à frente (−5…+30 cm, a menor primeiro) em que NENHUM vértice da faixa coxa→costas fica dentro do banco, com o
    ///    bumbum apoiado no topo do assento a <see cref="FOLGA"/> (a subida sai daí, −4…+20 cm);
    ///  • aplica pelo PesNoChaoNpc (elevacao + frente, pés congelados como na cadeira) e liga o plantarSentado: os pés descem ao chão
    ///    só pela canela e pela ponta do pé (joelho e tornozelo na LEI), sem girar a coxa.
    /// Antes da 1ª medida (≈ 2,7 s), a altura vem da estimativa dos ossos sobre o topo do assento medido (como a cadeira).
    /// </summary>
    public class AssentoNpc : MonoBehaviour
    {
        public static float ESPERA_POSE = 1.2f, INTERVALO = 0.25f, FOLGA = 0.001f, VEL = 0.25f;
        public static int AMOSTRAS = 6;
        public static float FRENTE_MIN = -0.05f, FRENTE_MAX = 0.30f, FRENTE_PASSO = 0.01f, SUBIDA_MIN = -0.04f, SUBIDA_MAX = 0.40f;   // 25/11/2026 (P04 patch 12 v2): era 0,20; o passeio pede 38,3 cm (pele real, skin_coxa)
        /// <summary>Faixa do corpo testada: de ABAIXO_JOELHO abaixo do joelho até ACIMA_QUADRIL acima do quadril (canela fica de fora:
        /// ela desce pelo IK do pé depois, longe do assento).</summary>
        /// <summary>07/12/2026: distância mínima (m) da junta do quadril para trás da borda da frente do tampo.</summary>
        public static float QUADRIL_ATRAS_DA_BORDA = 0.12f;
        public static float ABAIXO_JOELHO = 0.09f, ACIMA_QUADRIL = 0.6f, BUMBUM_FRENTE = 0.05f, QUADRIL_SOBRE_ASSENTO = 0.083f;

        /// <summary>Conferência: vértices da faixa dentro do banco na solução, pontos testados, folga do bumbum (m), subida e frente
        /// (m), sem solução (nenhuma ida à frente zerou), banco medido (nomes dos colisores).</summary>
        public int Dentro { get; private set; } = -1;
        public int Pontos { get; private set; }
        public float Bumbum { get; private set; } = float.NaN;
        public float Subida { get; private set; }
        public float Frente { get; private set; }
        public bool Medido { get; private set; }
        public bool SemSolucao { get; private set; }
        /// <summary>A solução medida está aplicada agora (provada: 0 vértices, bumbum no assento).</summary>
        public bool Valendo { get; private set; }
        /// <summary>25/11/2026 (P04 patch 12): medido, sem solução nem com a coxa alta máxima — o NPC não senta neste lugar.</summary>
        public bool Recusado => Medido && !Valendo && (pes == null || pes.coxaAlto >= COXA_MAX - 0.01f);
        public static float COXA_MAX = 25f;   // P04 patch 12: graus máximos da coxa alta
        bool TampoDoAssento(float topo) => lugar == null || float.IsNaN(lugar.alturaAssento) || Mathf.Abs(topo - lugar.alturaAssento) < 0.03f;   // nunca o encosto
        readonly Dictionary<SkinnedMeshRenderer, bool[]> pelve = new Dictionary<SkinnedMeshRenderer, bool[]>();   // P04 patch 12: vértice da pelve pelo osso
        static bool[] Pelve(SkinnedMeshRenderer r)
        {
            var m = r.sharedMesh; BoneWeight[] bw = null; try { bw = m.boneWeights; } catch { } var bs = r.bones;
            if (bw == null || bw.Length != m.vertexCount || bs == null) return null;
            var ehPelve = new bool[bs.Length];
            for (int i = 0; i < bs.Length; i++) { if (bs[i] == null) continue; var n = bs[i].name.EndsWith("Bind") ? bs[i].name.Substring(0, bs[i].name.Length - 4) : bs[i].name; ehPelve[i] = n == "Hips" || n.EndsWith("UpLeg") || n.Contains("UpLegTwist"); }
            var o = new bool[bw.Length]; for (int i = 0; i < bw.Length; i++) o[i] = bw[i].boneIndex0 < ehPelve.Length && ehPelve[bw[i].boneIndex0]; return o;
        }
        /// <summary>P04 patch 12 v2: vértice da MÃO (osso dominante LeftHand*/RightHand*): 0 nenhum, 1 esquerda, 2 direita. A mão não decide a altura
        /// do corpo; ela sai do tampo pela pose do BRAÇO (PesNoChaoNpc.AfastarMaos, IK de dois ossos, rotação da mão mantida).</summary>
        readonly Dictionary<SkinnedMeshRenderer, byte[]> maos = new Dictionary<SkinnedMeshRenderer, byte[]>();
        static byte[] Maos(SkinnedMeshRenderer r)
        {
            var m = r.sharedMesh; BoneWeight[] bw = null; try { bw = m.boneWeights; } catch { } var bs = r.bones;
            if (bw == null || bw.Length != m.vertexCount || bs == null) return null;
            var lado = new byte[bs.Length];
            for (int i = 0; i < bs.Length; i++) { if (bs[i] == null) continue; var n = bs[i].name; lado[i] = (byte)(n.StartsWith("LeftHand") ? 1 : n.StartsWith("RightHand") ? 2 : 0); }
            var o = new byte[bw.Length]; for (int i = 0; i < bw.Length; i++) o[i] = bw[i].boneIndex0 < lado.Length ? lado[bw[i].boneIndex0] : (byte)0; return o;
        }
        int remedidasMao;
        readonly float[] fundMao = new float[2];
        public string BancoMedido { get; private set; } = "";
        public LugaresCidade.Lugar Lugar => lugar;

        LugaresCidade.Lugar lugar; float peso;
        Morador m; Personagem p; Avatares.PesNoChaoNpc pes;
        Animator medidoEm; float sentadoHa, prox; int feitas;
        Vector3 origem; Quaternion rot; float hipY, hipZ, joelhoY;
        readonly Dictionary<SkinnedMeshRenderer, Vector3[]> minimo = new Dictionary<SkinnedMeshRenderer, Vector3[]>();
        float subidaMed, frenteMed, subidaSuave, frenteSuave;
        Mesh bake;

        /// <summary>Morador no assento <paramref name="l"/> com peso 0 (em pé) … 1 (sentado); null ou 0 solta.</summary>
        public static void Sentar(GameObject go, LugaresCidade.Lugar l, float w)
        {
            if (go == null) return;
            var a = go.GetComponent<AssentoNpc>();
            if (a == null) { if (l == null || w <= 0f) return; a = go.AddComponent<AssentoNpc>(); }
            a.Usar(l, w);
        }

        void Usar(LugaresCidade.Lugar l, float w)
        {
            if (l != lugar) { lugar = l; alturaPassos = 0; alturaResolvida = false; frenteDireta = 0f; Medido = false; minimo.Clear(); feitas = 0; sentadoHa = 0f; Dentro = -1; SemSolucao = false; if (pes != null) { pes.coxaAlto = 0f; pes.maoSobe[0] = pes.maoSobe[1] = 0f; } remedidasMao = 0; }
            peso = l == null ? 0f : Mathf.Clamp01(w);
        }

        void Awake() { m = GetComponent<Morador>(); p = GetComponent<Personagem>(); if (m != null) m.assento = this; }

        /// <summary>29/11/2026 (i11): sentado (ou sentando/levantando) num banco agora — o Morador.NoBanco lê daqui.</summary>
        public bool Ocupado => lugar != null && peso > 0f;

        /// <summary>
        /// 29/11/2026 (i11, Eduardo: "npc sentado errado e se movimentando pelo mapa sentado"): outro sistema está com o corpo — o Personagem
        /// pausado (reação ao golpe, revide, corpo ativo, corrida atrás da pipa animam o esqueleto por conta própria) ou um deles ativo.
        /// Nesse caso o corpo NÃO está no assento: a pose de sentado (pés soltos, subida, ida à frente, coxa alta, pés ao chão do banco)
        /// não pode ser aplicada por cima dele — era ela que deixava o morador "sentado" andando/correndo pelo mapa.
        /// </summary>
        bool CorpoComOutroSistema()
        {
            if (p != null && !p.enabled) return true;
            if (GetComponent<ReacaoNpc>() is ReacaoNpc r && r.Ativo) return true;
            if (GetComponent<RevideNpc>() is RevideNpc v && v.Ativo) return true;
            if (GetComponent<CorredorPipa>() is CorredorPipa c && c.Ativo) return true;
            var ca = GetComponent<PipaVerse.GTA4.CorpoAtivo>(); if (ca != null && ca.Ocupado) return true;
            return false;
        }

        // 29/11/2026 (i11): chão REAL debaixo da chegada do lugar (y do mundo), medido uma vez por lugar. O pé do sentado ia ao y da raiz,
        // que é o do NavMesh (LugaresCidade: "o NavMesh fica 10–18 cm acima do chão real"): os pés ficavam pendurados 10–18 cm no ar.
        LugaresCidade.Lugar chaoDe; float chaoLugar = float.NaN;
        /// <summary>m que o chão real pode ficar do y da chegada (a mesma tolerância do LugaresCidade, BANCO_CHEGADA_CHAO 0,20, com folga).</summary>
        public static float CHAO_TOL = 0.25f;
        float ChaoDoLugar()
        {
            if (chaoDe != lugar)
            {
                chaoDe = lugar; chaoLugar = float.NaN;
                var c = lugar.chegada;
                if (Physics.Raycast(c + Vector3.up * 0.6f, Vector3.down, out var h, 3.6f, Tri.MascaraCenario, QueryTriggerInteraction.Ignore) && Mathf.Abs(h.point.y - c.y) <= CHAO_TOL)
                    chaoLugar = h.point.y;
            }
            return float.IsNaN(chaoLugar) ? transform.position.y : chaoLugar;
        }

        void Update()
        {
            if (pes == null) pes = GetComponent<Avatares.PesNoChaoNpc>();
            if (pes == null) return;
            if (lugar == null || peso <= 0f || CorpoComOutroSistema())
            {
                if (subidaSuave != 0f || frenteSuave != 0f || pes.suspenso) { pes.elevacao = 0f; pes.frente = Vector3.zero; pes.suspenso = false; pes.plantarSentado = false; pes.coxaAlto = 0f; pes.maoSobe[0] = pes.maoSobe[1] = 0f; }
                subidaSuave = frenteSuave = 0f; sentadoHa = 0f; alturaPassos = 0; alturaResolvida = false; frenteDireta = 0f;
                if (m != null) m.PesNoBanco(false, null, 0f, 0f, 0f);
                return;
            }
            var an = m != null ? CorpoLuta.Anim(m) : null;
            if (an == null || !an.isHuman) return;
            if (an != medidoEm) { medidoEm = an; Medido = false; minimo.Clear(); feitas = 0; sentadoHa = 0f; }
            bool sentado = peso >= 0.999f && p != null && p.Animacao != null && p.Animacao.Contains("sentado");
            sentadoHa = sentado ? sentadoHa + Time.deltaTime : 0f;
            if (m != null && !float.IsNaN(lugar.alturaAssento))
            {
                var junta = an.GetBoneTransform(HumanBodyBones.LeftUpperLeg);
                float borda = junta != null && !float.IsNaN(lugar.borda.x) ? Mathf.Max(0.02f, Vector3.Dot(lugar.borda - junta.position, FrenteDoLugar())) : 0.06f;
                m.PesNoBanco(sentado && sentadoHa >= ALTURA_ESPERA * 0.5f && pes.Assentado, an.transform, lugar.alturaAssento, ChaoDoLugar(), borda);   // i11: chão real (era transform.position.y = NavMesh)
            }
            // 23/11/2026 (Play): a malha só é amostrada com o corpo VISÍVEL (longe/fora da tela o LodPersonagens esconde o avatar e
            // a amostra saía vazia: "0 pontos, sem solução"); uma amostra pela metade recomeça
            if (!Medido && sentado && sentadoHa >= ESPERA_POSE && pes.Assentado && Time.time >= prox)
            {
                prox = Time.time + INTERVALO;
                if (CorpoVisivel(an)) Amostrar(an); else { minimo.Clear(); feitas = 0; }
            }
            // 23/11/2026 (Play 3, medido): só a solução PROVADA na malha (0 vértices dentro, bumbum a −2…+8 mm do assento) é aplicada.
            // Sem medida ou sem solução fica como sempre foi (sem subir nem avançar): a estimativa dos ossos chegou a deixar morador
            // 20 cm acima do assento (flutuando) — nunca pior que antes
            bool vale = Medido && !SemSolucao && Dentro == 0 && !float.IsNaN(Bumbum) && Bumbum >= -0.002f && Bumbum <= 0.008f;
            Valendo = vale;
            // 25/11/2026 (P04 SENTAR): sem solução provada, a altura vem da malha contra as faces de cima do assento (não da estimativa dos ossos)
            if (!vale && sentado && sentadoHa >= ALTURA_ESPERA && (p == null || !p.Animacao.StartsWith("cadeira_") || p.PesoDoClipe("cadeira_sentado") >= 0.99f) && !alturaResolvida && Time.time >= alturaProx && (alturaPassos == 0 || (Mathf.Abs(subidaSuave - alturaDireta) < 1e-4f && Mathf.Abs(frenteSuave - frenteDireta) < 1e-4f)))
            {
                alturaProx = Time.time + 0.3f;
                if (ResolverAltura(an, out float falta, out int nv))
                {
                    float d = falta + ALTURA_FOLGA; alturaDireta = Mathf.Clamp(pes.ElevacaoAplicada + d, ALTURA_MIN, SUBIDA_MAX); alturaPassos++;
                    // 26/11/2026 (P04 SENTAR): com a altura certa, corpo dentro do banco (encosto) -> 2 cm para a frente; mão abaixo do tampo -> sobe pelo braço
                    // v3: UMA medida — altura, ida à frente (procurada na memória, com a mesma malha assada) e mãos — e CONGELA
                    frenteDireta = Mathf.Min(FRENTE_MAX, Vector3.Dot(pes.FrenteAplicada, FrenteDoLugar()) + frenteNecessaria);
                    for (int k = 0; k < 2; k++) if (fundoMao[k] > 0f) pes.maoSobe[k] = Mathf.Min(0.10f, pes.maoSobe[k] + fundoMao[k]);
                    alturaResolvida = true; tCongelou = Time.time; reconferido = false;
                    Debug.Log($"[Assento] {name} em {lugar.nome}: corpo dentro {dentroCorpo}, mãos {fundoMao[0] * 1000f:F0}/{fundoMao[1] * 1000f:F0} mm -> frente {frenteDireta * 100f:F0} cm, mãos sobem {pes.maoSobe[0] * 1000f:F0}/{pes.maoSobe[1] * 1000f:F0} mm");
                    Debug.Log($"[Assento] {name} em {lugar.nome}: altura pela malha, passo {alturaPassos}{(alturaResolvida ? " CONGELADO" : "")}: pelve {-falta * 1000f:F1} mm do tampo ({nv} vértices) -> subida {alturaDireta * 100f:F1} cm");
                }
            }
            if (alturaResolvida && !reconferido && sentado && Time.time >= tCongelou + 1f && Mathf.Abs(subidaSuave - alturaDireta) < 1e-4f && Mathf.Abs(frenteSuave - frenteDireta) < 1e-4f)
            {
                reconferido = true;
                if (ResolverAltura(an, out float f2, out int n2)) Debug.Log($"[Assento] {name} em {lugar.nome}: conferência 1 s depois: pelve {-f2 * 1000f:F1} mm do tampo ({n2} vértices), corpo dentro {dentroCorpo}, mãos {fundoMao[0] * 1000f:F0}/{fundoMao[1] * 1000f:F0} mm abaixo do tampo, subida {pes.ElevacaoAplicada * 100f:F1} cm, frente {frenteSuave * 100f:F0} cm");
            }
            // 26/11 (Play sentarh8): a altura CONGELADA e conferida (pelve −4 mm) era trocada depois pela outra solução (subida 6,0 / frente 22) e a pelve
            // ia a +9…+31 mm do tampo; congelada, vale ela. O avanço para os pés alcançarem o chão (Morador.FrenteParaOsPes) soma na frente.
            float alvoS = alturaResolvida ? alturaDireta : vale ? subidaMed : alturaPassos > 0 ? alturaDireta : (sentado ? Provisoria(an) : 0f), alvoF = Mathf.Max(alturaResolvida ? frenteDireta : vale ? frenteMed : alturaPassos > 0 ? frenteDireta : 0f, m != null ? m.FrenteParaOsPes : 0f);   // 07/12/2026 (npcs6): FrenteParaOsPes é o TOTAL desde a pose sem frente (somar contava duas vezes a ida já aplicada)   // P04 FIX17: sem prova, a estimativa dos ossos (era 0: afundava)
            // 07/12/2026 (sessão 0f182f76, medido no Play: Banco_passeio_006/008/010 — lugar.pos 0,05 m do centro do banco, borda 0,19 m à frente;
            // a frente somada de 0,19–0,34 m punha a junta do quadril 0,25–0,43 m à frente do lugar = até 24 cm ALÉM da borda, corpo no ar):
            // a junta do quadril fica no máximo a QUADRIL_ATRAS_DA_BORDA atrás da borda do tampo (a pelve apoiada, a coxa passando da quina).
            if (sentado && !float.IsNaN(lugar.borda.x))   // só sentado: andando até o lugar a junta está longe e a conta não vale
            {
                var qd = an.GetBoneTransform(HumanBodyBones.Hips);
                if (qd != null)
                {
                    var semFrente = qd.position - pes.FrenteAplicada;   // pose do quadro anterior sem a frente que este componente aplicou
                    float maxF = Vector3.Dot(lugar.borda - semFrente, FrenteDoLugar()) - QUADRIL_ATRAS_DA_BORDA;
                    maxF = Mathf.Max(maxF, FRENTE_MIN);   // nunca recua além do mínimo de sempre
                    if (alvoF > maxF) alvoF = maxF;
                    if (frenteSuave > maxF) frenteSuave = maxF;
                }
            }
            if (subidaSuave == 0f && frenteSuave == 0f) { subidaSuave = alvoS; frenteSuave = alvoF; }
            float v = VEL * Time.deltaTime;
            subidaSuave = Mathf.MoveTowards(subidaSuave, alvoS, v); frenteSuave = Mathf.MoveTowards(frenteSuave, alvoF, v);
            var F = lugar.olhar; F.y = 0f; F = F.sqrMagnitude > 1e-6f ? F.normalized : transform.forward;
            pes.elevacao = peso * subidaSuave;
            pes.frente = F * (peso * frenteSuave);
            pes.suspenso = sentado;   // 25/11/2026 (P04 patch 12): sentado = pés soltos do plantio
            pes.plantarSentado = sentado && vale;
            Subida = pes.elevacao; Frente = peso * frenteSuave;
        }

        /// <summary>Antes da medida: osso do quadril a QUADRIL_SOBRE_ASSENTO × perna acima do topo do assento (LugaresCidade).</summary>
        float Provisoria(Animator an)
        {
            Transform q = an.GetBoneTransform(HumanBodyBones.Hips), c = an.GetBoneTransform(HumanBodyBones.LeftUpperLeg),
                      j = an.GetBoneTransform(HumanBodyBones.LeftLowerLeg), pe = an.GetBoneTransform(HumanBodyBones.LeftFoot);
            if (q == null || c == null || j == null || pe == null) return 0f;
            float perna = Vector3.Distance(c.position, j.position) + Vector3.Distance(j.position, pe.position);
            float quadril = q.position.y - pes.ElevacaoAplicada;
            return Mathf.Clamp(lugar.pos.y + QUADRIL_SOBRE_ASSENTO * perna - quadril, SUBIDA_MIN, SUBIDA_MAX);
        }

        /// <summary>P04 SENTAR: s sentado antes da altura pela malha; m que a pelve fica acima do tampo.</summary>
        public static float ALTURA_ESPERA = 3.0f, ALTURA_FOLGA = 0.002f, ALTURA_MIN = -0.30f;
        float alturaDireta, alturaProx, frenteDireta, frenteNecessaria; int alturaPassos, dentroCorpo; bool alturaResolvida; readonly float[] fundoMao = new float[2];
        /// <summary>Para a prova: a medida única do banco está congelada.</summary>
        public bool Congelado => alturaResolvida;
        float tCongelou; bool reconferido;
        Vector3 FrenteDoLugar() { var F = lugar.olhar; F.y = 0f; return F.sqrMagnitude > 1e-6f ? F.normalized : transform.forward; }

        /// <summary>Quanto falta (m) para o vértice mais baixo da pelve/coxas, como está AGORA na malha, ficar no tampo sob ele (faces de cima do assento).</summary>
        bool ResolverAltura(Animator an, out float falta, out int n)
        {
            falta = float.NegativeInfinity; n = 0;
            var g = GradeAssento.DoBanco(lugar, out _); if (g == null) return false;
            if (bake == null) bake = new Mesh();
            foreach (var smr in an.GetComponentsInChildren<SkinnedMeshRenderer>())
            {
                if (!smr.enabled || !smr.gameObject.activeInHierarchy || smr.sharedMesh == null) continue;
                var pv = Pelve(smr); if (pv == null) continue;
                smr.BakeMesh(bake, true);
                var M = Matrix4x4.TRS(smr.transform.position, smr.transform.rotation, Vector3.one); var vs = bake.vertices;
                for (int i = 0; i < vs.Length && i < pv.Length; i++)
                {
                    if (!pv[i]) continue; var w = M.MultiplyPoint3x4(vs[i]);
                    if (!g.TopoAbaixo(w, 0.45f, out float topo) || !TampoDoAssento(topo)) continue;
                    n++; if (topo - w.y > falta) falta = topo - w.y;
                }
            }
            dentroCorpo = 0; fundoMao[0] = fundoMao[1] = 0f;
            if (n < 8) return false;
            var sobe = Vector3.up * (falta + ALTURA_FOLGA); var corpo = new List<Vector3>();
            foreach (var smr in an.GetComponentsInChildren<SkinnedMeshRenderer>())
            {
                if (!smr.enabled || !smr.gameObject.activeInHierarchy || smr.sharedMesh == null) continue;
                var mv = Maos(smr);
                smr.BakeMesh(bake, true);
                var M = Matrix4x4.TRS(smr.transform.position, smr.transform.rotation, Vector3.one); var vs = bake.vertices;
                for (int i = 0; i < vs.Length; i++)
                {
                    var w = M.MultiplyPoint3x4(vs[i]) + sobe;
                    if (mv != null && i < mv.Length && mv[i] != 0)
                    {
                        if (g.Dentro(w) && g.TopoAbaixo(w + Vector3.up * 0.10f, 0.12f, out float tp) && TampoDoAssento(tp)) fundoMao[mv[i] - 1] = Mathf.Max(fundoMao[mv[i] - 1], tp - w.y + ALTURA_FOLGA);
                        continue;
                    }
                    corpo.Add(w); if (g.Dentro(w)) dentroCorpo++;
                }
            }
            // a menor ida à frente (0, 1, 2 … cm) em que NENHUM vértice do corpo (sem as mãos) fica dentro do banco: procurada aqui, de uma vez
            frenteNecessaria = 0f;
            if (dentroCorpo > 0)
            {
                var F = FrenteDoLugar();
                for (float f = 0.01f; f <= FRENTE_MAX + 1e-4f; f += 0.01f)
                {
                    bool algum = false; var df = F * f;
                    for (int i = 0; i < corpo.Count; i++) if (g.Dentro(corpo[i] + df)) { algum = true; break; }
                    frenteNecessaria = f; if (!algum) break;
                }
            }
            return true;
        }

        // ---- 26/11/2026 (P04 SENTAR v3): sentar/levantar com os clipes de cadeira do jogador (o passo está no clipe; a raiz não desliza)
        /// <summary>Liga o sentar/levantar pelos clipes cadeira_* do jogador em quem os tem.</summary>
        public static bool USAR_CLIPES_CADEIRA = true;
        /// <summary>Lidos dos .anim (× humanScale): RootT.z do cadeira_sentado (0,272) e a distância entre o idle e o começo em pé do cadeira_sentar (0,811).</summary>
        public static float CLIPE_SENTADO_Z = 0.272f, CLIPE_FRENTE = 0.811f;
        /// <summary>O corpo tem os três clipes de cadeira do jogador.</summary>
        public static bool Clipes(Personagem p) => USAR_CLIPES_CADEIRA && p != null && p.Duracao("cadeira_sentar") > 0.1f && p.Duracao("cadeira_levantar") > 0.1f && p.Tem("cadeira_sentado");
        /// <summary>"sentar"/"sentado"/"levantar" viram "cadeira_…" em quem tem os clipes; o resto passa igual.</summary>
        public static string Nome(Personagem p, string clipe) => Clipes(p) && (clipe == "sentar" || clipe == "sentado" || clipe == "levantar") ? "cadeira_" + clipe : clipe;
        static float Hs(Personagem p) => p != null && p.Animator != null && p.Animator.isHuman ? p.Animator.humanScale : 1f;
        /// <summary>Raiz (referencial do assento) em que o clipe cadeira_sentado deixa o quadril sobre o ponto de sentar <paramref name="assento"/>.</summary>
        public static Vector3 Raiz(Vector3 assento, float chaoY, float yaw, Personagem p) { var r = assento - Tri.Frente(yaw) * (CLIPE_SENTADO_Z * Hs(p)); return new Vector3(r.x, chaoY, r.z); }
        public static Vector3 Raiz(LugaresCidade.Lugar l, Personagem p) => Raiz(l.pos, l.chegada.y, Tri.YawDe(l.olhar), p);
        /// <summary>Onde o clipe cadeira_levantar deixa o corpo em pé, a partir da raiz do assento.</summary>
        public static Vector3 EmPe(Vector3 raiz, float yaw, Personagem p) => raiz + Tri.Frente(yaw) * (CLIPE_FRENTE * Hs(p));
        /// <summary>A raiz (referencial do clipe) para o clipe cadeira_sentar começar em pé exatamente em <paramref name="emPe"/> (onde o NPC está): sem salto.</summary>
        public static Vector3 RaizDe(Vector3 emPe, float yaw, Personagem p) => emPe - Tri.Frente(yaw) * (CLIPE_FRENTE * Hs(p));
        /// <summary>Destino do caminho para sentar no banco: onde o clipe cadeira_sentar começa em pé (sem os clipes, a chegada de sempre).</summary>
        public static Vector3 Chegada(LugaresCidade.Lugar l, Personagem p)
        {
            if (!Clipes(p)) return l.chegada;
            var e = EmPe(Raiz(l, p), Tri.YawDe(l.olhar), p); e = new Vector3(e.x, l.chegada.y, e.z);
            // o ponto tem de estar no NavMesh (o banco recorta a malha): o mais perto dele até 0,4 m; sem isso, a chegada de sempre
            return UnityEngine.AI.NavMesh.SamplePosition(e, out var h, 0.4f, UnityEngine.AI.NavMesh.AllAreas) ? h.position : l.chegada;
        }
        /// <summary>m do destino em que o NavMeshAgent para quando vai sentar no banco pelos clipes de cadeira (o normal é 0,25); "chegou" a mais 2 cm.</summary>
        public static float PARAR_NO_BANCO = 0.02f;
        /// <summary>s em que a raiz vai de onde o NPC parou até o referencial do assento, no começo do cadeira_sentar (casada com o primeiro passo do clipe).</summary>
        public static float MISTURA_RAIZ = 0.25f;
        /// <summary>04/12/2026 (ep. 6, Mãe/Pai do piquenique, bancos: pé pulando 20–75 cm na troca cadeira_levantar→idle_peso e idle/andar→cadeira_sentar):
        /// s da mistura na troca com a raiz mudando de referencial; a raiz vai da antiga à nova com o peso do mixer (Personagem.PesoMistura) e cada pé
        /// vai em linha reta da posição do clipe velho à do novo. Quem testa "ainda na troca" usa o tempo da fase &lt; MISTURA_TROCA (nunca PesoMistura &lt; 1,
        /// que vale para QUALQUER troca: o Tocar(sentado, 0,3) levaria o corpo sentado de volta).</summary>
        public static float MISTURA_TROCA = 0.25f;
        /// <summary>04/12/2026 (ep. 6): centro dos dois pés no 1º quadro de cada clipe, no referencial da raiz e dividido pelo humanScale (x = lado, y = frente),
        /// lido em pe_caso.txt (Mãe no piquenique 2 e 3, hs 0,8175): idle_peso (0,017…0,0245; 0,003…0,0045) e cadeira_sentar (0; 0,844).</summary>
        public static readonly Dictionary<string, Vector2> CENTRO_INICIO = new Dictionary<string, Vector2>
        { { "idle_peso", new Vector2(0.025f, 0.005f) }, { "cadeira_sentar", new Vector2(0f, 1.032f) } };
        /// <summary>04/12/2026: centro dos dois pés (mundo) agora.</summary>
        public static bool CentroPes(Personagem p, out Vector3 c)
        {
            c = default; var an = p != null ? p.Animator : null;
            var L = an != null && an.isHuman ? an.GetBoneTransform(HumanBodyBones.LeftFoot) : null;
            var R = an != null && an.isHuman ? an.GetBoneTransform(HumanBodyBones.RightFoot) : null;
            if (L == null || R == null) return false;
            c = (L.position + R.position) * 0.5f; return true;
        }
        /// <summary>04/12/2026 (ep. 6): raiz em que o 1º quadro de <paramref name="clipe"/> põe o centro dos pés onde ele está AGORA (pose do clipe velho),
        /// sem avaliar o clipe novo. Salvaguarda: sem ossos de pé, clipe sem constante ou resultado a mais de 0,25 m da <paramref name="reserva"/>
        /// (a conta antiga com CLIPE_FRENTE) → a reserva.</summary>
        public static Vector3 RaizPelosPes(Personagem p, string clipe, float yaw, float chaoY, Vector3 reserva)
        {
            reserva.y = chaoY;
            if (!CentroPes(p, out var c) || !CENTRO_INICIO.TryGetValue(clipe, out var k)) return reserva;
            var r = c - Tri.Rot(yaw) * (new Vector3(k.x, 0f, k.y) * Hs(p)); r.y = chaoY;
            var d = r - reserva; d.y = 0f;
            return d.magnitude > 0.25f ? reserva : r;
        }

        static bool CorpoVisivel(Animator an)
        {
            foreach (var r in an.GetComponentsInChildren<SkinnedMeshRenderer>())
                if (r.enabled && r.gameObject.activeInHierarchy && r.isVisible) return true;
            return false;
        }

        void Amostrar(Animator an)
        {
            var hips = an.GetBoneTransform(HumanBodyBones.Hips); var jE = an.GetBoneTransform(HumanBodyBones.LeftLowerLeg); var jD = an.GetBoneTransform(HumanBodyBones.RightLowerLeg);
            if (hips == null || jE == null || jD == null) return;
            // a pose já pode estar com a subida/ida à frente: mede sem elas
            Vector3 desfaz = Vector3.up * pes.ElevacaoAplicada + pes.FrenteAplicada;
            if (feitas == 0)
            {
                rot = Tri.Rot(Tri.YawDe(lugar.olhar));
                var h0 = hips.position - desfaz;
                origem = new Vector3(h0.x, transform.position.y, h0.z);
                var inv0 = Quaternion.Inverse(rot);
                var lh = inv0 * (h0 - origem); var le = inv0 * (jE.position - desfaz - origem); var ld = inv0 * (jD.position - desfaz - origem);
                hipY = lh.y; hipZ = lh.z; joelhoY = Mathf.Min(le.y, ld.y);
            }
            var inv = Quaternion.Inverse(rot);
            if (bake == null) bake = new Mesh();
            foreach (var smr in an.GetComponentsInChildren<SkinnedMeshRenderer>())
            {
                if (!smr.enabled || !smr.gameObject.activeInHierarchy || smr.sharedMesh == null) continue;
                smr.BakeMesh(bake, true);
                var M = Matrix4x4.TRS(smr.transform.position, smr.transform.rotation, Vector3.one);
                var vs = bake.vertices;
                if (!minimo.TryGetValue(smr, out var mn) || mn.Length != vs.Length)
                {
                    mn = new Vector3[vs.Length]; for (int i = 0; i < mn.Length; i++) mn[i] = new Vector3(0f, float.PositiveInfinity, 0f);
                    minimo[smr] = mn; pelve[smr] = Pelve(smr); maos[smr] = Maos(smr);   // P04 patch 12
                }
                for (int i = 0; i < vs.Length; i++) { var l = inv * (M.MultiplyPoint3x4(vs[i]) - desfaz - origem); if (l.y < mn[i].y) mn[i] = l; }
            }
            if (++feitas < Mathf.Max(1, AMOSTRAS)) return;
            Medir();
            // 25/11/2026 (P04 patch 12): sem solução -> sobe a coxa (10, 15, 20, 25°) e mede de novo com a pose nova; só depois de 25° o lugar é recusado
            if (SemSolucao && pes != null && pes.coxaAlto < COXA_MAX - 0.01f) { pes.coxaAlto = Mathf.Min(COXA_MAX, pes.coxaAlto < 1f ? 10f : pes.coxaAlto + 5f); minimo.Clear(); feitas = 0; sentadoHa = 0f; return; }
            // P04 patch 12 v2: mão dentro do tampo -> o braço sobe a mão (IK) o que falta e mede de novo (até 4 vezes, máx. 10 cm); a pose nova vem na amostra
            if (!SemSolucao && pes != null && (fundMao[0] > 0f || fundMao[1] > 0f))
            {
                if (remedidasMao < 4) { for (int k = 0; k < 2; k++) pes.maoSobe[k] = Mathf.Min(0.10f, pes.maoSobe[k] + fundMao[k]); remedidasMao++; minimo.Clear(); feitas = 0; sentadoHa = 0f; return; }
                SemSolucao = true; Debug.Log($"[Assento] {name}: mão ainda {fundMao[0]*1000:F0}/{fundMao[1]*1000:F0} mm dentro de {lugar.nome} depois de 4 medidas");
            }
            Medido = true; minimo.Clear(); feitas = 0;
        }

        void Medir()
        {
            var g = GradeAssento.DoBanco(lugar, out var nomes);
            BancoMedido = nomes;
            if (g == null) { subidaMed = Provisoria(medidoEm); frenteMed = 0f; SemSolucao = true; Debug.LogWarning($"[Assento] {name}: banco sem malha legível em {lugar.nome}"); return; }
            var pts = new List<Vector3>(); var bumbum = new List<Vector3>();
            var maoE = new List<Vector3>(); var maoD = new List<Vector3>();   // P04 patch 12 v2
            foreach (var kv in minimo)
            {
                pelve.TryGetValue(kv.Key, out var pv);   // P04 patch 12: bumbum = só a pelve (osso Hips/UpLeg), nunca mão/antebraço
                maos.TryGetValue(kv.Key, out var mv);
                for (int i = 0; i < kv.Value.Length; i++)
                {
                    var l = kv.Value[i];
                    if (float.IsInfinity(l.y) || l.y < joelhoY - ABAIXO_JOELHO || l.y > hipY + ACIMA_QUADRIL) continue;
                    if (mv != null && i < mv.Length && mv[i] != 0) { (mv[i] == 1 ? maoE : maoD).Add(l); continue; }   // P04 patch 12 v2: mão à parte
                    pts.Add(l);
                    if (l.z < hipZ + BUMBUM_FRENTE && l.y < hipY + 0.05f && (pv == null || (i < pv.Length && pv[i]))) bumbum.Add(l);
                }
            }
            Pontos = pts.Count;
            int menos = int.MaxValue; float melhorS = 0f, melhorF = 0f, melhorB = float.NaN; bool achou = false;
            // a menor ida à frente primeiro (0, +1, −1, +2 … cm)
            int n = Mathf.RoundToInt(Mathf.Max(-FRENTE_MIN, FRENTE_MAX) / FRENTE_PASSO);
            for (int k = 0; k <= 2 * n && !achou; k++)
            {
                float f = (k % 2 == 1 ? 1 : -1) * ((k + 1) / 2) * FRENTE_PASSO;
                if (f < FRENTE_MIN - 1e-4f || f > FRENTE_MAX + 1e-4f) continue;
                // subida: o maior (topo do assento sob o vértice − vértice) do bumbum
                float s = float.NegativeInfinity; int comTopo = 0;
                foreach (var l in bumbum)
                {
                    var w = Mundo(l, 0f, f);
                    if (!g.TopoAbaixo(w, 0.30f, out float topo) || !TampoDoAssento(topo)) continue;
                    comTopo++; s = Mathf.Max(s, topo - w.y);
                }
                if (comTopo < 8) continue;                     // o bumbum saiu do assento
                s = Mathf.Clamp(s + FOLGA, SUBIDA_MIN, SUBIDA_MAX);
                int dentro = 0; float bmin = float.PositiveInfinity;
                foreach (var l in pts) if (g.Dentro(Mundo(l, s, f))) dentro++;
                foreach (var l in bumbum) { var w = Mundo(l, s, f); if (g.TopoAbaixo(w, 0.05f, out float topo) && TampoDoAssento(topo)) bmin = Mathf.Min(bmin, w.y - topo); }
                if (dentro < menos) { menos = dentro; melhorS = s; melhorF = f; melhorB = bmin; }
                achou = dentro == 0;
            }
            subidaMed = menos == int.MaxValue ? Provisoria(medidoEm) : melhorS; frenteMed = melhorF; Dentro = menos == int.MaxValue ? -1 : menos;
            Bumbum = melhorB; SemSolucao = !achou;
            // P04 patch 12 v2: quanto cada mão está DENTRO do tampo na solução do corpo (o mais fundo + 1 mm); 0 = fora
            fundMao[0] = fundMao[1] = 0f;
            for (int k = 0; k < 2 && achou; k++) foreach (var l in (k == 0 ? maoE : maoD)) { var w = Mundo(l, melhorS, melhorF); if (g.Dentro(w) && g.TopoAbaixo(w + Vector3.up * 0.10f, 0.12f, out float tp) && TampoDoAssento(tp)) fundMao[k] = Mathf.Max(fundMao[k], tp - w.y + 0.001f); }
            if (menos == int.MaxValue)
            {
                int com0 = 0; foreach (var l in bumbum) if (g.TopoAbaixo(Mundo(l, 0f, 0f), 0.30f, out _)) com0++;
                Debug.LogWarning($"[Assento] {name}: bumbum {bumbum.Count} vértices, {com0} com assento embaixo (frente 0); origem {origem:F2} quadril {hipY:F3}/{hipZ:F3} joelho {joelhoY:F3} lugar {lugar.pos:F2}");
            }
            Debug.Log($"[Assento] {name} em {lugar.nome}: {(achou ? "ok" : "SEM SOLUÇÃO")} subida {subidaMed * 100f:F1} cm, frente {frenteMed * 100f:F0} cm | vértices dentro {Dentro} de {Pontos} | bumbum {Bumbum * 1000f:F1} mm | banco [{nomes}]");
        }

        Vector3 Mundo(Vector3 l, float subida, float frente) => origem + rot * (l + new Vector3(0f, subida, frente));
    }

    /// <summary>
    /// P04: triângulos do banco (do mundo) numa grade XZ de <see cref="CELULA"/> m, para raios verticais: ponto dentro (cascas acima
    /// com sinal) e o topo mais alto abaixo do ponto. A mesma conta da GradeCadeira (Objetos), no mundo.
    /// </summary>
    public class GradeAssento
    {
        public static float CELULA = 0.02f;
        readonly List<Vector3> ta = new List<Vector3>(), tb = new List<Vector3>(), tc = new List<Vector3>(); readonly List<float> sinal = new List<float>();
        List<int>[] cel; float x0, z0; int nx, nz; Bounds lim;
        static readonly Dictionary<string, GradeAssento> cache = new Dictionary<string, GradeAssento>();

        /// <summary>Colisores do banco do lugar (malha ou caixa; nada de gente, chão ou prédio) em volta do assento; null sem triângulos.</summary>
        public static GradeAssento DoBanco(LugaresCidade.Lugar l, out string nomes)
        {
            var cs = Physics.OverlapBox(l.pos + Vector3.up * 0.05f, new Vector3(0.95f, 0.6f, 0.95f), Quaternion.identity, Tri.MascaraCenario, QueryTriggerInteraction.Ignore);
            var lista = new List<Collider>(); var sb = new System.Text.StringBuilder();
            foreach (var c in cs)
            {
                if (c == null || !c.enabled) continue;
                var b = c.bounds; if (b.size.x > 7f || b.size.z > 7f || b.size.y > 2.5f) continue;     // chão, prédio
                if (b.max.y < l.chegada.y + 0.12f) continue;                                          // piso, calçada, meio-fio
                if (c.GetComponentInParent<Morador>() != null || c.GetComponentInParent<Jogador>() != null) continue;
                if (!EhBanco(c.transform)) continue;   // 26/11/2026 (P04 SENTAR): a lixeira ao lado entrava como "banco" (log: banco [Lixeira_013,Banco_027])
                lista.Add(c); if (sb.Length > 0) sb.Append(','); sb.Append(c.name);
            }
            nomes = sb.ToString();
            string chave = nomes + "@" + l.pos.ToString("F2");
            if (cache.TryGetValue(chave, out var g0) && g0 != null) return g0;
            var g = new GradeAssento(); bool prim = true;
            foreach (var c in lista)
            {
                if (c is MeshCollider mc && mc.sharedMesh != null && mc.sharedMesh.isReadable) g.Somar(mc.sharedMesh, mc.transform.localToWorldMatrix, ref prim);
                else if (c is MeshCollider mc2)
                {
                    // 23/11/2026 (Play): a malha do colisor do banco não é legível no jogo ("banco sem malha legível em Banco_026");
                    // a do visual é (Mobiliario/Alameda/Bosque/Palco.asset, m_IsReadable 1): o MeshFilter do próprio objeto ou o do
                    // objeto visual com o nome do original (o colisor do núcleo se chama "<nome>_colisor")
                    var mf = mc2.GetComponent<MeshFilter>();
                    if (mf == null || mf.sharedMesh == null || !mf.sharedMesh.isReadable)
                    {
                        var nome = mc2.name.EndsWith("_colisor") ? mc2.name.Substring(0, mc2.name.Length - "_colisor".Length) : mc2.name;
                        var vis = GameObject.Find(nome); mf = vis != null ? vis.GetComponent<MeshFilter>() : null;
                    }
                    if (mf != null && mf.sharedMesh != null && mf.sharedMesh.isReadable) g.Somar(mf.sharedMesh, mf.transform.localToWorldMatrix, ref prim);
                }
                else if (c is BoxCollider bc) g.Somar(Caixa(), bc.transform.localToWorldMatrix * Matrix4x4.TRS(bc.center, Quaternion.identity, bc.size), ref prim);
            }
            if (g.ta.Count == 0) return null;   // 26/11 (sentarh9, Morador 35: "banco sem malha legível" o Play inteiro): a 1ª consulta, com o setor ainda chegando, guardava o vazio para sempre; vazio não vai mais para o cache
            g.Indexar(); cache[chave] = g; return g;
        }

        /// <summary>O colisor é de um banco (nome dele ou de até 2 pais começa por "banco" ou contém "_banco"/"bench").</summary>
        static bool EhBanco(Transform t)
        {
            for (int i = 0; i < 3 && t != null; i++, t = t.parent)
            {
                var n = t.name.ToLowerInvariant();
                if (n.StartsWith("banco") || n.Contains("_banco") || n.Contains("bench")) return true;
            }
            return false;
        }

        static Mesh caixa;
        static Mesh Caixa()
        {
            if (caixa != null) return caixa;
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube); caixa = go.GetComponent<MeshFilter>().sharedMesh; Object.Destroy(go); return caixa;
        }

        void Somar(Mesh m, Matrix4x4 M, ref bool prim)
        {
            var vs = m.vertices; double vol = 0; int i0 = ta.Count;
            for (int sm = 0; sm < m.subMeshCount; sm++)
            {
                if (m.GetTopology(sm) != MeshTopology.Triangles) continue;
                var tr = m.GetTriangles(sm);
                for (int i = 0; i + 2 < tr.Length; i += 3)
                {
                    Vector3 a = M.MultiplyPoint3x4(vs[tr[i]]), b = M.MultiplyPoint3x4(vs[tr[i + 1]]), c = M.MultiplyPoint3x4(vs[tr[i + 2]]);
                    var n = Vector3.Cross(b - a, c - a);
                    vol += Vector3.Dot(a, Vector3.Cross(b, c));
                    if (prim) { lim = new Bounds(a, Vector3.zero); prim = false; }
                    lim.Encapsulate(a); lim.Encapsulate(b); lim.Encapsulate(c);
                    if (Mathf.Abs(n.y) < 1e-10f) continue;
                    ta.Add(a); tb.Add(b); tc.Add(c); sinal.Add(Mathf.Sign(n.y));
                }
            }
            if (vol < 0) for (int i = i0; i < sinal.Count; i++) sinal[i] = -sinal[i];   // normais para dentro: inverte
        }

        void Indexar()
        {
            x0 = lim.min.x; z0 = lim.min.z;
            nx = Mathf.CeilToInt(lim.size.x / CELULA) + 1; nz = Mathf.CeilToInt(lim.size.z / CELULA) + 1;
            cel = new List<int>[nx * nz];
            for (int t = 0; t < ta.Count; t++)
            {
                float mnx = Mathf.Min(ta[t].x, Mathf.Min(tb[t].x, tc[t].x)), mxx = Mathf.Max(ta[t].x, Mathf.Max(tb[t].x, tc[t].x));
                float mnz = Mathf.Min(ta[t].z, Mathf.Min(tb[t].z, tc[t].z)), mxz = Mathf.Max(ta[t].z, Mathf.Max(tb[t].z, tc[t].z));
                int i0 = Mathf.Clamp((int)((mnx - x0) / CELULA), 0, nx - 1), i1 = Mathf.Clamp((int)((mxx - x0) / CELULA), 0, nx - 1);
                int k0 = Mathf.Clamp((int)((mnz - z0) / CELULA), 0, nz - 1), k1 = Mathf.Clamp((int)((mxz - z0) / CELULA), 0, nz - 1);
                for (int i = i0; i <= i1; i++) for (int k = k0; k <= k1; k++) { int id = k * nx + i; if (cel[id] == null) cel[id] = new List<int>(); cel[id].Add(t); }
            }
        }

        /// <summary>Raio vertical em p: cascas acima (&gt; 0 = dentro) e a superfície de cima mais alta abaixo de p.</summary>
        void Consultar(Vector3 p, out int voltas, out float abaixo)
        {
            voltas = 0; abaixo = float.NegativeInfinity;
            if (p.x < x0 || p.z < z0) return;
            int i = (int)((p.x - x0) / CELULA), k = (int)((p.z - z0) / CELULA);
            if (i >= nx || k >= nz) return;
            var l = cel[k * nx + i]; if (l == null) return;
            float s = 0f;
            foreach (int t in l)
            {
                Vector3 a = ta[t], b = tb[t], c = tc[t];
                float d = (b.z - c.z) * (a.x - c.x) + (c.x - b.x) * (a.z - c.z); if (Mathf.Abs(d) < 1e-12f) continue;
                float l1 = ((b.z - c.z) * (p.x - c.x) + (c.x - b.x) * (p.z - c.z)) / d, l2 = ((c.z - a.z) * (p.x - c.x) + (a.x - c.x) * (p.z - c.z)) / d, l3 = 1f - l1 - l2;
                if (l1 < 0f || l2 < 0f || l3 < 0f) continue;
                float yc = l1 * a.y + l2 * b.y + l3 * c.y;
                if (yc > p.y) s += sinal[t];
                else if (sinal[t] > 0f && yc > abaixo) abaixo = yc;
            }
            voltas = Mathf.RoundToInt(s);
        }

        public bool Dentro(Vector3 p) { Consultar(p, out int v, out _); return v > 0; }

        /// <summary>Topo (superfície de cima) mais alto abaixo de p + <paramref name="busca"/> m; false se não houver.</summary>
        public bool TopoAbaixo(Vector3 p, float busca, out float topo)
        {
            Consultar(p + Vector3.up * busca, out _, out topo);
            return !float.IsNegativeInfinity(topo) && topo > p.y - 0.5f;
        }
    }
}
