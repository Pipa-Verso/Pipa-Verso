# 26/11/2026 (P04 SENTAR, v3 — o item 2 do pedido ao pe da letra): RAIZ posta UMA vez e CONGELADA.
# Parte do Morador.cs e do CadeiraConferida.cs do commit 70cdfeaad (cadeira fixada uma vez em Fixar, medidor Resolver) e gera sentar/v3/:
#   - o morador da cadeira toca os clipes de cadeira do jogador (cadeira_sentar / cadeira_sentado / cadeira_levantar), trocados SEM mistura com o
#     idle (fade 0), com a raiz no referencial da cadeira: o passo do sentar/levantar e o do proprio clipe (RootT.z 0,772 <-> 0,274);
#   - ao entrar em "sentado" com a pose real sentada ha SENTAR_ESPERA s, UMA medida na malha (pelve/coxas a +2 mm do tampo, quadril no meio do
#     tampo) vira a posicao da RAIZ (raizSentada) e o flag sentarCongelado; antes dela vale uma estimativa pelos ossos, tambem posta na raiz;
#   - enquanto usa os clipes de cadeira, NADA mexe no quadril por fora: PesNoChaoNpc.elevacao = 0, frente = 0, coxaAlto = 0, maoSobe = 0; a cadeira
#     nao se move (so o Fixar do inicio); nao ha recuo pelo mixer, nem avanco por passos, nem apoio de pes;
#   - maos sobre as coxas por um IK de dois ossos, alvo calculado dos ossos a cada quadro (sem iteracao); se na medida o antebraco/mao cruza o
#     braco da cadeira (CadeiraConferida.NoBraco > 0), o cotovelo fecha de uma vez (dica do cotovelo junto do tronco).
# Uso: python -I montar_v3.py            -> grava sentar/v3/Morador.cs e sentar/v3/CadeiraConferida.cs
#      python -I montar_v3.py --personagem <Personagem.cs>   -> so o ramo de NPC do Classificar (cadeira_sentado deixa de cair em "sentado")
import io, os, subprocess, sys

REPO = "D:/Pipa Verse/Pipa-Verse"
AQUI = os.path.dirname(os.path.abspath(__file__))
P = "PipaVerse-Unity63/Assets/PipaVerse/Scripts/"


def rep(s, a, b, f=""):
    if b in s:
        return s
    assert s.count(a) == 1, (f, a[:90], s.count(a))
    return s.replace(a, b)


if len(sys.argv) > 2 and sys.argv[1] == "--personagem":
    f = sys.argv[2]
    s = io.open(f, encoding="utf-8", newline="").read()
    crlf = "\r\n" in s
    s = s.replace("\r\n", "\n")
    s = rep(s, "            else if (n.Contains(\"sentad\")) r = \"sentado\";",
            "            else if (npcGenies && n.StartsWith(\"cadeira_\") && porNome.ContainsKey(nome)) r = nome;   // 25/11/2026 (P04 SENTAR, só NPC): \"cadeira_sentado\" caía em \"sentado\" na linha de baixo\n"
            "            else if (n.Contains(\"sentad\")) r = \"sentado\";", f)
    io.open(f, "w", encoding="utf-8", newline="").write(s.replace("\n", "\r\n") if crlf else s)
    print("Personagem: ramo de NPC do Classificar")
    sys.exit(0)


def head(rel):
    return subprocess.run(["git", "-C", REPO, "show", "70cdfeaad:" + P + rel], capture_output=True).stdout.decode("utf-8").replace("\r\n", "\n")


