# -*- coding: utf-8 -*-
# Item 02 (02/12/2026): os 5 postes de energia dos becos/escadarias da Laje Nova (LN_039/041/043/044/045) ficam e são ligados à RE.
# Usa as MESMAS regras do I08c (i08c_plano.py: vao_ok modo 1 e modo 2 = T12 + prédios + não passa em poste) para escolher, para cada
# poste, o vão mais curto até um poste RE que fica (ou até outro beco já ligado). Saída: becos_plano.txt + becos_plano_unity.txt (V|...).
import os, sys, math, json
I08 = r"D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-11-29/i08_postes_fio"
src = open(os.path.join(I08, "i08c_plano.py"), encoding="utf-8").read().split("DIAG = {}")[0]
sys.argv = [os.path.join(I08, "i08c_plano.py")]; __file__ = sys.argv[0]
g = {"__file__": sys.argv[0], "__name__": "i08c_lib"}; exec(compile(src, sys.argv[0], "exec"), g)
P = {p["nome"]: p for p in json.load(open(os.path.join(os.path.dirname(os.path.abspath(sys.argv[0])), "..", "..", "pedidos_2026-12-01/02_postes_duplicados/postes.json")))} if False else \
    {p["nome"]: p for p in json.load(open(r"D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-12-01/02_postes_duplicados/postes.json"))}
# postes RE que saem no aplicador (fica o gêmeo I08c 0906/0908/0912; ver item02_aplicar.cs)
SAI = {"Poste_RE_0493", "Poste_RE_0815", "Poste_RE_0428", "Poste_RE_0419", "Poste_RE_0423"}
RE = {n: (p["x"], p["z"], p["y"]) for n, p in P.items() if n.startswith("Poste_RE_") and n not in SAI}
BECOS = ["PosteEnergia_LN_0%d" % i for i in (39, 41, 43, 44, 45)]
def escada(a, b):
    """beco/escadaria (02/12): como o modo 2 do I08c, mas SEM exigir seguir a rua (a escadaria não é rua) e SEMPRE com a conferência
    de prédio (o modo 2 do I08c pulava o prédio quando a regra do T12 passava: foi assim que LN_041 e LN_044 ganharam cabo dentro de casa)."""
    L = math.dist(a[:2], b[:2]); s_ = g["LineString"]([a[:2], b[:2]])
    for k in g["KP"].query_ball_point([(a[0] + b[0]) / 2, (a[1] + b[1]) / 2], L / 2 + 1):
        q = g["PXY"][k]
        if math.dist(q, a[:2]) > 0.8 and math.dist(q, b[:2]) > 0.8 and s_.distance(g["Point"](q)) < 0.6: return "passa num poste"
    RG = g["RG"]; m = g["motivo_vao"](a, b, "ilha")
    if m and not m.startswith("nível diferente"): return m
    if abs(a[2] - b[2]) / max(L, 1e-6) > 0.25: return "rampa > 25 %"
    L3 = math.dist(a, b)
    for k in range(1, 16):
        t = k / 16; x = a[0] + (b[0] - a[0]) * t; y = a[1] + (b[1] - a[1]) * t
        z = a[2] + (b[2] - a[2]) * t + RG.Z_TEL2 - 4 * RG.F_TEL * L3 * t * (1 - t)
        pz = [v for v in (g["piso_max"](x, y), RG.terreno(x, y)) if v is not None and v > -1e8]
        if pz and z - max(pz) < RG.ALT_MIN: return f"cabo a {z - max(pz):.2f} m do piso"
    return g["predio_no_vao"](a, b)
out, uni = [], []
for b in BECOS:
    A = (P[b]["x"], P[b]["z"], P[b]["y"]); cand = []
    alvos = dict(RE); alvos.update({o: (P[o]["x"], P[o]["z"], P[o]["y"]) for o in BECOS if o != b})
    for n, B in alvos.items():
        L = math.dist(A[:2], B[:2])
        if L > 40.5: continue
        g["MODO2"]["ativo"] = False; m1 = g["vao_ok"](A, B); m2 = None
        if m1: m2 = escada(A, B)
        cand.append((L, n, m1, m2))
    cand.sort()
    out.append(f"{b} ({A[0]:.1f}; {A[1]:.1f}; y {A[2]:.1f}):")
    for L, n, m1, m2 in cand: out.append(f"   {n:22s} L {L:5.1f}  modo1: {m1 or 'OK'}  |  escada: {(m2 or 'OK') if m1 else '-'}")
    ok = [c for c in cand if c[2] is None and c[1].startswith("Poste_RE")] or [c for c in cand if c[2] is None] or [c for c in cand if c[3] is None]
    if ok: out.append(f"   ESCOLHIDO {ok[0][1]} (L {ok[0][0]:.1f} m, {'modo 1' if ok[0][2] is None else 'escada'})"); uni.append(f"V|{b}|{ok[0][1]}")
    else: out.append("   SEM VÃO LEGAL")
open("becos_plano.txt", "w", encoding="utf-8").write("\n".join(out) + "\n"); open("becos_plano_unity.txt", "w").write("\n".join(uni) + "\n")
print("\n".join(out))
