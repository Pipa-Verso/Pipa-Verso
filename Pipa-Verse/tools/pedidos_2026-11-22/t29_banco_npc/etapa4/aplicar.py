# -*- coding: utf-8 -*-
"""
23/11/2026 (T29 etapa 4): NPC sentado no banco sem as pernas no assento, pés no chão, costas fora do encosto.
Base = as 15 edições da etapa 3 (assento medido no banco real, IK das pernas, tornozelo da LEI), com 3 correções pelo log e3:
  (a) ALTURA pela MALHA: a etapa 3 punha o osso do quadril a 0,083 x perna acima do assento (regra da cadeira) -> coxas/nádegas
      20 mm dentro (638–665 vért. no Malandro). Agora, sentado, a malha assada (só a parte sobre o assento, ±20 cm do meio do lugar)
      é medida (0,2 s nas 6 primeiras, depois a cada 2 s) e a diferença para BANCO_FOLGA_PELE (3 mm) vira subida extra do quadril;
      os pés continuam no chão pelo IK (o joelho dobra), ao contrário da etapa 2 (corpo inteiro subia, pés 9–14 cm no ar).
  (b) FRENTE pela COXA: a regra "joelho 4 cm além da borda" pediu 13–30 cm (bateu no limite de 0,30) e jogou o corpo na quina.
      Agora o quadril vai para borda − BANCO_COXA_NO_ASSENTO x coxa (55 % da coxa apoiada), limitado a −10…+15 cm; o encosto só empurra.
  (d) CHEGADA DO BANCO no jogo (LugaresCidade.ChegadaBanco): a do Banco_025 caía no NavMesh 0,31 m acima do chão (o 11 nunca sentou);
      agora só NavMesh no chão real (|y − chão| < 0,08 m) e com caminho completo da calçada, procurado ao longo da frente; senão o
      lugar sai da lista (LugaresCidade.BancosRejeitados).
  (c) PÉ ABAIXO DO CHÃO (−15 mm): o contato da sola corrige em 3 passes e só para com a folga em 0…4 mm (antes parava com |f| <= 4 mm
      e deixava o pé abaixo do chão).
Prova corrigida: t29_banco4.cs (acha os 3 moradores e só usa banco com caminho até a chegada).
Edições pontuais em 4 arquivos do Unity. Cada trecho "antes" tem de aparecer EXATAMENTE 1 vez; se qualquer um não bater, NADA é
gravado (sai com código 1). Uso:
    python aplicar.py --conferir     # só confere que todos os trechos batem (não grava)
    python aplicar.py                # grava (pegar a trava do Unity antes: mkdir tools/.trava_unity; nunca com o Play rodando)
    python aplicar.py --desfazer     # volta as cópias de etapa4/antes/*_2026-11-23.cs
Também copia o script de prova t29_banco4.cs para tools/ue/rs/.
"""
import os, sys, shutil

RAIZ = r"D:\Pipa Verse\Pipa-Verse"
S = os.path.join(RAIZ, r"PipaVerse-Unity63\Assets\PipaVerse\Scripts")
AQUI = os.path.dirname(os.path.abspath(__file__))
ANTES = os.path.join(AQUI, "antes")
ARQ = {
    "Lugares": os.path.join(S, r"Mundo\LugaresCidade.cs"),
    "Pes": os.path.join(S, r"Avatar\PesNoChaoNpc.cs"),
    "Agenda": os.path.join(S, r"Mundo\AgendaNpc.cs"),
    "Ocupante": os.path.join(S, r"GTA4\Populacao\OcupanteCenario.cs"),
}

E = []  # (arquivo, antes, depois)

# ------------------------------------------------------------------ LugaresCidade: borda da frente, encosto e altura do assento
E.append(("Lugares",
"""            public Tipo tipo; public Vector3 pos; public Vector3 olhar; public Vector3 chegada; public int cap = 1, ocupado; public string nome;
""",
"""            public Tipo tipo; public Vector3 pos; public Vector3 olhar; public Vector3 chegada; public int cap = 1, ocupado; public string nome;
            /// <summary>23/11/2026 (T29 etapa 3): banco — ponto da BORDA DA FRENTE do assento (no topo, no meio deste lugar), medido na
            /// geometria do banco por raios; NaN se não medido.</summary>
            public Vector3 borda = new Vector3(float.NaN, float.NaN, float.NaN);
            /// <summary>23/11/2026 (T29 etapa 3): m da borda da frente até a frente do encosto (para trás); NaN = banco sem encosto.</summary>
            public float encosto = float.NaN;
            /// <summary>23/11/2026 (T29 etapa 3): altura (y do mundo) do topo do assento medida perto da borda; NaN se não medida.</summary>
            public float alturaAssento = float.NaN;
"""))

