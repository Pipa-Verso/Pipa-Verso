# -*- coding: utf-8 -*-
# i05 (30/11/2026) — 2ª conferência, só dos 25 trechos que o faixas_asfalto.py (traçado) deu como fora: contra o ASFALTO de verdade da
# malha (tools/malha/malha.json, a mesma que o rede_trafego.py usou), sem unir nada: só os triângulos Asfalto* a até 30 m dos pontos
# suspeitos, e teste ponto-no-triângulo das duas laterais do carro (eixo ± 0,95 m, perpendicular à faixa).
# Memória: o json inteiro é lido uma vez (≈26 MB de texto); nada de shapely/união. Rodar com o vigia de memória (< 1,5 GB).
import os, sys, json, math
AQUI = os.path.dirname(os.path.abspath(__file__)); RAIZ = os.path.abspath(os.path.join(AQUI, "..", "..", ".."))
if os.path.exists(os.path.join(RAIZ, "tools", ".PARAR_MEMORIA")): print("RECUSADO: tools/.PARAR_MEMORIA existe"); sys.exit(4)
sys.path.insert(0, AQUI)
import importlib.util
spec = importlib.util.spec_from_file_location("fa", os.path.join(AQUI, "faixas_asfalto.py"))
import io, contextlib
buf = io.StringIO()
with contextlib.redirect_stdout(buf):
    fa = importlib.util.module_from_spec(spec); spec.loader.exec_module(fa)
R, na_pista, na_boca, trechos = fa.R, fa.na_pista, fa.na_boca, sorted(fa.trechos_fora)
susp = []   # (tipo, id, x, z, ux, uz)
for tipo, idx in trechos:
    f = (R["faixas"] if tipo == "faixa" else R["conexoes"])[idx]
    for a, b in zip(f["pts"], f["pts"][1:]):
        L = math.dist(a, b); n = max(1, int(math.ceil(L)))
        if L < 1e-6: continue
        ux, uz = (b[0] - a[0]) / L, (b[1] - a[1]) / L
        for k in range(n):
            x = a[0] + (b[0] - a[0]) * k / n; z = a[1] + (b[1] - a[1]) * k / n
            if not na_pista(x, z) and not na_boca(x, z): susp.append((tipo, f.get("id", idx), x, z, ux, uz))
xs = [s[2] for s in susp]; zs = [s[3] for s in susp]
X0, X1, Z0, Z1 = min(xs) - 30, max(xs) + 30, min(zs) - 30, max(zs) + 30
M = json.load(open(os.path.join(RAIZ, "tools/malha/malha.json"), encoding="utf-8"))
CEL = 4.0; grade = {}; ntri = 0
for nome in list(M.keys()):
    m = M.pop(nome)
    if not nome.startswith("Asfalto") or not m or not m.get("t"): continue
    Vt = m["v"]
    for t in m["t"]:
        p = [Vt[i] for i in t]
        if not any(X0 <= q[0] <= X1 and Z0 <= q[1] <= Z1 for q in p): continue
        # só faces deitadas (como o rede_trafego.py: |n.z| > 0,5·|n|)
        ax, ay, az = p[1][0] - p[0][0], p[1][1] - p[0][1], p[1][2] - p[0][2]; bx, by, bz = p[2][0] - p[0][0], p[2][1] - p[0][1], p[2][2] - p[0][2]
        nx, ny, nz = ay * bz - az * by, az * bx - ax * bz, ax * by - ay * bx
        if abs(nz) <= 0.5 * math.sqrt(nx * nx + ny * ny + nz * nz) + 1e-12: continue
        tri = [(q[0], q[1]) for q in p]; ntri += 1
        for gx in range(int(math.floor(min(q[0] for q in tri) / CEL)), int(math.floor(max(q[0] for q in tri) / CEL)) + 1):
            for gz in range(int(math.floor(min(q[1] for q in tri) / CEL)), int(math.floor(max(q[1] for q in tri) / CEL)) + 1):
                grade.setdefault((gx, gz), []).append(tri)
