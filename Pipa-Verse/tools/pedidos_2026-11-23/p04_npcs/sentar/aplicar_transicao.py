# 25/11/2026 (P04 SENTAR, transição): sobre os arquivos do commit 70cdfeaad (argv[1] = Morador.cs, argv[2] = CadeiraConferida.cs).
# O deslocamento do quadril para o assento passa a seguir também a POSE real (ângulo da coxa): corpo de pé (avatar recém-montado na fase
# "sentado", ou começo/fim dos clipes) não é levado para dentro da cadeira. Medido: sentarb1, Mãe 2 na fase "sentado" com a coxa a 18°, 33 vértices.
import io, sys
def edit(f, pares):
    s = io.open(f, encoding="utf-8", newline="").read(); crlf = "\r\n" in s; s = s.replace("\r\n", "\n")
    for a, b in pares:
        assert s.count(a) == 1, (f, a[:70], s.count(a)); s = s.replace(a, b)
    io.open(f, "w", encoding="utf-8", newline="").write(s.replace("\n", "\r\n") if crlf else s)
edit(sys.argv[1], [
 ("        public static float SENTAR_MAO_MAX = 0.10f, SENTAR_VEL = 0.5f;\n",
  "        public static float SENTAR_MAO_MAX = 0.10f, SENTAR_VEL = 0.5f;\n        /// <summary>P04 SENTAR (transição): ângulo da coxa com a vertical (°) em que o deslocamento para o assento começa a entrar e em que entra inteiro;\n        /// abaixo de SENTAR_COXA_SOLTA o corpo não é tratado como sentado (pés no chão, sem a altura pela malha).</summary>\n        public static float SENTAR_COXA_ENTRA = 35f, SENTAR_COXA_INTEIRO = 70f, SENTAR_COXA_SOLTA = 60f;\n"),
 ("            var a = sentarAplicado * pesoSentado;\n",
  "            // o deslocamento segue a fase E a pose real: corpo ainda de pé (avatar recém-montado, começo do sentar, fim do levantar) não vai para dentro da cadeira\n            float coxaAgora = CadeiraConferida.CoxaGraus(cadeira);\n            float pesoPose = float.IsNaN(coxaAgora) ? 1f : Mathf.Clamp01((coxaAgora - SENTAR_COXA_ENTRA) / Mathf.Max(1f, SENTAR_COXA_INTEIRO - SENTAR_COXA_ENTRA));\n            bool poseSentadaReal = float.IsNaN(coxaAgora) || coxaAgora >= SENTAR_COXA_SOLTA;\n            var a = sentarAplicado * Mathf.Min(pesoSentado, pesoPose);\n"),
 ("            pes.suspenso = sentado; pes.alturaPelaMalha = sentado; pes.coxaAlto = 0f;\n",
  "            pes.suspenso = sentado && poseSentadaReal; pes.alturaPelaMalha = sentado && poseSentadaReal; pes.coxaAlto = 0f;\n"),
])
edit(sys.argv[2], [
 ("        static Mesh bake;\n",
  "        static readonly Dictionary<int, Animator> corpos = new Dictionary<int, Animator>();\n        /// <summary>Ângulo (°) da coxa esquerda do corpo visível com a vertical: ~25 de pé, ~90 sentado. NaN sem corpo visível.</summary>\n        public static float CoxaGraus(Objetos.ObjetoPreso cadeira)\n        {\n            if (cadeira == null || cadeira.raizVisual == null) return float.NaN;\n            int id = cadeira.raizVisual.GetInstanceID();\n            if (!corpos.TryGetValue(id, out var an) || an == null)\n            {\n                an = null; foreach (var x in cadeira.raizVisual.GetComponentsInChildren<Animator>()) if (x.isHuman) { an = x; break; }\n                if (an == null) return float.NaN;\n                corpos[id] = an;\n            }\n            Transform cx = an.GetBoneTransform(HumanBodyBones.LeftUpperLeg), jx = an.GetBoneTransform(HumanBodyBones.LeftLowerLeg);\n            return cx == null || jx == null ? float.NaN : Vector3.Angle(jx.position - cx.position, Vector3.down);\n        }\n\n        static Mesh bake;\n"),
])
print("transicao aplicada")
