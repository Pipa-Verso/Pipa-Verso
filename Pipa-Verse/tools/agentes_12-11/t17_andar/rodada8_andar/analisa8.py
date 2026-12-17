# t17 rodada8 — analisa a PROVA 8 (fora do Unity): para cada passada (normal / sem PesNoChao / sem PesNoChao e sem Contatos):
#  (1) deslize do pé em cada apoio (tornozelo na altura mínima ±6 mm por ≥ 6 quadros, como o monta.py da rodada 6);
#  (2) centro do vaivém de cada pé (frente/trás em relação ao jogador) × o do Blender (blender_ref.json) — perna deslocada?;
#  (3) músculos que o avatar do jogador TEM (HumanPoseHandler) × a curva do clipe andar_jogador.anim no mesmo tempo de clipe —
#      se batem, o Unity aplicou o clipe certo e a diferença está no avatar (músculo → osso); se não, alguém mexe depois (IK/scripts);
#  (4) estado do PesNoChao (peso, quadril baixado, apoio).
# Uso (de tools/): python agentes_12-11/t17_andar/rodada8_andar/analisa8.py   → imprime e grava analise8.txt
import os, sys, math, json
P = os.path.dirname(os.path.abspath(__file__)); sys.path.insert(0, os.path.join(os.path.dirname(P), "rodada7_andar"))
from ler_anim import curvas
sys.stdout.reconfigure(encoding="utf-8", errors="replace")
ANIM = r"D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63/Assets/PipaVerse/Resources/AnimacoesJogadorGenies/andar_jogador.anim"
MN = ["Left Upper Leg Front-Back", "Right Upper Leg Front-Back", "Left Lower Leg Stretch", "Right Lower Leg Stretch", "Left Foot Up-Down", "Right Foot Up-Down", "Left Upper Leg Twist In-Out", "Right Upper Leg Twist In-Out"]
SAI = []
def log(s=""): print(s); SAI.append(s)

def ler(arq):
    R = []
    for ln in open(arq, encoding="utf-8"):
        a = ln.split()
        if len(a) < 31: continue
        d = {"t": float(a[0])}
        v3 = lambda i: (float(a[i]), float(a[i + 1]), float(a[i + 2]))
        d["pos"], d["te"], d["pe"], d["td"], d["pd"] = v3(4), v3(8), v3(12), v3(16), v3(20); d["anim"] = a[26]
        k = {a[i]: i for i in range(len(a))}
        if "tclip" in k: d["tclip"] = float(a[k["tclip"] + 1])
        if "quadril" in k: d["quad"] = v3(k["quadril"] + 1)
        for nm in ("peso", "offQ", "apE", "apD", "tzE", "tzD"):
            if nm in k:
                try: d[nm] = float(a[k[nm] + 1])
                except ValueError: pass
        if "pes" in k: d["pes"] = a[k["pes"] + 1]
        if "mus" in k: d["mus"] = [float(x) if x != "?" else None for x in a[k["mus"] + 1:k["mus"] + 9]]
        if "av" in k: d["av"] = a[k["av"] + 1]
        R.append(d)
    return R

def eixo(R):
    a, b = R[0]["pos"], R[-1]["pos"]; dx, dz = b[0] - a[0], b[2] - a[2]; n = math.hypot(dx, dz); return (dx / n, dz / n)

def rel(p, pos, d): return (p[0] - pos[0]) * d[0] + (p[2] - pos[2]) * d[1], p[1] - pos[1]

def apoios(R, k, d):
    reg = [r for r in R if r["t"] >= 0.8 and r["anim"].startswith("andar")]
    hs = [r[k][1] - r["pos"][1] for r in reg]; mn = min(hs); ap = [h <= mn + 0.006 for h in hs]
    out = []; i = 0
    while i < len(reg):
        if not ap[i]: i += 1; continue
        j = i
        while j < len(reg) and ap[j]: j += 1
        if j - i >= 6:
            w0 = reg[i][k]; w1 = reg[j - 1][k]
            out.append((reg[i]["t"], reg[j - 1]["t"], ((w1[0] - w0[0]) * d[0] + (w1[2] - w0[2]) * d[1]) * 100))
        i = j
    return out

ref = json.load(open(os.path.join(P, "blender_ref.json")))
def centro_blender(k):
    us = [q[k][0] - q["quadril"][0] for q in ref["q"]]; return (max(us) + min(us)) / 2, max(us) - min(us)
cb = {k: centro_blender(k) for k in ("tor_e", "tor_d")}
C = curvas(ANIM); dur = C[MN[0]][-1][0]
def clip(nome, t):
    ks = C[nome]; t = t % dur
    for (ta, va), (tb, vb) in zip(ks, ks[1:]):
        if ta <= t <= tb: return va + (vb - va) * (t - ta) / (tb - ta)
    return ks[-1][1]

for nome in ("andar", "andar_semPesNoChao", "andar_semPes_semContatos"):
    arq = os.path.join(P, "med8_%s.txt" % nome)
    if not os.path.exists(arq): log("== %s: sem dados (%s)" % (nome, arq)); continue
    R = ler(arq); d = eixo(R)
    reg = [r for r in R if 1.0 <= r["t"] <= 2.8]
    log("== %s: %d amostras; animações %s; avatar %s; PesNoChao %s" % (nome, len(R), sorted(set(r["anim"] for r in R)), sorted(set(r.get("av", "?") for r in R)), sorted(set(r.get("pes", "?") for r in reg))))
    for k, lado in (("te", "esq"), ("td", "dir")):
        ap = apoios(R, k, d)
        log("   deslize pé %s por apoio (cm): %s" % (lado, ", ".join("%+.1f (%.2f–%.2f s)" % (c, a, b) for a, b, c in ap) or "nenhum apoio achado"))
        us = [rel(r[k], r["pos"], d)[0] for r in reg]
        kb = "tor_e" if k == "te" else "tor_d"
        log("   vaivém do pé %s: centro %+.3f m, amplitude %.3f m  (Blender: centro %+.3f em relação ao quadril, amplitude %.3f)" % (lado, (max(us) + min(us)) / 2, max(us) - min(us), cb[kb][0], cb[kb][1]))
    q = [rel(r["quad"], r["pos"], d) for r in reg if "quad" in r]
    if q: log("   quadril: frente %+.3f…%+.3f m, altura %.3f…%.3f m sobre a base (Blender: altura 0,699…0,755 sobre o chão)" % (min(x[0] for x in q), max(x[0] for x in q), min(x[1] for x in q), max(x[1] for x in q)))
    oq = [r["offQ"] for r in reg if "offQ" in r]
    if oq: log("   PesNoChao: quadril baixado %+.3f…%+.3f m; peso %.2f…%.2f" % (min(oq), max(oq), min(r.get("peso", 0) for r in reg), max(r.get("peso", 0) for r in reg)))
    M = [r for r in reg if r.get("mus") and "tclip" in r]
    if M:
        for i, nm in enumerate(MN):
            dif = [abs(r["mus"][i] - clip(nm, r["tclip"])) for r in M if r["mus"][i] is not None]
            if dif: log("   músculo %-28s jogo × clipe (mesmo tempo): diferença máx %.3f, média %.3f" % (nm, max(dif), sum(dif) / len(dif)))
open(os.path.join(P, "analise8.txt"), "w", encoding="utf-8").write("\n".join(SAI) + "\n")
