# 26/11/2026 (P04 SENTAR): correcoes da variante dos clipes de cadeira do jogador, pelas causas medidas no Play sentare1.
#   1) o recuo do referencial do clipe (0,811 x humanScale) passa a seguir o PESO REAL dos clipes cadeira_* no mixer, lido no LateUpdate do
#      Morador (depois do Personagem.Update, antes do PesNoChaoNpc): acabou o peso proprio que saltava 33-36 cm num quadro (lev_sentare1_cad.csv);
#   2) a altura (e o resto do deslocamento medido) entra pela FRACAO TOCADA do clipe: no sentar so na segunda metade (o corpo chega por cima do
#      tampo antes de descer), no levantar sai na primeira metade (trans_sentare1_cad.csv: 255-1.225 vertices no tampo na transicao);
#   3) punho <= 78 graus sentado (biomecanica_sentare1_vila.txt: punhos a +83,6...+108,0, limite 80), so no ramo sentado do PesNoChaoNpc.
# Uso: python -I aplicar_clipes_mixer.py <Morador.cs da variante> <Personagem.cs> <Avatar/PesNoChaoNpc.cs>   ("-" pula o arquivo)
import io, sys


def edit(f, pares):
    if f == "-":
        return
    s = io.open(f, encoding="utf-8", newline="").read()
    crlf = "\r\n" in s
    s = s.replace("\r\n", "\n")
    for a, b in pares:
        if b and b in s:
            continue
        if not b and a not in s:
            continue
        assert s.count(a) == 1, (f, a[:80], s.count(a))
        s = s.replace(a, b)
    io.open(f, "w", encoding="utf-8", newline="").write(s.replace("\n", "\r\n") if crlf else s)


edit(sys.argv[1], [
    ("        float pesoClipeCadeira; Vector3 clipeFrenteUlt;\n",
     "        Vector3 clipeFrenteUlt; bool cadeiraComClipes;\n"
     "        /// <summary>P04 SENTAR: fração do clipe cadeira_sentar a partir da qual o corpo desce para o tampo, e do cadeira_levantar até a qual ele sobe.</summary>\n"
     "        public static float CADEIRA_DESCE_DE = 0.78f, CADEIRA_SOBE_ATE = 0.24f;\n"),
    ("            if (seatPhase == null) { seatPhase = \"sentado\"; seatT = 0f; seatNext = 14f + Random.value * 10f; pesoClipeCadeira = cc ? 1f : 0f; }\n",
     "            cadeiraComClipes = cc;\n"
     "            if (seatPhase == null) { seatPhase = \"sentado\"; seatT = 0f; seatNext = 14f + Random.value * 10f; }\n"),
    ("                pesoSentado = 1f - Tri.Smooth(Mathf.Min(1f, seatT / Mathf.Max(0.1f, d * 0.8f)));\n",
     "                pesoSentado = cc ? 1f - Tri.SmoothStep(m.Progresso, 0f, CADEIRA_SOBE_ATE) : 1f - Tri.Smooth(Mathf.Min(1f, seatT / Mathf.Max(0.1f, d * 0.8f)));\n"),
    ("                pesoSentado = Tri.Smooth(Mathf.Min(1f, seatT / Mathf.Max(0.1f, d * 0.8f)));\n",
     "                pesoSentado = cc ? Tri.SmoothStep(m.Progresso, CADEIRA_DESCE_DE, 1f) : Tri.Smooth(Mathf.Min(1f, seatT / Mathf.Max(0.1f, d * 0.8f)));\n"),
    ("            // o recuo do referencial da cadeira entra com a mistura do clipe cadeira_sentar (0,2 s) e sai com a do idle (0,3 s)\n"
     "            bool noClipe = cc && seatPhase != \"de_pe\";\n"
     "            pesoClipeCadeira = Mathf.MoveTowards(pesoClipeCadeira, noClipe ? 1f : 0f, dt / (noClipe ? 0.2f : 0.3f));\n",
     ""),
    ("            float hs = model.Animator != null && model.Animator.isHuman ? model.Animator.humanScale : 1f;\n"
     "            clipeFrenteUlt = -Tri.Frente(yaw) * (CADEIRA_CLIPE_FRENTE * hs * pesoClipeCadeira);\n",
     "            // o recuo do referencial do clipe é posto no LateUpdate, com o peso real do mixer deste quadro (aqui vai o do quadro anterior)\n"),
    ("        void LateUpdate()\n        {\n",
     "        void LateUpdate()\n        {\n"
     "            // 26/11/2026 (P04 SENTAR): recuo do referencial dos clipes cadeira_* pelo peso REAL deles no mixer (depois do Personagem.Update,\n"
     "            // antes do PesNoChaoNpc 10050): o corpo não salta na troca idle <-> cadeira_sentar/cadeira_levantar\n"
     "            if (pes != null && (cadeiraComClipes || clipeFrenteUlt != Vector3.zero) && model != null)\n"
     "            {\n"
     "                float hs = model.Animator != null && model.Animator.isHuman ? model.Animator.humanScale : 1f;\n"
     "                var novo = -Tri.Frente(yaw) * (CADEIRA_CLIPE_FRENTE * hs * (cadeiraComClipes ? model.PesoDoClipe(\"cadeira_\") : 0f));\n"
     "                pes.frente += novo - clipeFrenteUlt; clipeFrenteUlt = novo;\n"
     "            }\n"),
])