E.append(("Lugares",
"""                if (!NoNavMesh(chegada, out var cq, 0.8f)) continue;
                lugares.Add(new Lugar { tipo = Tipo.Banco, pos = pos + Vector3.up * assento, olhar = frente, chegada = cq, nome = nome });
""",
"""                if (!ChegadaBanco(nome, k, chegada, frente, out var cq)) continue;   // 23/11/2026 (T29 etapa 4): só chegada no chão, com caminho
                var lb = new Lugar { tipo = Tipo.Banco, pos = pos + Vector3.up * assento, olhar = frente, chegada = cq, nome = nome };
                MedirAssento(lb, s, frente, b, chao);   // 23/11/2026 (T29 etapa 3)
                lugares.Add(lb);
"""))

E.append(("Lugares",
"""        bool Banco(string nome, Bounds? bb)
        {
""",
"""        /// <summary>
        /// 23/11/2026 (T29 etapa 3, pernas dentro do assento): o "sentado" punha o quadril no MEIO do banco (+5 cm) e ~10 cm abaixo do
        /// assento. Aqui o perfil do banco é medido por raios de cima a cada 2 cm na direção da frente, no meio deste lugar: o último ponto
        /// na altura de assento (0,30–0,62 m do chão) é a borda da frente; o primeiro acima de 0,65 m atrás do assento é o encosto. A
        /// altura do assento é a média do topo nos 12 cm antes da borda (onde a coxa apoia). Mesma ideia do Objetos.MedirCadeira.
        /// </summary>
        void MedirAssento(Lugar l, Vector3 meio, Vector3 frente, Bounds b, float chao)
        {
            const float passo = 0.02f;
            float alcance = Mathf.Max(b.size.x, b.size.z) * 0.5f + 0.1f;
            float bordaT = float.NaN, encT = float.NaN;
            var topos = new List<KeyValuePair<float, float>>();
            for (float t = -alcance; t <= alcance + 1e-4f; t += passo)
            {
                var q = meio + frente * t;
                if (!Physics.Raycast(new Vector3(q.x, b.max.y + 0.2f, q.z), Vector3.down, out var hit, b.size.y + 0.6f, Tri.MascaraCenario, QueryTriggerInteraction.Ignore)) continue;
                float h = hit.point.y - chao;
                if (h > 0.3f && h < 0.62f) { if (float.IsNaN(bordaT) || t > bordaT) bordaT = t; topos.Add(new KeyValuePair<float, float>(t, hit.point.y)); }
            }
            if (float.IsNaN(bordaT)) return;
            // encosto: andando da borda para trás, o primeiro ponto acima de 0,65 m
            for (float t = bordaT; t >= -alcance - 1e-4f; t -= passo)
            {
                var q = meio + frente * t;
                if (Physics.Raycast(new Vector3(q.x, b.max.y + 0.2f, q.z), Vector3.down, out var hit, b.size.y + 0.6f, Tri.MascaraCenario, QueryTriggerInteraction.Ignore)
                    && hit.point.y - chao > 0.65f) { encT = t; break; }
            }
            float soma = 0f; int n = 0;
            foreach (var kv in topos) if (kv.Key >= bordaT - 0.12f) { soma += kv.Value; n++; }
            if (n == 0) return;
            l.alturaAssento = soma / n;
            l.borda = new Vector3(meio.x, l.alturaAssento, meio.z) + frente * (bordaT + passo * 0.5f);
            l.encosto = float.IsNaN(encT) ? float.NaN : (bordaT + passo * 0.5f) - (encT + passo * 0.5f);
        }

        /// <summary>23/11/2026 (T29 etapa 4): lugares de banco rejeitados (chegada fora do chão ou sem caminho), "Banco_xxx#k". Para a prova.</summary>
        public static readonly List<string> BancosRejeitados = new List<string>();

        /// <summary>
        /// 23/11/2026 (T29 etapa 4, e3: "Morador da cidade 11" nunca sentou no Banco_025): a chegada era o NavMesh mais perto num raio de
        /// 0,8 m e caiu a 0,434 m de altura, 0,31 m ACIMA do chão real em frente ao banco (NavMesh do assento antes de o obstáculo do banco
        /// recortar): o caminho falhava (SemCaminho) e a agenda desistia em ~1 s. Agora a chegada é procurada ao longo da frente
        /// (0,45…0,85 m do banco, de 10 em 10 cm): o NavMesh tem de estar no chão real (raio para baixo no cenário, |y − chão| menor que
        /// 0,08 m) e ter caminho COMPLETO a partir da calçada do bairro (NavMesh 2 m à frente). Nenhuma serve = este lugar não entra.
        /// </summary>
        static bool ChegadaBanco(string nome, int k, Vector3 chegada, Vector3 frente, out Vector3 cq)
        {
            for (float d = 0f; d <= 0.40f + 1e-4f; d += 0.10f)
            {
                var p = chegada + frente * d;
                float ch = Chao(p + Vector3.up * 0.3f, 0.3f);
                if (float.IsNaN(ch)) continue;
                var noChao = new Vector3(p.x, ch, p.z);
                if (!NoNavMesh(noChao, out var q, 0.3f) || Mathf.Abs(q.y - ch) >= 0.08f) continue;
                if (!NoNavMesh(noChao + frente * 2f, out var calcada, 1.5f)) continue;
                var cam = new NavMeshPath();
                if (!NavMesh.CalculatePath(calcada, q, NavMesh.AllAreas, cam) || cam.status != NavMeshPathStatus.PathComplete) continue;
                cq = q; return true;
            }
            BancosRejeitados.Add(nome + "#" + k);
            cq = chegada; return false;
        }

        bool Banco(string nome, Bounds? bb)
        {
"""))