# ------------------------------------------------------------------ CadeiraConferida
c = head("Mundo/CadeiraConferida.cs")
c = rep(c, "        static Mesh bake;\n",
        "        static readonly Dictionary<int, Animator> corpos = new Dictionary<int, Animator>();\n"
        "        /// <summary>Ângulo (°) da coxa esquerda do corpo visível com a vertical: ~25 de pé, ~90 sentado. NaN sem corpo visível.</summary>\n"
        "        public static float CoxaGraus(Objetos.ObjetoPreso cadeira)\n"
        "        {\n"
        "            if (cadeira == null || cadeira.raizVisual == null) return float.NaN;\n"
        "            int id = cadeira.raizVisual.GetInstanceID();\n"
        "            if (!corpos.TryGetValue(id, out var an) || an == null)\n"
        "            {\n"
        "                an = null; foreach (var x in cadeira.raizVisual.GetComponentsInChildren<Animator>()) if (x.isHuman) { an = x; break; }\n"
        "                if (an == null) return float.NaN;\n"
        "                corpos[id] = an;\n"
        "            }\n"
        "            Transform cx = an.GetBoneTransform(HumanBodyBones.LeftUpperLeg), jx = an.GetBoneTransform(HumanBodyBones.LeftLowerLeg);\n"
        "            return cx == null || jx == null ? float.NaN : Vector3.Angle(jx.position - cx.position, Vector3.down);\n"
        "        }\n\n"
        "        /// <summary>Da última medida na malha: vértices de mão/antebraço atravessando o BRAÇO ou o ENCOSTO da cadeira (faces de cima acima do tampo).</summary>\n"
        "        public static int NoBraco;\n"
        "        /// <summary>m abaixo de uma face de cima do braço/encosto até onde a mão conta como atravessando a peça.</summary>\n"
        "        public static float APOIO_MAX = 0.05f;\n\n"
        "        static Mesh bake;\n")
c = rep(c, "                g.ta.Clear(); g.ta.AddRange(a2); g.tb.Clear(); g.tb.AddRange(b2); g.tc.Clear(); g.tc.AddRange(c2);\n",
        "                // braço e encosto: as faces horizontais ACIMA da faixa do tampo (poucas dezenas; consulta direta, sem grade)\n"
        "                for (int t = 0; t < g.ta.Count; t++)\n"
        "                {\n"
        "                    float cy = (g.ta[t].y + g.tb[t].y + g.tc[t].y) / 3f; if (cy - g.assento <= FAIXA_TAMPO) continue;\n"
        "                    g.aa.Add(g.ta[t]); g.ab.Add(g.tb[t]); g.ac.Add(g.tc[t]);\n"
        "                }\n"
        "                g.ta.Clear(); g.ta.AddRange(a2); g.tb.Clear(); g.tb.AddRange(b2); g.tc.Clear(); g.tc.AddRange(c2);\n")
c = rep(c, "            /// <summary>Altura do tampo (a mais alta) na vertical de (x, z), no espaço do pivô; false fora do tampo.</summary>\n",
        "            readonly List<Vector3> aa = new List<Vector3>(), ab = new List<Vector3>(), ac = new List<Vector3>();\n\n"
        "            /// <summary>O ponto (x, y, z) está até <paramref name=\"max\"/> ABAIXO de uma face de cima do braço/encosto, na mesma vertical.</summary>\n"
        "            public bool Apoio(float x, float y, float z, float max)\n"
        "            {\n"
        "                for (int t = 0; t < aa.Count; t++)\n"
        "                {\n"
        "                    Vector3 a = aa[t], b = ab[t], c = ac[t];\n"
        "                    float d = (b.z - c.z) * (a.x - c.x) + (c.x - b.x) * (a.z - c.z); if (Mathf.Abs(d) < 1e-12f) continue;\n"
        "                    float l1 = ((b.z - c.z) * (x - c.x) + (c.x - b.x) * (z - c.z)) / d, l2 = ((c.z - a.z) * (x - c.x) + (a.x - c.x) * (z - c.z)) / d, l3 = 1f - l1 - l2;\n"
        "                    if (l1 < 0f || l2 < 0f || l3 < 0f) continue;\n"
        "                    float f = l1 * a.y + l2 * b.y + l3 * c.y - y; if (f > 0f && f <= max) return true;\n"
        "                }\n"
        "                return false;\n"
        "            }\n\n"
        "            /// <summary>Altura do tampo (a mais alta) na vertical de (x, z), no espaço do pivô; false fora do tampo.</summary>\n")
