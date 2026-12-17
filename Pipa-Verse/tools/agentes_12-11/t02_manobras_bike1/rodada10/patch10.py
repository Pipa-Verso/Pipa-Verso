# t02 rodada10 (13/11) — patch por TRECHO ÚNICO no Pedalar.cs JÁ com a rodada9. Uso: python patch10.py <Pedalar.cs>
# 1) ENTRADA do bunny hop (Fase J: Δjoelho 15–25°/q, quadril 22–29 mm/q em q8→q11): o agachar (q7→q11) rodava a 60 q/s (2× o clipe) e a
#    mistura pedalar→clipe durava 0,08 s. Agora agachar a min(aj.qpsAgachar, 30) e a mistura dura o agachar inteiro (4/30 = 0,133 s).
#    DegrauNaHora (meio-fio) usa o mesmo ritmo.
# 2) POSE PARADA (Fase J: sola esq 1,8 mm DENTRO, dir 0,2; "chão sob o pé − chão da bike" = 0 → não é o chão): a sola do jogo fica
#    ~1,4–2,2 mm mais baixa que no Blender (esqueleto/malha do avatar do jogo ≠ Genies do Blender; o pedalar mostra o mesmo ~1 mm).
#    SolaNoChao passa a MEDIR a malha: a cada 10 quadros com a pose parada, assa as malhas do avatar perto dos pés, pega o vértice mais
#    baixo de cada pé contra o chão de verdade embaixo dele e sobe o corpo inteiro o que faltar para 0,4 mm de folga (≤ 2 cm).
#    Sem mudar a pose; antes do IK das mãos (mãos voltam às manoplas). A versão da rodada9 (chão sob os ossos) é APAGADA.
import sys
p = sys.argv[1]; s = open(p, encoding="utf-8-sig", newline="").read()
if "rodada10" in s: print("JA_APLICADO"); sys.exit(0)
if "rodada9" not in s: print("NAO: o Pedalar.cs não tem a rodada9"); sys.exit(1)
N = "\n"
ini = s.find("        /// <summary>t02 13/11 rodada9 (Play: pose parada")
fim_txt = "const float SOLA_SOBE_MAX = 0.02f; float chaoParY, pesoPar; int quadroPar = -1;"
fim = s.find(fim_txt)
if ini < 0 or fim < 0 or s.count(fim_txt) != 1 or fim < ini: print("TRECHO MUDOU: SolaNoChao da rodada9"); sys.exit(1)
fim += len(fim_txt)
SOLA = N.join([
 "        /// <summary>t02 13/11 rodada10 (Play: pose parada aprovada com a sola ESQ 1,8 mm DENTRO do chão; no Blender 0,4 mm acima): mede",
 "        /// a MALHA do avatar do jogo (a sola fica ~1,4–2,2 mm mais baixa que no Blender) a cada 10 quadros com a pose parada: vértice",
 "        /// mais baixo de cada pé × chão de verdade embaixo dele, e sobe o corpo inteiro o que faltar para SOLA_FOLGA (≤ SOLA_SOBE_MAX),",
 "        /// sem mudar a pose. Chamado antes do IK das mãos (as mãos voltam às manoplas).</summary>",
 "        void SolaNoChao(Transform quadril)",
 "        {",
 "            if (pesoPar <= 0.001f || quadroPar != Time.frameCount) { sobeSola = 0f; proxSola = 0; return; }",
 "            var an = quadril.GetComponentInParent<Animator>(); if (an == null || !an.isHuman) return;",
 "            if (Time.frameCount >= proxSola)",
 "            {",
 "                proxSola = Time.frameCount + 10; float falta = 0f;",
 "                var pe = an.GetBoneTransform(HumanBodyBones.LeftFoot); var pd = an.GetBoneTransform(HumanBodyBones.RightFoot);",
 "                if (pe != null && pd != null)",
 "                {",
 "                    if (assadaSola == null) assadaSola = new Mesh();",
 "                    float yE = float.MaxValue, yD = float.MaxValue; Vector3 bE = default, bD = default;",
 "                    float yPes = Mathf.Min(pe.position.y, pd.position.y) + 0.05f;",
 "                    foreach (var r in an.GetComponentsInChildren<SkinnedMeshRenderer>())",
 "                    {",
 "                        if (!r.enabled || !r.gameObject.activeInHierarchy || r.sharedMesh == null || r.bounds.min.y > yPes) continue;",
 "                        r.BakeMesh(assadaSola, true); var vs = assadaSola.vertices; var tr = r.transform;",
 "                        for (int i = 0; i < vs.Length; i++)",
 "                        {",
 "                            var w = tr.position + tr.rotation * vs[i];",
 "                            float dE = (w - pe.position).sqrMagnitude, dD = (w - pd.position).sqrMagnitude;",
 "                            if (dE < dD) { if (dE < 0.0625f && w.y < yE) { yE = w.y; bE = w; } }",
 "                            else if (dD < 0.0625f && w.y < yD) { yD = w.y; bD = w; }",
 "                        }",
 "                    }",
 "                    if (yE < float.MaxValue && Bicicleta.ChaoY(bE, out float cE)) falta = Mathf.Max(falta, cE + SOLA_FOLGA - yE);",
 "                    if (yD < float.MaxValue && Bicicleta.ChaoY(bD, out float cD)) falta = Mathf.Max(falta, cD + SOLA_FOLGA - yD);",
 "                }",
 "                sobeSola = Mathf.Clamp(falta / Mathf.Max(0.05f, pesoPar), 0f, SOLA_SOBE_MAX);   // medido já com o peso desta mistura",
 "            }",
 "            if (sobeSola > 0f) quadril.position += Vector3.up * (sobeSola * pesoPar);",
 "        }",
 "        const float SOLA_SOBE_MAX = 0.02f, SOLA_FOLGA = 0.0004f; float chaoParY, pesoPar, sobeSola; int quadroPar = -1, proxSola; Mesh assadaSola;",
])
s = s[:ini] + SOLA + s[fim:]
T = [
 ("qPulo = Mathf.Min(Q_AGACHA, qPulo + aj.qpsAgachar * dt);",
  "qPulo = Mathf.Min(Q_AGACHA, qPulo + Mathf.Min(aj.qpsAgachar, QPS_CLIPE) * dt);   // t02 13/11 rodada10: agachar no ritmo do clipe aprovado (era 60 q/s)", 1),
 ("Mathf.Max(1f, aj.qpsAgachar)", "Mathf.Max(1f, Mathf.Min(aj.qpsAgachar, QPS_CLIPE))", 1),
 ("Mathf.Clamp01(tPulo / Mathf.Max(0.02f, aj.tempoEntradaPulo))",
  "Mathf.Clamp01(tPulo / Mathf.Max(aj.tempoEntradaPulo, (Q_AGACHA - Q_INICIO_PULO) / QPS_CLIPE))   /* t02 13/11 rodada10: mistura pedalar→pulo = o agachar inteiro (0,133 s; era 0,08 s) */", 1),
]
for a, b, n in T:
    c = s.count(a)
    if c != n: print("TRECHO MUDOU (%d x, esperado %d): %s" % (c, n, a[:80])); sys.exit(1)
    s = s.replace(a, b)
open(p, "w", encoding="utf-8-sig", newline="").write(s); print("ok")