# ------------------------------------------------------------------ PesNoChaoNpc: quadril no assento + IK das pernas até o chão
E.append(("Pes",
"""            dedoD = anim.GetBoneTransform(HumanBodyBones.RightToes);
""",
"""            dedoD = anim.GetBoneTransform(HumanBodyBones.RightToes);
            MedirNeutroTornozelo();   // 23/11/2026 (T29 etapa 3): neutro do tornozelo deste avatar (pose de ligação, em pé)
"""))

E.append(("Pes",
"""            var antes = quadril.localPosition;
            Ajustar();
""",
"""            var antes = quadril.localPosition;
            Ajustar();
            AjustarBanco();   // 23/11/2026 (T29 etapa 3): sentado no banco — quadril no assento, pés no chão pelo IK
"""))

E.append(("Pes",
"""        Vector3? quadrilDeixado; Quaternion rotDeixada;
""",
"""        Vector3? quadrilDeixado; Quaternion rotDeixada;

        // ------------------------------------------------------------------ 23/11/2026 (T29 etapa 3): sentado no BANCO da cidade
        // Medido no Play (etapa 2): a pose "sentado" do jogador, com os pés no chão, deixa o quadril ~10 cm abaixo do assento de 0,46 m
        // e o lugar ficava no MEIO do banco: coxas/panturrilhas até 20 mm dentro do assento, costas no encosto. Subir o corpo inteiro
        // deixou os pés 9–14 cm no ar (REPROVADO). Agora, depois do ajuste dos pés: o QUADRIL vai para a altura medida do assento
        // (LugaresCidade.Lugar.alturaAssento + BANCO_QUADRIL × perna) e para a frente até os joelhos passarem da borda da frente
        // (BANCO_JOELHO_ALEM) e as costas saírem do encosto (BANCO_COSTAS); cada PÉ volta ao lugar dele no chão pelo IK de dois ossos
        // (o joelho dobra/abre o que precisar), joelho limitado a 0…BANCO_JOELHO_MAX° e tornozelo a ±BANCO_TORNOZELO_DELTA° da pose
        // aprovada do clipe (que já está dentro da LEI 20°/35°). Quem liga é a agenda/cenário, com peso 0→1 no sentar e 1→0 no levantar.

        /// <summary>T29 etapa 3: banco em que está sentado (null = nada a fazer) e peso da correção (0 em pé … 1 sentado).</summary>
        public void SentarNoBanco(LugaresCidade.Lugar l, float peso)
        {
            var novo = l != null && !float.IsNaN(l.alturaAssento) && !float.IsNaN(l.borda.x) ? l : null;
            if (novo != banco) { bancoExtra = 0f; bancoMedidas = 0; bancoProxMedir = 0f; BancoPeleAssento = float.NaN; }   // etapa 4
            banco = novo;
            bancoPeso = banco == null ? 0f : Mathf.Clamp01(peso);
        }
        [System.NonSerialized] public LugaresCidade.Lugar banco;
        [System.NonSerialized] public float bancoPeso;
        /// <summary>Osso do quadril acima do topo do assento, × perna (o mesmo da cadeira: Objetos.AjusteCadeira.QUADRIL_SOBRE_ASSENTO).</summary>
        public static float BANCO_QUADRIL = 0.083f;
        /// <summary>m que o centro do joelho fica à frente da borda do assento (a parte de baixo da coxa não pega a quina).</summary>
        public static float BANCO_JOELHO_ALEM = 0.04f;
        /// <summary>Pele das costas atrás dos ossos da coluna, × perna.</summary>
        public static float BANCO_COSTAS = 0.15f;
        /// <summary>m de folga das costas até a frente do encosto.</summary>
        public static float BANCO_FOLGA_ENCOSTO = 0.015f;
        /// <summary>LEI: joelho só dobra 0…140°.</summary>
        public static float BANCO_JOELHO_MAX = 140f;
        /// <summary>° que o tornozelo pode mudar em relação ao clipe "sentado" aprovado (LEI 20° cima / 35° baixo no total).</summary>
        public static float BANCO_TORNOZELO_DELTA = 15f;
        /// <summary>m/s da correção depois de entrar (gestos mexem o tronco: sem tranco).</summary>
        public static float BANCO_VEL = 0.6f;
        float bancoDy, bancoDf; bool bancoTinha;
        static readonly HumanBodyBones[] OssosCostas = { HumanBodyBones.Spine, HumanBodyBones.Chest, HumanBodyBones.UpperChest, HumanBodyBones.Neck };
        /// <summary>Para a prova: subida (m) e ida à frente (m) aplicadas, maior dobra do joelho (°), maior mudança do tornozelo (°),
        /// maior folga |sola−chão| (m) depois do IK, e se algum pé não alcançou o chão.</summary>
        public float BancoSubida { get; private set; }
        public float BancoFrente { get; private set; }
        public float BancoJoelho { get; private set; }
        public float BancoTornozelo { get; private set; }
        public float BancoFolgaPe { get; private set; }
        public bool BancoPendurado { get; private set; }

        void AjustarBanco()
        {
            if (banco == null || bancoPeso <= 1e-3f) { bancoTinha = false; return; }
            var cE = anim.GetBoneTransform(HumanBodyBones.LeftUpperLeg); var cD = anim.GetBoneTransform(HumanBodyBones.RightUpperLeg);
            var jE = anim.GetBoneTransform(HumanBodyBones.LeftLowerLeg); var jD = anim.GetBoneTransform(HumanBodyBones.RightLowerLeg);
            if (cE == null || cD == null || jE == null || jD == null || peE == null || peD == null) return;
            float perna = Vector3.Distance(cE.position, jE.position) + Vector3.Distance(jE.position, peE.position);
            var F = banco.olhar; F.y = 0f; if (F.sqrMagnitude < 1e-6f) return; F.Normalize();
            float bordaF = Vector3.Dot(banco.borda, F);

            // 1) altura: osso do quadril na altura do assento medido + o que a MALHA mediu que falta (etapa 4)
            float dy = banco.alturaAssento + BANCO_QUADRIL * perna + bancoExtra - quadril.position.y;
            // 2) frente (etapa 4): 55 % da coxa apoiada — quadril em borda − BANCO_COXA_NO_ASSENTO x coxa (e3: a regra do joelho pedia
            //    13–30 cm e jogava o corpo na quina); o joelho ainda passa da borda (o que for maior, até BANCO_FRENTE_MAX)
            float coxa = 0.5f * (Vector3.Distance(cE.position, jE.position) + Vector3.Distance(cD.position, jD.position));
            float dF = bordaF - BANCO_COXA_NO_ASSENTO * coxa - Vector3.Dot(quadril.position, F);
            float joelhoF = Mathf.Min(Vector3.Dot(jE.position, F), Vector3.Dot(jD.position, F));
            dF = Mathf.Max(dF, Mathf.Min(BANCO_FRENTE_MAX, bordaF + BANCO_JOELHO_ALEM - joelhoF));
            // 3) costas fora do encosto (o osso mais de trás da coluna − espessura das costas)
            if (!float.IsNaN(banco.encosto))
            {
                float encF = bordaF - banco.encosto, costas = Vector3.Dot(quadril.position, F);
                foreach (var hb in OssosCostas)
                {
                    var t = anim.GetBoneTransform(hb); if (t != null) costas = Mathf.Min(costas, Vector3.Dot(t.position, F));
                }
                float falta = encF + BANCO_FOLGA_ENCOSTO - (costas + dF - BANCO_COSTAS * perna);
                if (falta > 0f) dF += falta;
            }
            dy = Mathf.Clamp(dy, -0.08f, 0.25f); dF = Mathf.Clamp(dF, -0.10f, BANCO_FRENTE_MAX);
            if (!bancoTinha) { bancoDy = dy; bancoDf = dF; bancoTinha = true; }
            else { float v = BANCO_VEL * Time.deltaTime; bancoDy = Mathf.MoveTowards(bancoDy, dy, v); bancoDf = Mathf.MoveTowards(bancoDf, dF, v); }

            // pés do clipe, já no chão pelo Ajustar: é aqui que eles ficam (andam para a frente junto com o corpo)
            float w = bancoPeso;
            Vector3 pE0 = peE.position, pD0 = peD.position; Quaternion rE0 = peE.rotation, rD0 = peD.rotation;
            float aE0 = AnguloTornozelo(jE, peE, dedoE), aD0 = AnguloTornozelo(jD, peD, dedoD);
            quadril.position += (F * bancoDf + Vector3.up * bancoDy) * w;
            BancoSubida = bancoDy * w; BancoFrente = bancoDf * w; BancoJoelho = 0f; BancoTornozelo = 0f; BancoFolgaPe = 0f; BancoPendurado = false;
            PernaNoChao(cE, jE, peE, dedoE, pE0 + F * (bancoDf * w), rE0, aE0, F, 0);
            PernaNoChao(cD, jD, peD, dedoD, pD0 + F * (bancoDf * w), rD0, aD0, F, 1);
            MedirPeleNoAssento(F, bordaF);   // etapa 4: mede a malha já corrigida e ajusta a subida extra
        }

        // ------------------------------------------------------------------ 23/11/2026 (T29 etapa 4): altura pela MALHA
        /// <summary>Fração da coxa apoiada no assento (o resto, com o joelho, passa da borda da frente).</summary>
        public static float BANCO_COXA_NO_ASSENTO = 0.55f;
        /// <summary>m máximos que o quadril vai para a frente do lugar.</summary>
        public static float BANCO_FRENTE_MAX = 0.15f;
        /// <summary>m de pele acima do topo do assento (LEI: nada entra; contato a no máximo 8 mm).</summary>
        public static float BANCO_FOLGA_PELE = 0.003f;
        /// <summary>m de profundidade do assento a partir da borda da frente, e meia largura (lado) medida.</summary>
        public static float BANCO_PROFUNDIDADE = 0.45f, BANCO_MEIA_LARGURA = 0.20f;
        float bancoExtra, bancoProxMedir; int bancoMedidas; Mesh bancoMalha; SkinnedMeshRenderer[] bancoSmr;
        /// <summary>Para a prova: menor (pele − topo do assento) na última medida, m (menor que 0 = dentro); NaN sem medida.</summary>
        public float BancoPeleAssento { get; private set; } = float.NaN;
        /// <summary>Para a prova: subida extra (m) que a malha pediu.</summary>
        public float BancoExtra => bancoExtra;

        void MedirPeleNoAssento(Vector3 F, float bordaF)
        {
            if (bancoPeso < 0.999f || Time.time < bancoProxMedir) return;
            bancoProxMedir = Time.time + (bancoMedidas < 6 ? 0.2f : 2f); bancoMedidas++;
            if (bancoSmr == null) bancoSmr = anim.GetComponentsInChildren<SkinnedMeshRenderer>(false);
            if (bancoMalha == null) bancoMalha = new Mesh();
            var Lt = Vector3.Cross(Vector3.up, F); float meio = Vector3.Dot(banco.pos, Lt);
            float menor = float.PositiveInfinity, topo = banco.alturaAssento;
            foreach (var r in bancoSmr)
            {
                if (r == null || !r.enabled || r.sharedMesh == null || !r.gameObject.activeInHierarchy) continue;
                r.BakeMesh(bancoMalha, true); var m = r.transform.localToWorldMatrix; var v = bancoMalha.vertices;
                for (int i = 0; i < v.Length; i++)
                {
                    var p = m.MultiplyPoint3x4(v[i]);
                    if (p.y > topo + 0.08f) continue;
                    float f = Vector3.Dot(p, F); if (f > bordaF || f < bordaF - BANCO_PROFUNDIDADE) continue;
                    if (Mathf.Abs(Vector3.Dot(p, Lt) - meio) > BANCO_MEIA_LARGURA) continue;
                    if (p.y - topo < menor) menor = p.y - topo;
                }
            }
            if (float.IsInfinity(menor)) return;
            BancoPeleAssento = menor;
            bancoExtra = Mathf.Clamp(bancoExtra + (BANCO_FOLGA_PELE - menor), -0.10f, 0.20f);
        }

        /// <summary>LEI (CLAUDE.md): ponta do pé no máximo 20° para cima e 35° para baixo do neutro (em pé); margem de 2°.</summary>
        public static float TORNOZELO_CIMA_MAX = 18f, TORNOZELO_BAIXO_MAX = 33f;
        /// <summary>Ângulo canela × pé (°) do avatar EM PÉ (pose de ligação, pelos bindposes), E e D; NaN se não deu para medir.</summary>
        public readonly float[] TornozeloNeutro = { float.NaN, float.NaN };

        /// <summary>23/11/2026 (T29 etapa 3): mede o neutro do tornozelo de cada lado nos bindposes da malha (pose em pé do avatar).</summary>
        void MedirNeutroTornozelo()
        {
            TornozeloNeutro[0] = TornozeloNeutro[1] = float.NaN;
            if (anim == null) return;
            var smrs = anim.GetComponentsInChildren<SkinnedMeshRenderer>(true);
            for (int k = 0; k < 2; k++)
            {
                var j = anim.GetBoneTransform(k == 0 ? HumanBodyBones.LeftLowerLeg : HumanBodyBones.RightLowerLeg);
                var p = k == 0 ? peE : peD; var d = k == 0 ? dedoE : dedoD;
                if (j == null || p == null || d == null) continue;
                foreach (var r in smrs)
                {
                    if (r.sharedMesh == null) continue;
                    var bs = r.bones; var bp = r.sharedMesh.bindposes;
                    int ij = System.Array.IndexOf(bs, j), ip = System.Array.IndexOf(bs, p), id = System.Array.IndexOf(bs, d);
                    if (ij < 0 || ip < 0 || id < 0 || ij >= bp.Length || ip >= bp.Length || id >= bp.Length) continue;
                    Vector3 J = bp[ij].inverse.GetColumn(3), P = bp[ip].inverse.GetColumn(3), D = bp[id].inverse.GetColumn(3);
                    TornozeloNeutro[k] = Vector3.Angle(P - J, D - P);
                    break;
                }
            }
        }

        /// <summary>
        /// 23/11/2026 (T29 etapa 3): prende o tornozelo no ABSOLUTO da LEI: (canela × pé) − neutro em [−TORNOZELO_BAIXO_MAX, +TORNOZELO_CIMA_MAX]
        /// (+ = ponta para cima). Gira o pé no eixo lateral só o que passar; confere o sentido pela própria medida.
        /// </summary>
        void PrenderTornozeloLei(Transform joelho, Transform pe, Transform dedo, Vector3 F, int k)
        {
            float n = TornozeloNeutro[k], a = AnguloTornozelo(joelho, pe, dedo);
            if (float.IsNaN(n) || float.IsNaN(a)) return;
            float rel = a - n, alvoRel = Mathf.Clamp(rel, -TORNOZELO_BAIXO_MAX, TORNOZELO_CIMA_MAX);
            if (Mathf.Abs(rel - alvoRel) < 0.1f) return;
            var eixo = Vector3.Cross(Vector3.up, F); var r0 = pe.rotation;
            for (int tent = 0; tent < 3; tent++)
            {
                float exc = (AnguloTornozelo(joelho, pe, dedo) - n) - alvoRel;
                if (Mathf.Abs(exc) < 0.1f) break;
                var antes = pe.rotation;
                pe.rotation = Quaternion.AngleAxis(exc, eixo) * antes;
                float e1 = Mathf.Abs((AnguloTornozelo(joelho, pe, dedo) - n) - alvoRel);
                if (e1 > Mathf.Abs(exc)) pe.rotation = Quaternion.AngleAxis(-exc, eixo) * antes;
            }
        }

        /// <summary>Ângulo (°) canela × pé (tornozelo→dedos); NaN sem osso de dedo.</summary>
        static float AnguloTornozelo(Transform joelho, Transform pe, Transform dedo)
            => dedo == null ? float.NaN : Vector3.Angle(pe.position - joelho.position, dedo.position - pe.position);

        /// <summary>
        /// T29 etapa 3: leva o tornozelo de volta ao alvo no chão com o quadril já no assento. Fora do alcance (perna esticada demais)
        /// o pé vem para baixo do joelho; dobra além de BANCO_JOELHO_MAX o pé vai à frente. O pé mantém o giro do clipe (sola no chão),
        /// e o tornozelo fica a ±BANCO_TORNOZELO_DELTA° do clipe. Depois mede a sola e corrige a altura (contato ≤ 8 mm).
        /// </summary>
        void PernaNoChao(Transform coxa, Transform joelho, Transform pe, Transform dedo, Vector3 alvo, Quaternion giro, float aClipe, Vector3 F, int k)
        {
            float la = Vector3.Distance(coxa.position, joelho.position), lb = Vector3.Distance(joelho.position, pe.position), L = la + lb;
            if (la < 1e-3f || lb < 1e-3f) return;
            // alcance: no máximo 97 % da perna (nunca esticada travada)
            float alc = 0.97f * L;
            var d = alvo - coxa.position; float v = -d.y; var hz = new Vector3(d.x, 0f, d.z);
            if (d.magnitude > alc)
            {
                if (v >= alc) { BancoPendurado = true; alvo = coxa.position + Vector3.down * alc; }
                else alvo = coxa.position + (hz.sqrMagnitude > 1e-8f ? hz.normalized : F) * Mathf.Sqrt(alc * alc - v * v) + Vector3.down * v;
            }
            // dobra máxima do joelho: distância mínima coxa→tornozelo (ângulo interno ≥ 180 − JOELHO_MAX)
            float dMin = Mathf.Sqrt(Mathf.Max(0f, la * la + lb * lb - 2f * la * lb * Mathf.Cos((180f - BANCO_JOELHO_MAX) * Mathf.Deg2Rad)));
            for (int i = 0; i < 40 && (alvo - coxa.position).magnitude < dMin + 0.005f; i++) alvo += F * 0.01f;
            var dica = joelho.position + F * 0.4f + Vector3.up * 0.1f;   // joelho sempre para a frente (nunca ao contrário)
            for (int passo = 0; passo < 3; passo++)
            {
                IK.DoisOssos(coxa, joelho, pe, alvo, dica, 1f);
                pe.rotation = giro;
                // tornozelo dentro da faixa em volta do clipe: gira o pé no eixo lateral só o que passar
                float a = AnguloTornozelo(joelho, pe, dedo);
                if (!float.IsNaN(a) && !float.IsNaN(aClipe) && Mathf.Abs(a - aClipe) > BANCO_TORNOZELO_DELTA)
                {
                    float exc = Mathf.Abs(a - aClipe) - BANCO_TORNOZELO_DELTA;
                    var eixo = Vector3.Cross(Vector3.up, F);
                    var r0 = pe.rotation;
                    pe.rotation = Quaternion.AngleAxis(exc, eixo) * r0;
                    if (Mathf.Abs(AnguloTornozelo(joelho, pe, dedo) - aClipe) > Mathf.Abs(a - aClipe)) pe.rotation = Quaternion.AngleAxis(-exc, eixo) * r0;
                }
                PrenderTornozeloLei(joelho, pe, dedo, F, k);   // LEI absoluta: +20° / −35° do neutro do avatar (vale sobre o relativo)
                // contato: a sola mais baixa deste pé no chão
                float f = Mathf.Min(Folga(pe, solaPe, k), Folga(dedo, solaDedo, 2 + k));
                if (f == float.MaxValue || f >= 0f && f <= 0.004f) { if (f != float.MaxValue) BancoFolgaPe = Mathf.Max(BancoFolgaPe, Mathf.Abs(f)); break; }   // etapa 4: nunca abaixo do chão
                alvo += Vector3.down * (f - 0.002f);
                if (passo == 2) BancoFolgaPe = Mathf.Max(BancoFolgaPe, Mathf.Abs(f));
            }
            BancoJoelho = Mathf.Max(BancoJoelho, Vector3.Angle(joelho.position - coxa.position, pe.position - joelho.position));
            float af = AnguloTornozelo(joelho, pe, dedo);
            if (!float.IsNaN(af) && !float.IsNaN(aClipe)) BancoTornozelo = Mathf.Max(BancoTornozelo, Mathf.Abs(af - aClipe));
        }
"""))