c = rep(c, "                    var l = braco[i]; if (!g.Tampo(l.x, l.z, out float topo)) continue;\n",
        "                    var l = braco[i];\n"
        "                    if (g.Apoio(l.x, l.y + dl.y, l.z, APOIO_MAX)) NoBraco++;   // atravessando o braço/encosto da cadeira (só conta)\n"
        "                    if (!g.Tampo(l.x, l.z, out float topo)) continue;\n")
c = rep(c, "            delta = Vector3.zero; pelveMm = float.NaN; coxaGraus = float.NaN; if (mao != null) mao[0] = mao[1] = 0f;\n",
        "            delta = Vector3.zero; pelveMm = float.NaN; coxaGraus = float.NaN; if (mao != null) mao[0] = mao[1] = 0f; NoBraco = 0;\n")

# ------------------------------------------------------------------ Morador
m = head("Morador.cs")
m = rep(m, "        public float SentarPelveMm { get; private set; } = float.NaN;\n",
        "        public float SentarPelveMm { get; private set; } = float.NaN;\n"
        "        // 26/11/2026 (P04 SENTAR v3): com os clipes de cadeira do jogador, a RAIZ é posta uma vez no assento e congelada\n"
        "        /// <summary>O morador da cadeira toca os clipes de cadeira do jogador (cadeira_sentar/_sentado/_levantar), se o corpo os tiver.</summary>\n"
        "        public static bool USAR_CLIPES_CADEIRA = true;\n"
        "        /// <summary>Distância (× humanScale) entre a origem do referencial da cadeira e onde o clipe cadeira_levantar deixa o corpo em pé\n"
        "        /// (RootT.z 0,772 no clipe menos −0,039 do idle_peso, lidos dos .anim).</summary>\n"
        "        public static float CADEIRA_CLIPE_FRENTE = 0.811f;\n"
        "        /// <summary>Fração do clipe em que o corpo está no ponto mais alto (RootT.y máximo): 59 % no cadeira_sentar, 41 % no cadeira_levantar (lidos dos .anim).</summary>\n"
        "        public static float CADEIRA_PICO_SENTAR = 0.59f, CADEIRA_PICO_LEVANTAR = 0.41f;\n"
        "        /// <summary>Ângulo da coxa com a vertical (°) a partir do qual o corpo conta como sentado de verdade.</summary>\n"
        "        public static float SENTAR_COXA_SOLTA = 60f;\n"
        "        /// <summary>Mãos sobre as coxas: fração do caminho quadril→joelho, altura (× humanScale) acima do osso da coxa e m que a dica do cotovelo fica para fora do corpo.</summary>\n"
        "        public static float MAO_NA_COXA = 0.60f, MAO_ACIMA_COXA = 0.085f, COTOVELO_FORA = 0.30f;\n"
        "        bool usaClipesCadeira, sentarCongelado, temRaizSentada; Vector3 raizSentada; float cotoveloFora = 0.30f;\n"
        "        /// <summary>Para a prova: a raiz do sentado está congelada; onde.</summary>\n"
        "        public bool SentarCongelado => sentarCongelado;\n"
        "        public Vector3 RaizSentada => raizSentada;\n")
m = rep(m, "                transform.position = basePos;   // 25/11/2026 (P04 SENTAR): a raiz não anda no sentar/levantar; quem vai ao assento é o quadril (ElevarNaCadeira)",
        "                transform.position = RaizDaCadeira();   // 26/11/2026 (P04 SENTAR v3): a raiz congelada do sentado (ou o ponto de sempre)")