del M
def dentro(x, z, tol=0.03):
    for (a, b, c) in grade.get((int(math.floor(x / CEL)), int(math.floor(z / CEL))), []):
        d1 = (x - b[0]) * (a[1] - b[1]) - (a[0] - b[0]) * (z - b[1]); d2 = (x - c[0]) * (b[1] - c[1]) - (b[0] - c[0]) * (z - c[1]); d3 = (x - a[0]) * (c[1] - a[1]) - (c[0] - a[0]) * (z - a[1])
        neg = d1 < -tol or d2 < -tol or d3 < -tol; pos = d1 > tol or d2 > tol or d3 > tol
        if not (neg and pos): return True
    return False
fora = {}; total = 0
for tipo, fid, x, z, ux, uz in susp:
    total += 1
    ok = all(dentro(x + s * (-uz) * 0.95, z + s * ux * 0.95) for s in (1, -1)) and dentro(x, z)
    if not ok: fora.setdefault((tipo, fid), []).append((round(x, 1), round(z, 1)))
print("== %d pontos suspeitos (25 trechos) x %d triângulos de asfalto da malha (Asfalto*, faces deitadas)" % (total, ntri))
print("   com as DUAS laterais do carro (±0,95 m) e o eixo em cima do asfalto: %d" % (total - sum(len(v) for v in fora.values())))
print("   FORA do asfalto de verdade: %d pontos em %d trechos" % (sum(len(v) for v in fora.values()), len(fora)))
for k, v in sorted(fora.items(), key=lambda kv: -len(kv[1])): print("     %s %s: %d pontos, ex. %s" % (k[0], k[1], len(v), v[:3]))

# ---- 30/11: a Laje Nova foi refeita pelo R1 em 20/10 (tools/agentes_20-10/R1: ruas novas e faixas novas pelo trafego_r1.py), DEPOIS do
# malha.json (19/10). Os pontos que ficaram fora da malha velha são conferidos contra as ruas do R1 (eixo + pista de rede_r1.montar("A")).
sys.path.insert(0, os.path.join(RAIZ, "tools", "agentes_20-10", "R1", "py"))
try:
    with contextlib.redirect_stdout(io.StringIO()):
        from rede_r1 import montar
        RUAS = montar("A")
except Exception as e:
    RUAS = []; print("   (R1 não carregou: %s)" % e)
def d_eixo(x, z, E):
    best = 1e9
    for i in range(len(E) - 1):
        a, b = E[i], E[i + 1]; dx, dz = b[0] - a[0], b[1] - a[1]; L2 = dx * dx + dz * dz
        t = 0.0 if L2 < 1e-12 else max(0.0, min(1.0, ((x - a[0]) * dx + (z - a[1]) * dz) / L2))
        best = min(best, math.hypot(a[0] + dx * t - x, a[1] + dz * t - z))
    return best
EIX = [(r["nome"], [tuple(p[:2]) for p in r["eixo"]], r["pista"]) for r in RUAS]
def na_r1(x, z):
    for nome, E, pista in EIX:
        if abs(E[0][0] - x) > 400: continue
        if d_eixo(x, z, E) <= pista / 2 - 0.95: return nome
    return None
ainda = {}; ok_r1 = 0
for (tipo, fid), pts in fora.items():
    for (x, z) in pts:
        if na_r1(x, z): ok_r1 += 1
        else: ainda.setdefault((tipo, fid), []).append((x, z))
print("== os %d pontos fora da malha de 19/10 x ruas da Laje Nova do R1 (20/10, pista/2 - 0,95 m):" % sum(len(v) for v in fora.values()))
print("   dentro da pista do R1: %d" % ok_r1)
print("   FORA também do R1: %d pontos em %d trechos" % (sum(len(v) for v in ainda.values()), len(ainda)))
for k, v in sorted(ainda.items(), key=lambda kv: -len(kv[1])): print("     %s %s: %d pontos, ex. %s" % (k[0], k[1], len(v), v[:3]))