# ------------------------------------------------------------------ AgendaNpc: liga a correção do banco (peso junto com o sentar/levantar)
E.append(("Agenda",
"""        Vector3 levDe, levPara; float levYaw;   // 22/11/2026 (T29): levantar do banco — do assento até a chegada, à frente do banco
""",
"""        Vector3 levDe, levPara; float levYaw;   // 22/11/2026 (T29): levantar do banco — do assento até a chegada, à frente do banco
        Avatares.PesNoChaoNpc pesBanco;          // 23/11/2026 (T29 etapa 3): quadril no assento e pés no chão pelo IK
"""))

E.append(("Agenda",
"""        void Liberar() { if (lugar != null) {""",
"""        void Liberar() { PesBanco(0f); if (lugar != null) {"""))

E.append(("Agenda",
"""                        m.Reposicionar(pos, Tri.YawDe(lugar.olhar));
""",
"""                        m.Reposicionar(pos, Tri.YawDe(lugar.olhar));
                        PesBanco(u);   // T29 etapa 3: quadril no assento, joelhos além da borda, pés no chão
"""))

E.append(("Agenda",
"""            m.Reposicionar(Vector3.Lerp(levDe, levPara, Tri.Smooth(Mathf.Clamp01(tFase / (d * 0.8f)))), levYaw);
""",
"""            float kLev = Tri.Smooth(Mathf.Clamp01(tFase / (d * 0.8f)));
            m.Reposicionar(Vector3.Lerp(levDe, levPara, kLev), levYaw);
            PesBanco(1f - kLev);   // T29 etapa 3: a correção do banco sai junto com o levantar
"""))