m = rep(m, "        void AtualizarCadeira(float dt)\n        {\n            var m = model;\n",
        "        /// <summary>Onde a raiz fica: sem os clipes de cadeira ou antes da 1ª medida, o ponto de sempre; com eles, a raiz do referencial da cadeira\n"
        "        /// (sentar, sentado, levantar: o passo é do clipe) e, em pé, onde o clipe cadeira_levantar deixa o corpo.</summary>\n"
        "        Vector3 RaizDaCadeira()\n"
        "        {\n"
        "            if (rotaPropria || !usaClipesCadeira || !temRaizSentada) return basePos;   // rotaPropria: outro componente move (RecolherNoite, varredor)\n"
        "            if (seatPhase != \"de_pe\")\n"
        "            {\n"
        "                // 26/11 (Play sentarh3: 136–266 vértices de quadril/coxa no tampo no fim do sentar e pé arrastando 6–11 cm): a altura do tampo só entra\n"
        "                // enquanto o clipe desce do ponto mais alto até sentar (59 %…100 % do cadeira_sentar; 0…41 % do cadeira_levantar, lidos da curva\n"
        "                // RootT.y dos .anim); em pé, no começo/fim do clipe, vale a altura do chão. O XZ é o congelado.\n"
        "                float w = seatPhase == \"sentar\" ? Tri.SmoothStep(model.Progresso, CADEIRA_PICO_SENTAR, 1f) : seatPhase == \"levantar\" ? 1f - Tri.SmoothStep(model.Progresso, 0f, CADEIRA_PICO_LEVANTAR) : 1f;\n"
        "                return new Vector3(raizSentada.x, Mathf.Lerp(basePos.y, raizSentada.y, w), raizSentada.z);\n"
        "            }\n"
        "            float hs = model != null && model.Animator != null && model.Animator.isHuman ? model.Animator.humanScale : 1f;\n"
        "            var p = raizSentada + Tri.Frente(yaw) * (CADEIRA_CLIPE_FRENTE * hs);\n"
        "            return new Vector3(p.x, basePos.y, p.z);\n"
        "        }\n\n"
        "        void AtualizarCadeira(float dt)\n        {\n            var m = model;\n"
        "            bool cc = USAR_CLIPES_CADEIRA && m.Duracao(\"cadeira_sentar\") > 0.1f && m.Duracao(\"cadeira_levantar\") > 0.1f && m.Tem(\"cadeira_sentado\");\n"
        "            usaClipesCadeira = cc;\n")
m = rep(m, "                m.Tocar(conversa ? \"sentado_conversando\" : \"sentado\", 0.5f);",
        "                if (cc) m.Tocar(\"cadeira_sentado\", 0.3f); else m.Tocar(conversa ? \"sentado_conversando\" : \"sentado\", 0.5f);")
m = rep(m, "                float d = m.Duracao(\"levantar\");\n                m.Tocar(\"levantar\", 0.2f);",
        "                string cl = cc ? \"cadeira_levantar\" : \"levantar\"; float d = m.Duracao(cl);\n                m.Tocar(cl, 0.2f);")
m = rep(m, "                m.Tocar(\"idle_peso\", 0.3f);",
        "                m.Tocar(\"idle_peso\", cc ? 0f : 0.3f);   // com os clipes de cadeira a raiz muda de referencial aqui: troca sem mistura (sem deslizar)")
m = rep(m, "                float d = m.Duracao(\"sentar\");\n                m.Tocar(\"sentar\", 0.2f);",
        "                string cl = cc ? \"cadeira_sentar\" : \"sentar\"; float d = m.Duracao(cl);\n                m.Tocar(cl, cc ? 0f : 0.2f);   // idem: a raiz volta ao referencial da cadeira, sem mistura")
m = rep(m, "            bool poseSentada = model.Animacao != null && model.Animacao.StartsWith(\"sentado\");",
        "            bool poseSentada = model.Animacao != null && model.Animacao.Contains(\"sentado\");")