if len(sys.argv) > 2:
    edit(sys.argv[2], [
        ("        public void Tocar(string nome, float fade = 0.2f, float velocidade = 1f)\n",
         "        /// <summary>26/11/2026 (P04 SENTAR, só leitura): peso no mixer, AGORA, dos clipes cujo nome real começa por <paramref name=\"prefixo\"/>\n"
         "        /// (o atual e o anterior ainda na mistura). Não muda nada na animação.</summary>\n"
         "        public float PesoDoClipe(string prefixo)\n"
         "        {\n"
         "            if (!temAtual || !graph.IsValid()) return 0f;\n"
         "            float p = 0f;\n"
         "            if (nomeReal != null && nomeReal.StartsWith(prefixo)) p += mixer.GetInputWeight(0);\n"
         "            if (temAnterior) { var c = anterior.GetAnimationClip(); if (c != null && c.name.StartsWith(prefixo)) p += mixer.GetInputWeight(1); }\n"
         "            return Mathf.Clamp01(p);\n"
         "        }\n\n"
         "        /// <summary>26/11/2026 (P04 SENTAR, só leitura): fração 0…1 já tocada do clipe atual.</summary>\n"
         "        public float Progresso => temAtual && nomeReal != null && porNome.TryGetValue(nomeReal, out var clp) && clp.length > 0f ? Mathf.Clamp01((float)atual.GetTime() / clp.length) : 0f;\n\n"
         "        public void Tocar(string nome, float fade = 0.2f, float velocidade = 1f)\n"),
    ])

if len(sys.argv) > 3:
    edit(sys.argv[3], [
        ("                AfastarMaos();   // P04 patch 12 v2\n",
         "                AfastarMaos();   // P04 patch 12 v2\n"
         "                LimitarPunhos();   // 26/11/2026 (P04 SENTAR): LEI ±80° (sentado nos clipes de cadeira o punho chegava a 108°)\n"),
        ("            LimitarCotovelos();   // 25/11/2026 (P04 COTOVELO): LEI 0…145°\n",
         "            LimitarCotovelos();   // 25/11/2026 (P04 COTOVELO): LEI 0…145°\n"
         "            if (limitarPunhos) LimitarPunhos();   // 26/11/2026 (P04 SENTAR): punho na LEI também no sentar/levantar pelos clipes de cadeira\n"),
        ("        void Elevar()\n        {\n",
         "        /// <summary>26/11/2026 (P04 SENTAR): graus máximos entre o antebraço e a mão (LEI do punho ±80°, 2° de margem), só sentado.</summary>\n"
         "        public static float PUNHO_MAX = 78f;\n"
         "        /// <summary>O Morador liga enquanto toca os clipes de cadeira (sentar, sentado, levantar): o punho é limitado em todo quadro.</summary>\n"
         "        [System.NonSerialized] public bool limitarPunhos;\n"
         "        void LimitarPunhos()\n"
         "        {\n"
         "            if (anim == null) return;\n"
         "            for (int k = 0; k < 2; k++)\n"
         "            {\n"
         "                var b = anim.GetBoneTransform(k == 0 ? HumanBodyBones.LeftLowerArm : HumanBodyBones.RightLowerArm);\n"
         "                var c = anim.GetBoneTransform(k == 0 ? HumanBodyBones.LeftHand : HumanBodyBones.RightHand);\n"
         "                var d = anim.GetBoneTransform(k == 0 ? HumanBodyBones.LeftMiddleProximal : HumanBodyBones.RightMiddleProximal);\n"
         "                if (b == null || c == null || d == null) continue;\n"
         "                Vector3 ante = c.position - b.position, mao = d.position - c.position; float ang = Vector3.Angle(ante, mao);\n"
         "                if (ang <= PUNHO_MAX) continue; var eixo = Vector3.Cross(mao, ante); if (eixo.sqrMagnitude < 1e-10f) continue;\n"
         "                c.rotation = Quaternion.AngleAxis(ang - PUNHO_MAX, eixo.normalized) * c.rotation;   // só a mão gira, de volta para o eixo do antebraço\n"
         "            }\n"
         "        }\n\n"
         "        void Elevar()\n        {\n"),
    ])
print("clipes pelo mixer aplicados")