E.append(("Agenda",
"""        float DurSentar => p != null ? Mathf.Max(0.5f, p.Duracao("sentar")) : 1.5f;
""",
"""        float DurSentar => p != null ? Mathf.Max(0.5f, p.Duracao("sentar")) : 1.5f;

        /// <summary>23/11/2026 (T29 etapa 3): peso (0…1) da correção do banco no PesNoChaoNpc; 0 desliga.</summary>
        void PesBanco(float w)
        {
            if (pesBanco == null) pesBanco = GetComponent<Avatares.PesNoChaoNpc>();
            if (pesBanco != null) pesBanco.SentarNoBanco(w > 0f && atv == Atividade.Sentar ? lugar : null, w);
        }
"""))

# ------------------------------------------------------------------ OcupanteCenario (cenário SentarBanco)
E.append(("Ocupante",
"""        Vector3 chegada, levDe; bool sentou;   // levDe: 22/11/2026 (T29) de onde levanta (assento) até a chegada
""",
"""        Vector3 chegada, levDe; bool sentou;   // levDe: 22/11/2026 (T29) de onde levanta (assento) até a chegada
        Avatares.PesNoChaoNpc pesBanco;        // 23/11/2026 (T29 etapa 3): quadril no assento e pés no chão pelo IK
"""))

