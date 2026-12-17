# -*- coding: utf-8 -*-
# i05 (30/11/2026) — os 8 postes de hoje dentro do corredor do trânsito (postes_atuais.txt): destino ATRÁS DA GUIA, pela conta.
# Regra do rede_trafego.py para poste de semáforo (a mesma ideia): na calçada, a 0,5 m da guia por dentro, a > 2 m de todo trajeto.
# Destino = ponto mais perto da via (eixo do traçado), na perpendicular, do MESMO lado em que o poste já está, a larg/2 + 0,5 m do eixo.
# Confere: o destino fica fora da pista de TODAS as vias (d > larg/2) e a >= 2 m de toda faixa/conversão.
import os, sys, json, math
AQUI = os.path.dirname(os.path.abspath(__file__)); RAIZ = os.path.abspath(os.path.join(AQUI, "..", "..", ".."))
if os.path.exists(os.path.join(RAIZ, "tools", ".PARAR_MEMORIA")): print("RECUSADO: tools/.PARAR_MEMORIA existe"); sys.exit(4)
V = json.load(open(os.path.join(RAIZ, "tools/malha/unity/trafego_rede.json"), encoding="utf-8"))
R = json.load(open(os.path.join(RAIZ, "PipaVerse-Unity63/Assets/PipaVerse/Resources/Trafego/rede_trafego.json"), encoding="utf-8"))
P = {p["nome"]: p for p in json.load(open(os.path.join(AQUI, "postes_atuais.json"), encoding="utf-8"))}
ALVO = ["Poste_Rua_Lateral_Oeste_007", "Poste_Rua_Lateral_Oeste_009", "Poste_Rua_Lateral_Oeste_011", "Poste_Rua_Lateral_Oeste_013",
        "Poste_rua_006", "Poste_rua_008", "Poste_rua_009", "Poste_050"]
def proj(px, pz, pts):
    best = None
    for a, b in zip(pts, pts[1:]):
        dx, dz = b[0] - a[0], b[1] - a[1]; L2 = dx * dx + dz * dz
        if L2 < 1e-9: continue
        t = max(0.0, min(1.0, ((px - a[0]) * dx + (pz - a[1]) * dz) / L2)); qx, qz = a[0] + dx * t, a[1] + dz * t
        d = math.hypot(qx - px, qz - pz)
        if best is None or d < best[0]: L = math.sqrt(L2); best = (d, qx, qz, dx / L, dz / L)
    return best
segs = [p for f in R["faixas"] + R["conexoes"] for p in [f["pts"]]]
def d_trafego(x, z): return min(proj(x, z, s)[0] for s in segs if len(s) > 1 and abs(s[0][0] - x) < 200 and abs(s[0][1] - z) < 200)
def na_alguma_pista(x, z):
    for v in V["vias"]:
        pr = proj(x, z, v["pts"])
        if pr and pr[0] < v["larg"] / 2: return v.get("nome", "?")
    return None
print("== destino atrás da guia dos 8 postes do corredor (a 0,5 m da guia, mesmo lado, perpendicular ao eixo da via)")
for n in ALVO:
    p = P[n]; x, y, z = p["pos"]
    via = min(V["vias"], key=lambda v: proj(x, z, v["pts"])[0]); d, qx, qz, ux, uz = proj(x, z, via["pts"])
    nx, nz = (x - qx, z - qz)
    if d < 1e-6: nx, nz = -uz, ux
    k = math.hypot(nx, nz); nx, nz = nx / k, nz / k
    alvo = via["larg"] / 2 + 0.5
    tx, tz = qx + nx * alvo, qz + nz * alvo
    print("   %-28s %-11s hoje (%.2f, %.2f, %.2f): via %s larg %.1f, a %.2f m do eixo (guia a %.2f)" % (n, p["cena"], x, y, z, via.get("nome", "?"), via["larg"], d, via["larg"] / 2))
    print("      -> destino (%.2f, %.2f) | desloca %.2f m | fora de toda pista: %s | trânsito mais perto: %.2f m" % (tx, tz, math.hypot(tx - x, tz - z), "sim" if not na_alguma_pista(tx, tz) else "NÃO (" + na_alguma_pista(tx, tz) + ")", d_trafego(tx, tz)))