m = rep(m, "            sentadoHa = sentado ? sentadoHa + dt : 0f;\n",
        "            sentadoHa = sentado ? sentadoHa + dt : 0f;\n"
        "            if (usaClipesCadeira) { RaizCongelada(cadeira, sentado, longe); return; }   // v3: daqui para baixo é só o caminho antigo (clipes genéricos)\n")
m = rep(m, "        string Componentes()\n",
        "        /// <summary>\n"
        "        /// 26/11/2026 (P04 SENTAR v3, fonte única): com os clipes de cadeira do jogador, NADA mexe no quadril por fora do clipe e a cadeira não se\n"
        "        /// move. Sentado, com a pose real sentada, a RAIZ é posta uma vez: primeiro pela estimativa dos ossos (sem assar a malha), depois — com a\n"
        "        /// pose sentada há SENTAR_ESPERA s — por UMA medida na malha (quadril no meio do tampo, pelve/coxas a +2 mm), e fica CONGELADA até o\n"
        "        /// avatar ser remontado.\n"
        "        /// </summary>\n"
        "        void RaizCongelada(Objetos.ObjetoPreso cadeira, bool sentado, bool longe)\n"
        "        {\n"
        "            // os ifs do \"nada mexe\": sem elevação, sem ida à frente, sem coxa alta, sem mão subindo pelo PesNoChaoNpc\n"
        "            pes.elevacao = 0f; pes.frente = Vector3.zero; pes.coxaAlto = 0f; pes.maoSobe[0] = pes.maoSobe[1] = 0f;\n"
        "            float coxa = CadeiraConferida.CoxaGraus(cadeira); bool real = float.IsNaN(coxa) || coxa >= SENTAR_COXA_SOLTA;\n"
        "            // sentado E nos clipes cadeira_sentar/cadeira_levantar (depois da 1ª medida): a altura é a da raiz + clipe, sem o ajuste dos pés ao chão —\n"
        "            // era ele que, com o pé do clipe subindo no apoio da cadeira alta, puxava o corpo para dentro do tampo e arrastava o pé (Play sentarh3)\n"
        "            bool noClipe = temRaizSentada && (seatPhase == \"sentar\" || seatPhase == \"levantar\");\n"
        "            pes.suspenso = (sentado && real) || noClipe; pes.alturaPelaMalha = pes.suspenso;\n"
        "            if (sentarCongelado || !sentado || !real || !cadeiraFixada || cadeira.raizVisual == null) return;   // congelado: não mede nem mexe mais\n"
        "            bool naMalha = sentadoHa >= SENTAR_ESPERA && !longe && pes.Assentado;\n"
        "            if (!naMalha && temRaizSentada) return;   // a estimativa já foi posta: espera a medida na malha\n"
        "            if (!CadeiraConferida.Resolver(cadeira, naMalha, out var falta, maoFunda, out float pelve, out _)) return;\n"
        "            raizSentada = transform.position + falta; temRaizSentada = true;\n"
        "            if (naMalha)\n"
        "            {\n"
        "                sentarCongelado = true; sentarResolvido = true; SentarPelveMm = pelve;\n"
        "                cotoveloFora = CadeiraConferida.NoBraco > 0 ? 0f : COTOVELO_FORA;   // antebraço no braço da cadeira: cotovelo junto do tronco, de uma vez\n"
        "                Debug.Log($\"[Sentar] {name}: RAIZ CONGELADA em {raizSentada.x:F3}/{raizSentada.y:F3}/{raizSentada.z:F3} (pelve estava a {pelve:F1} mm do tampo; moveu {falta.x * 1000f:F0}/{falta.y * 1000f:F0}/{falta.z * 1000f:F0} mm; no braço da cadeira {CadeiraConferida.NoBraco} vértices, cotovelo {cotoveloFora * 100f:F0} cm)\");\n"
        "            }\n"
        "            SincronizarVisual();\n"
        "        }\n\n"
        "        /// <summary>Sentado: cada mão vai, pelo ombro e pelo cotovelo (IK de dois ossos, alvo calculado dos ossos, sem iteração), para cima da coxa do mesmo lado; a mão guarda o giro do clipe.</summary>\n"
        "        void MaosNasCoxas(Animator an)\n"
        "        {\n"
        "            float hs = an.humanScale; var fr = Tri.Frente(yaw); var direita = Vector3.Cross(Vector3.up, fr);\n"
        "            for (int k = 0; k < 2; k++)\n"
        "            {\n"
        "                var a = an.GetBoneTransform(k == 0 ? HumanBodyBones.LeftUpperArm : HumanBodyBones.RightUpperArm);\n"
        "                var b = an.GetBoneTransform(k == 0 ? HumanBodyBones.LeftLowerArm : HumanBodyBones.RightLowerArm);\n"
        "                var c = an.GetBoneTransform(k == 0 ? HumanBodyBones.LeftHand : HumanBodyBones.RightHand);\n"
        "                var cx = an.GetBoneTransform(k == 0 ? HumanBodyBones.LeftUpperLeg : HumanBodyBones.RightUpperLeg);\n"
        "                var jx = an.GetBoneTransform(k == 0 ? HumanBodyBones.LeftLowerLeg : HumanBodyBones.RightLowerLeg);\n"
        "                if (a == null || b == null || c == null || cx == null || jx == null) continue;\n"
        "                var alvo = Vector3.Lerp(cx.position, jx.position, MAO_NA_COXA) + Vector3.up * (MAO_ACIMA_COXA * hs);\n"
        "                var fora = direita * (k == 0 ? -1f : 1f);\n"
        "                var giro = c.rotation;\n"
        "                IK.DoisOssos(a, b, c, alvo, b.position + fora * cotoveloFora - fr * 0.25f, 1f);\n"
        "                c.rotation = giro;\n"
        "            }\n"
        "        }\n\n"
        "        string Componentes()\n")
