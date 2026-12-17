# P01 23/11/2026 (11ª parte, depois da reprovação do CQ): LEI "nenhum membro entra no corpo" — na remada a ponta do pé que empurra
# encostava 6–13 mm no outro pé (MEMBRO×CORPO, pele do corpo assada) em 0–2 quadros por percurso. Correção na POSE
# CALCULADA — solução definitiva (24/11, ordem do Eduardo: a remada não será refeita no Blender): depois do ajuste do pé, se os pés (linha
# tornozelo → ponta, de cada lado) ficam a menos de PES_DIST_MIN, a perna do pé que está FORA do shape (o que empurra) abre o que
# falta pela coxa (abdução de poucos graus, dentro da biomecânica). O pé que está no shape não se mexe (pé × shape continua ≤ 1 mm).
# Ensaio: python aplicar_pes.py <pasta_com_Skate> <pasta_antes>
import sys, shutil, datetime, os
S = r"D:\Pipa Verse\Pipa-Verse\PipaVerse-Unity63\Assets\PipaVerse\Scripts"
A = r"D:\Pipa Verse\Pipa-Verse\tools\pedidos_2026-11-23\p01_skate_rampa\antes"
if len(sys.argv) > 2: S, A = sys.argv[1], sys.argv[2]
F = os.path.join(S, "Skate.cs")
t = open(F, encoding="utf-8", newline="").read()
shutil.copy(F, os.path.join(A, "Skate_" + datetime.datetime.now().strftime("%Y-%m-%d_%H%M") + "_pes.cs"))
velho = '''            LerSola(); FolgaPes[0] = FolgaDoPe(0); FolgaPes[1] = FolgaDoPe(1);'''
novo = '''            LerSola(); FolgaPes[0] = FolgaDoPe(0); FolgaPes[1] = FolgaDoPe(1);
            AfastarPes();                                                                         // P01: na remada o pé que empurra nunca encosta no outro'''
velho2 = '''        float FolgaDoPe(int k)
        {'''
novo2 = '''        /// <summary>P01 23/11: distância mínima (m) entre as linhas tornozelo → ponta dos dois pés (≈ a largura de um tênis + folga).</summary>
        public float pesDistMin = 0.12f;
        Transform[] ossoPonta;
        static Vector3 PontoMaisPerto(Vector3 a, Vector3 b, Vector3 p) { var ab = b - a; float t = Mathf.Clamp01(Vector3.Dot(p - a, ab) / Mathf.Max(1e-6f, ab.sqrMagnitude)); return a + ab * t; }
        /// <summary>P01 23–24/11 (LEI: nenhum membro entra no corpo; solução definitiva por ordem do Eduardo em 24/11 — a remada não
        /// será refeita no Blender): na remada, se os pés ficam a menos de pesDistMin, a perna do pé que está FORA do shape (o que
        /// empurra) abre pela coxa só o que falta (abdução de no máx. 8°, de poucos graus na prática). O tornozelo não é tocado (o pé
        /// gira junto com a perna, sem torção), e o pé que está no shape não se mexe (sola × lixa continua ≤ 1 mm).</summary>
        void AfastarPes()
        {
            if (ossoPerna == null || ossoPerna[0] == null || ossoPerna[3] == null) return;
            if (ossoPonta == null) ossoPonta = new[] { OssoJogador("LeftToeBase"), OssoJogador("RightToeBase") };
            if (ossoPonta[0] == null || ossoPonta[1] == null) return;
            int fora = float.IsInfinity(FolgaPes[0]) && !float.IsInfinity(FolgaPes[1]) ? 0 : float.IsInfinity(FolgaPes[1]) && !float.IsInfinity(FolgaPes[0]) ? 1 : -1;
            if (fora < 0) return;                                                                 // os dois no shape (ou os dois fora): nada
            for (int it = 0; it < 3; it++)
            {
                Vector3 La = ossoPerna[2].position, Lb = ossoPonta[0].position + (ossoPonta[0].position - ossoPerna[2].position).normalized * 0.06f;
                Vector3 Ra = ossoPerna[5].position, Rb = ossoPonta[1].position + (ossoPonta[1].position - ossoPerna[5].position).normalized * 0.06f;
                // menor distância entre os dois segmentos (amostrada)
                float d = float.MaxValue; Vector3 pL = La, pR = Ra;
                for (int k = 0; k <= 8; k++) { var a = Vector3.Lerp(La, Lb, k / 8f); var b = PontoMaisPerto(Ra, Rb, a); float dd = (a - b).magnitude; if (dd < d) { d = dd; pL = a; pR = b; } }
                if (d >= pesDistMin) return;
                var coxa = ossoPerna[fora * 3]; var peFora = fora == 0 ? pL : pR; var peOutro = fora == 0 ? pR : pL;
                var sai = peFora - peOutro; sai -= board.transform.up * Vector3.Dot(sai, board.transform.up);   // para o lado, no plano do shape
                if (sai.sqrMagnitude < 1e-8f) sai = (fora == 0 ? -1f : 1f) * board.transform.right;
                var quadrilPe = peFora - coxa.position; float L = Mathf.Max(0.3f, quadrilPe.magnitude);
                var eixo = Vector3.Cross(quadrilPe, sai.normalized); if (eixo.sqrMagnitude < 1e-8f) return;
                float ang = Mathf.Min(8f, (pesDistMin - d + 0.002f) / L * Mathf.Rad2Deg);
                coxa.rotation = Quaternion.AngleAxis(ang, eixo.normalized) * coxa.rotation;
            }
        }

        float FolgaDoPe(int k)
        {'''
for v, n in ((velho, novo), (velho2, novo2)):
    v = v.replace("\n", "\r\n"); n = n.replace("\n", "\r\n")
    if t.count(v) != 1: sys.exit("ERRO: trecho aparece %dx: %r" % (t.count(v), v[:80]))
    t = t.replace(v, n)
open(F, "w", encoding="utf-8", newline="").write(t)
print("ok Skate.cs (pés)")
