# Busca da pega pela borda (quadro 0), em etapas: 1) punho e giro do cotovelo (pulso reto: giro passa ao antebraço);
# 2) polegar atrás do papel; 3) dobra dos dedos com as pontas encostando na frente (0,3 a 1 cm). Zero arestas atravessando.
import bpy, json, math, itertools
g = {"__name__": "__main__", "SO_DEFINIR": True}
f = "D:/Pipa Verse/Pipa-Verse/tools/animacao/segurar_pipa.py"
try: exec(compile(open(f, encoding="utf-8").read(), f, "exec"), g)
except RuntimeError as e:
    if str(e) != "SO_DEFINIR": raise
G = g["G"]; P = g["P"]; pose = g["pose"]; pipa_matriz = g["pipa_matriz"]; colocar_mao = g["colocar_mao"]; pulso = g["pulso"]
MESH = g["MESH"]; DONO = g["DONO"]; no_losango = g["no_losango"]; S = g["S"]
G.animation_data.action = None; pose(0); Mp = pipa_matriz(0); inv = Mp.inverted()
DEDOS = ("Index", "Middle", "Ring", "Pinky")
def medir(l):
    dg = bpy.context.evaluated_depsgraph_get(); me = MESH.evaluated_get(dg).to_mesh(); W = MESH.matrix_world
    loc = {i: inv @ (W @ v.co) for i, v in enumerate(me.vertices) if DONO[i].startswith(l + "Hand")}
    cruz = {}
    for e in me.edges:
        a, b = e.vertices
        if a in loc and b in loc and (loc[a].z > 0) != (loc[b].z > 0):
            t = loc[a].z / (loc[a].z - loc[b].z)
            if no_losango(loc[a].x + (loc[b].x - loc[a].x) * t, loc[a].y + (loc[b].y - loc[a].y) * t):
                k = "polegar" if "Thumb" in DONO[a] else "dedos" if any(d in DONO[a] for d in DEDOS) else "mao"; cruz[k] = cruz.get(k, 0) + 1
    pontas = [q.z * S for i, q in loc.items() if no_losango(q.x, q.y) and any(DONO[i].startswith(l + "Hand" + d + "3") for d in DEDOS)]
    pol = [q.z * S for i, q in loc.items() if no_losango(q.x, q.y) and DONO[i].startswith((l + "HandThumb2", l + "HandThumb3"))]
    MESH.evaluated_get(dg).to_mesh_clear()
    return cruz, (min(pontas) if pontas else None), (max(pol) if pol else None), len(pontas), len(pol)
import os
_PB = "D:/Pipa Verse/Pipa-Verse/tools/animacao/pega_borda.json"
out = json.load(open(_PB)) if os.path.exists(_PB) else {}
for l in globals().get("MAOS", ("Left", "Right")):
    # etapa 1: punho / cotovelo, com dedos e polegar neutros (só a mão-base não pode atravessar)
    base = []
    ARS = [("de_baixo", t) for t in (0.15, 0.3, 0.45, 0.6)] + [("de_cima", t) for t in (0.15, 0.3)] if l == "Right" else [("e_baixo", 0.3)]
    for (ar, t), dn, dz, giro in itertools.product(ARS, (-0.035, -0.025, -0.015), (-0.07, -0.055, -0.04), (-40, -20, 0, 20, 40)):
        prm = dict(dn=dn, dz=dz, giro=giro, curva=(60, 75, 50), pol=(20, 25, 25), poly=0, polz=0, aresta=ar, t=t)
        colocar_mao(l, Mp, prm); cruz, pz, polz, npnt, npol = medir(l); tw, bd = pulso(l)
        base.append((cruz.get("mao", 0), max(0, bd - 30), -npnt, prm, tw, bd))
    base.sort(key=lambda c: c[:3]); prm = base[0][3]
    print(l, "etapa 1: mão atravessa", base[0][0], "torção", round(base[0][4]), "dobra", round(base[0][5]), prm)
    # etapa 2: polegar
    best = None
    for tx, ty, tz in itertools.product((-30, -10, 10, 30), (-40, -15, 15, 40), (-50, -25, 0, 25, 50)):
        p2 = dict(prm, pol=(tx, 20, 20), poly=ty, polz=tz)
        colocar_mao(l, Mp, p2); cruz, pz, polz, npnt, npol = medir(l)
        sc_ = (cruz.get("polegar", 0) + cruz.get("mao", 0), 0 if (polz is not None and polz < -0.002) else 1, -(npol))
        if best is None or sc_ < best[0]: best = (sc_, p2, polz, npol)
    prm = best[1]; print(l, "etapa 2: polegar atravessa", best[0][0], "polegar atrás máx z (mm)", None if best[2] is None else round(best[2] * 1000, 1), "pontos", best[3])
    # etapa 3: dobra dos dedos
    best = None
    for c1 in range(40, 101, 10):
        for c2 in (60, 80, 100):
            p3 = dict(prm, curva=(c1, c2, int(c2 * 0.7)))
            colocar_mao(l, Mp, p3); cruz, pz, polz, npnt, npol = medir(l)
            tot = sum(cruz.values()); alvo = 0 if (pz is not None and 0.003 <= pz <= 0.010) else 1
            sc_ = (tot, alvo, abs((pz or 1) - 0.006))
            if best is None or sc_ < best[0]: best = (sc_, p3, pz, cruz)
    prm = best[1]; tw, bd = (colocar_mao(l, Mp, prm), pulso(l))[1]
    print(l, "etapa 3: atravessa", best[3], "pontas dos dedos na frente a", None if best[2] is None else round(best[2] * 1000, 1), "mm; pulso torção", round(tw), "dobra", round(bd), prm)
    out[l] = prm
json.dump(out, open("D:/Pipa Verse/Pipa-Verse/tools/animacao/pega_borda.json", "w"))