m = rep(m, "        void LateUpdate()\n        {\n",
        "        void LateUpdate()\n        {\n"
        "            // 26/11/2026 (P04 SENTAR v3): sentado de verdade nos clipes de cadeira, as mãos pousam sobre as coxas (antes do PesNoChaoNpc 10050)\n"
        "            if (usaClipesCadeira && pes != null && pes.suspenso && model != null && model.Animator != null && model.Animator.isHuman) MaosNasCoxas(model.Animator);\n")
m = rep(m, "            sentarResolvido = false; sentarPassos = 0; sentarProx = 0f; maoAlvo[0] = maoAlvo[1] = 0f;\n",
        "            sentarResolvido = false; sentarPassos = 0; sentarProx = 0f; maoAlvo[0] = maoAlvo[1] = 0f;\n"
        "            sentarCongelado = false; cotoveloFora = COTOVELO_FORA;   // corpo novo: a raiz fica onde está (vale como estimativa) e é medida de novo na malha\n")

# pés ao chão (conta fechada, uma vez) e conferência das juntas: sentar/v3_pes.py
sys.path.insert(0, AQUI)
import v3_pes
c, m = v3_pes.aplicar(c, m, rep)
# banco: a mesma conta das pernas para qualquer assento (sentar/v3_banco.py; o AssentoNpc é trocado por "python -I v3_banco.py <AssentoNpc.cs>")
import v3_banco
c, m = v3_banco.aplicar(c, m, rep)

os.makedirs(os.path.join(AQUI, "v3"), exist_ok=True)
for nome, texto in (("Morador.cs", m), ("CadeiraConferida.cs", c)):
    io.open(os.path.join(AQUI, "v3", nome), "w", encoding="utf-8", newline="").write(texto.replace("\n", "\r\n"))
print("v3 montada: sentar/v3/Morador.cs e sentar/v3/CadeiraConferida.cs")
