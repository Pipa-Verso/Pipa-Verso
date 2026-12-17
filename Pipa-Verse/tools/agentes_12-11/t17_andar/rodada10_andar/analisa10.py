# t17 rodada10 — analisa a prova (med8_*.txt da t17_prova8.cs, copiados para rodada10_andar/) com o critério da rodada 9:
#  centro do vaivém de cada pé (tornozelo × QUADRIL, eixo da caminhada — igual ao blender_ref.json) a ≤ 2 cm do Blender (blender_ref.json) e
#  deslize ≤ 1 cm em TODO apoio (tornozelo na altura mínima ±6 mm por ≥ 6 quadros; se não achar, a ponta), com ≥ 2 apoios por pé.
#  Vale para a passada NORMAL (o que o jogador vê) e a do clipe puro (sem PesNoChao e sem Contatos). Linha final T17_PROVA10=…
# Uso (de tools/): python -I agentes_12-11/t17_andar/rodada10_andar/analisa10.py   → imprime e grava analise10.txt
import os, sys, json, math
sys.stdout.reconfigure(encoding="utf-8", errors="replace")
P = os.path.dirname(os.path.abspath(__file__)); P8 = os.path.join(os.path.dirname(P), "rodada8_andar")
TOL_C, TOL_D = 0.02, 0.010
SAI = []
def log(s=""): print(s); SAI.append(s)
def ler(arq):
    R = []
    for ln in open(arq, encoding="utf-8"):
        a = ln.split()
        if len(a) < 31: continue
        k = {a[i]: i for i in range(len(a))}
        v3 = lambda n: tuple(float(x) for x in a[k[n] + 1:k[n] + 4])
        R.append({"t": float(a[0]), "pos": v3("pos"), "te": v3("tor_e"), "td": v3("tor_d"), "pe": v3("ponta_e"), "pd": v3("ponta_d"), "quad": v3("quadril"), "anim": a[k["anim"] + 1]})
    return R
ref = json.load(open(os.path.join(P8, "blender_ref.json")))
def cb(k):
    us = [q[k][0] - q["quadril"][0] for q in ref["q"]]; return (max(us) + min(us)) / 2
BL = {"te": cb("tor_e"), "td": cb("tor_d")}
def apoios(reg, k, d):
    hs = [r[k][1] - r["pos"][1] for r in reg]; mn = min(hs); ap = [h <= mn + 0.006 for h in hs]; out = []; i = 0
    while i < len(reg):
        if not ap[i]: i += 1; continue
        j = i
        while j < len(reg) and ap[j]: j += 1
        if j - i >= 6 and i > 0 and j < len(reg):
            w0, w1 = reg[i][k], reg[j - 1][k]; out.append(((w1[0] - w0[0]) * d[0] + (w1[2] - w0[2]) * d[1], reg[i]["t"], reg[j - 1]["t"]))
        i = j
    return out
ok_geral = True
for nome in ("andar", "andar_semPesNoChao", "andar_semPes_semContatos"):
    arq = os.path.join(P, "med8_%s.txt" % nome)
    if not os.path.exists(arq): log("== %s: SEM DADOS" % nome); ok_geral = ok_geral and nome == "andar_semPes_semContatos"; continue
    R = ler(arq); a, b = R[0]["pos"], R[-1]["pos"]; dx, dz = b[0] - a[0], b[2] - a[2]; n = math.hypot(dx, dz); d = (dx / n, dz / n)
    reg = [r for r in R if 1.0 <= r["t"] <= 2.8 and r["anim"].startswith("andar")]
    ok = True; log("== %s: %d amostras no trecho" % (nome, len(reg)))
    for k, kp, lado in (("te", "pe", "esq"), ("td", "pd", "dir")):
        us = [(r[k][0] - r["quad"][0]) * d[0] + (r[k][2] - r["quad"][2]) * d[1] for r in reg]; c = (max(us) + min(us)) / 2
        ap = apoios(reg, k, d); fonte = "tornozelo"
        if len(ap) < 2: ap = apoios(reg, kp, d); fonte = "ponta"
        okc = abs(c - BL[k]) <= TOL_C; okd = len(ap) >= 2 and all(abs(x[0]) <= TOL_D for x in ap)
        log("   pé %s: centro %+.3f m (Blender %+.3f) %s; deslize por apoio (%s): %s %s" % (lado, c, BL[k], "OK" if okc else "FORA",
            fonte, ", ".join("%+.1f cm (%.2f–%.2f s)" % (x[0] * 100, x[1], x[2]) for x in ap) or "nenhum apoio", "OK" if okd else "FORA"))
        if nome != "andar_semPes_semContatos": ok = ok and okc and okd
    if nome != "andar_semPes_semContatos": log("   => %s" % ("PASSOU" if ok else "FALHOU")); ok_geral = ok_geral and ok
log("T17_PROVA10=%s" % ("PASSOU" if ok_geral else "FALHOU"))
open(os.path.join(P, "analise10.txt"), "w", encoding="utf-8").write("\n".join(SAI) + "\n")
