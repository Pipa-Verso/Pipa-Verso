# P12 (25/11/2026) - varredura FORA DO UNITY da correcao do braco do jogador empinando (usa p12_simular.py):
#   abrir = abducao a mais no ombro (a mao se afasta do corpo e do carretel);
#   giro  = rotacao em volta do eixo ombro->punho (so o cotovelo sai; a mao fica onde esta).
# Para cada valor: pior profundidade e numero de vertices (pele inteira e moletom) nos quadros pedidos, e quanto a mao e o
# cotovelo esquerdos andam (mm) em relacao a pose aprovada. Uso: python p12_varrer.py abrir|giro V1,V2,... [quadros a,b,c] [--dir]
import sys, io, numpy as np
import p12_simular as S

if __name__ == "__main__":
    sys.stdout = io.TextIOWrapper(sys.stdout.buffer, encoding="utf-8")
    modo = sys.argv[1]; vals = [float(x) for x in sys.argv[2].split(",")]
    qs = [int(x) for x in sys.argv[3].split(",")] if len(sys.argv) > 3 and not sys.argv[3].startswith("--") else [0, 8, 15, 22, 30]
    dois = "--dir" in sys.argv
    av = S.Avatar(); ms = [m for m in S.carregar(av, [("AvatarBase_recmdZ4c4ENEO817", [6]), ("ReeloWear_Moletom_M1", None)])]
    base = {f: av.posar(f)[1] for f in qs}
    print("modo %s (%s); quadros %s" % (modo, "os dois bracos" if dois else "so o esquerdo", qs))
    print("| graus | abd esq (min..max) | pele: quadros / v / mm | moletom: quadros / v (esq/dir) / mm | cotovelo esq anda (mm) | mao esq anda (mm) |")
    print("|---|---|---|---|---|---|")
    for g in vals:
        par = (g, g if dois else 0.0); res = {m.rotulo: [0, 0, 0.0, 0, 0] for m in ms}; ab = []; dc = 0.0; dm = 0.0
        for f in qs:
            D, P = av.posar(f, par if modo == "abrir" else (0.0, 0.0), par if modo == "giro" else (0.0, 0.0))
            ab.append(av.abd(P, "Left")[0])
            dc = max(dc, np.linalg.norm(P["LeftForeArm"] - base[f]["LeftForeArm"])); dm = max(dm, np.linalg.norm(P["LeftHand"] - base[f]["LeftHand"]))
            for m in ms:
                r = m.dentro(m.posar(av, D, P)); t = res[m.rotulo]
                if r:
                    ne = sum(x[2] for x in r); t[0] += 1; t[1] = max(t[1], len(r)); t[2] = max(t[2], max(x[1] for x in r)); t[3] = max(t[3], ne); t[4] = max(t[4], len(r) - ne)
        p, mo = res[ms[0].rotulo], res[ms[1].rotulo]
        print("| %+5.1f | %.1f..%.1f | %d / %d / %.1f | %d / %d (%d/%d) / %.1f | %.1f | %.1f |"
              % (g, min(ab), max(ab), p[0], p[1], p[2] * 1000, mo[0], mo[1], mo[3], mo[4], mo[2] * 1000, dc * 1000, dm * 1000))
