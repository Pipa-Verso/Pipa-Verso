# P01 24/11/2026 21:5x — V4 (bloco 0 da V2 com o V3 no Play: 9/11; os 2 que falharam):
#  a) skate_funbox_xp_W_10_perto: shape 1,8 mm dentro da funbox em t=14,95 s=2,37 (quina do topo, rodas no chão −0,2 mm): a conferência
#     depois do cc.Move (AssentarDepoisDoMove) só olhava as 4 rodas; na quina convexa o meio do shape (entre os eixos) cruza a aresta.
#     Agora confere também o baixo do shape (3 linhas x = −8/0/+8 cm, 17 pontos do tail ao nose, a mesma conta do teste) e sobe o que faltar.
#  b) skate_funbox_xp_W_10_video: pé direito dentro da canela esquerda (RightFootBind × LeftLegTwist2Bind, 5,2 mm, pés a 157 mm): o
#     AfastarPes media só pé×pé. Agora mede também cada pé contra a CANELA da outra perna (joelho→tornozelo) e, se a canela é a mais
#     perto, abre só a perna daquele pé.
# Ensaio: python aplicar_v4.py <pasta> <antes>
import sys, shutil, datetime, os
S = r"D:\Pipa Verse\Pipa-Verse\PipaVerse-Unity63\Assets\PipaVerse\Scripts"
A = r"D:\Pipa Verse\Pipa-Verse\tools\pedidos_2026-11-23\p01_skate_rampa\antes"
if len(sys.argv) > 2: S, A = sys.argv[1], sys.argv[2]
F = os.path.join(S, "Skate.cs"); t = open(F, encoding="utf-8", newline="").read()
shutil.copy(F, os.path.join(A, "Skate_" + datetime.datetime.now().strftime("%Y-%m-%d_%H%M") + "_v4.cs"))
tr = [
("            if (sobe > 0.0005f && sobe < 0.3f) MoverJogador(transform.position + Vector3.up * (sobe + 0.0005f));\n",
 "            // P01 V4: o baixo do shape (entre os eixos e além) também não entra no chão — quina convexa do topo da funbox\n"
 "            {\n"
 "                float meioE = board.EntreEixos * 0.5f; var cr = board.CentroRodas;\n"
 "                for (int lx = -1; lx <= 1; lx++)\n"
 "                for (int k = -8; k <= 8; k++)\n"
 "                {\n"
 "                    float z = cr.z + k * (meioE + 0.2f) / 8f, alem = Mathf.Max(0f, Mathf.Abs(z - cr.z) - meioE - 0.05f);\n"
 "                    var q = baseRodas + rot * new Vector3(lx * 0.08f, 0.03f + alem * 0.364f, z);\n"
 "                    int m = Physics.RaycastNonAlloc(q + Vector3.up * 0.3f, Vector3.down, hitsAssentar, 0.35f, Tri.MascaraCenario, QueryTriggerInteraction.Ignore);\n"
 "                    for (int i = 0; i < m; i++)\n"
 "                    {\n"
 "                        var h = hitsAssentar[i]; if (h.collider == null || h.distance <= 0f || h.collider.GetComponentInParent<Skateboard>() != null || h.collider.GetComponentInParent<Jogador>() != null) continue;\n"
 "                        sobe = Mathf.Max(sobe, h.point.y - q.y);\n"
 "                    }\n"
 "                }\n"
 "            }\n"
 "            if (sobe > 0.0005f && sobe < 0.3f) MoverJogador(transform.position + Vector3.up * (sobe + 0.0005f));\n"),
("                if (d >= pesDistMin) return;\n"
 "                for (int q = 0; q < (ambos ? 2 : 1); q++)\n"
 "                {\n"
 "                    int lado = ambos ? q : fora;\n"
 "                    var coxa = ossoPerna[lado * 3]; var peFora = lado == 0 ? pL : pR; var peOutro = lado == 0 ? pR : pL;\n",
 "                // P01 V4: cada pé contra a CANELA da outra perna (joelho→tornozelo); se for a mais perto, abre só a perna daquele pé\n"
 "                int peCanela = -1; Vector3 pPe = La, pCan = Ra;\n"
 "                for (int sP = 0; sP < 2; sP++)\n"
 "                {\n"
 "                    Vector3 Fa = sP == 0 ? La : Ra, Fb = sP == 0 ? Lb : Rb, J = ossoPerna[(1 - sP) * 3 + 1].position, T = ossoPerna[(1 - sP) * 3 + 2].position;\n"
 "                    for (int k = 0; k <= 8; k++) { var a = Vector3.Lerp(Fa, Fb, k / 8f); var b = PontoMaisPerto(J, T, a); float dd = (a - b).magnitude; if (dd < d) { d = dd; peCanela = sP; pPe = a; pCan = b; } }\n"
 "                }\n"
 "                if (d >= pesDistMin) return;\n"
 "                bool doisLados = ambos && peCanela < 0;\n"
 "                for (int q = 0; q < (doisLados ? 2 : 1); q++)\n"
 "                {\n"
 "                    int lado = peCanela >= 0 ? peCanela : ambos ? q : fora;\n"
 "                    var coxa = ossoPerna[lado * 3]; var peFora = peCanela >= 0 ? pPe : lado == 0 ? pL : pR; var peOutro = peCanela >= 0 ? pCan : lado == 0 ? pR : pL;\n"),
("                    float ang = Mathf.Min(10f, (pesDistMin - d + 0.002f) * (ambos ? 0.5f : 1f) / L * Mathf.Rad2Deg);\n",
 "                    float ang = Mathf.Min(10f, (pesDistMin - d + 0.002f) * (doisLados ? 0.5f : 1f) / L * Mathf.Rad2Deg);\n"),
]
for a, b in tr:
    a = a.replace("\n", "\r\n"); b = b.replace("\n", "\r\n")
    if t.count(a) != 1: sys.exit(f"ERRO: {t.count(a)}x {a[:80]!r}")
    t = t.replace(a, b)
open(F, "w", encoding="utf-8", newline="").write(t); print("ok Skate.cs (v4)")