E.append(("Ocupante",
"""                        if (tipo.tarefa == TarefaCenario.Sentado) m.Reposicionar(Vector3.Lerp(levDe, chegada, Tri.Smooth(Mathf.Clamp01(tFase / (d * 0.8f)))), yawAlvo);
""",
"""                        float kLev = Tri.Smooth(Mathf.Clamp01(tFase / (d * 0.8f)));
                        if (tipo.tarefa == TarefaCenario.Sentado) { m.Reposicionar(Vector3.Lerp(levDe, chegada, kLev), yawAlvo); PesBanco(1f - kLev); }
"""))

E.append(("Ocupante",
"""                m.Reposicionar(Vector3.Lerp(chegada, assento, u), yawAlvo);
""",
"""                m.Reposicionar(Vector3.Lerp(chegada, assento, u), yawAlvo);
                PesBanco(u);   // T29 etapa 3
"""))

E.append(("Ocupante",
"""        public void Encerrar(bool devolver)
        {
""",
"""        /// <summary>23/11/2026 (T29 etapa 3): peso (0…1) da correção do banco no PesNoChaoNpc (só banco da agenda: ponto.lugar).</summary>
        void PesBanco(float w)
        {
            if (pesBanco == null) pesBanco = GetComponent<Avatares.PesNoChaoNpc>();
            var l = ponto != null ? ponto.lugar : null;
            if (pesBanco != null) pesBanco.SentarNoBanco(w > 0f && l != null && l.tipo == LugaresCidade.Tipo.Banco ? l : null, w);
        }

        public void Encerrar(bool devolver)
        {
            PesBanco(0f);
"""))


def ler(c):
    b = open(c, "rb").read()
    bom = b.startswith(b"\xef\xbb\xbf")
    t = b.decode("utf-8-sig")
    crlf = "\r\n" in t
    return t.replace("\r\n", "\n"), bom, crlf


def main():
    if "--desfazer" in sys.argv:
        for k, c in ARQ.items():
            src = os.path.join(ANTES, os.path.basename(c)[:-3] + "_2026-11-23.cs")
            shutil.copy2(src, c); print("voltou", c)
        return 0
    textos = {k: ler(c) for k, c in ARQ.items()}
    novo = {k: v[0] for k, v in textos.items()}
    erros = 0
    for i, (k, a, d) in enumerate(E):
        n = novo[k].count(a)
        if n != 1:
            print(f"FALHA edição {i} ({k}): trecho aparece {n} vezes:\n{a[:160]}"); erros += 1; continue
        novo[k] = novo[k].replace(a, d)
    if erros:
        print(f"{erros} trecho(s) não bateram: NADA gravado."); return 1
    print(f"ok: {len(E)} edições batem em {len(ARQ)} arquivos")
    if "--conferir" in sys.argv: return 0
    for k, c in ARQ.items():
        t, bom, crlf = textos[k]
        s = novo[k].replace("\n", "\r\n") if crlf else novo[k]
        open(c, "wb").write((b"\xef\xbb\xbf" if bom else b"") + s.encode("utf-8"))
        print("gravado", c)
    rs = os.path.join(RAIZ, r"tools\ue\rs\t29_banco4.cs")
    shutil.copy2(os.path.join(AQUI, "t29_banco4.cs"), rs); print("copiado", rs)
    return 0


if __name__ == "__main__":
    sys.exit(main())
