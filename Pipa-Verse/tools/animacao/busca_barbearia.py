# busca no quadro 0 (e no pior quadro das pernas): mãos/cotovelos e avanço do joelho que não entram na cadeira
import bpy, json, itertools
from mathutils import Vector
g = {"__name__": "__main__", "SO_DEFINIR": True}
f = "D:/Pipa Verse/Pipa-Verse/tools/animacao/barbearia_sentado.py"
try: exec(compile(open(f, encoding="utf-8").read(), f, "exec"), g)
except RuntimeError as e:
    if str(e) != "SO_DEFINIR": raise
G = g["G"]; ARV = g["ARV_C"]; MESH = g["MESH"]; DONO = g["DONO"]; pose = g["pose"]
D = [Vector(d) for d in ((1, 0, 0), (-1, 0, 0), (0, 1, 0), (0, -1, 0), (0, 0, 1), (0, 0, -1))]
G.animation_data.action = None
def entra(partes):
    dg = bpy.context.evaluated_depsgraph_get(); me = MESH.evaluated_get(dg).to_mesh(); pior = 0.0
    for i, v in enumerate(me.vertices):
        if not DONO[i].startswith(partes): continue
        w = MESH.matrix_world @ v.co; loc, nrm, _, d = ARV.find_nearest(w)
        if loc is None or (w - loc).dot(nrm) >= 0 or d > 0.1: continue
        if sum(1 for dd in D if (lambda h: h[0] is not None and h[1].dot(dd) > 0)(ARV.ray_cast(w + dd * 0.0005, dd, 1.5))) >= 5: pior = max(pior, d)
    MESH.evaluated_get(dg).to_mesh_clear(); return pior
melhor = None
for x, pu in itertools.product((0.31, 0.33, 0.35, 0.375), (-0.3, -0.15, 0.0, 0.15)):
    g["X_MAO"] = x; g["POLO_U"] = pu; pose(0)
    e = entra(("LeftHand", "LeftForeArm", "LeftArm", "RightHand", "RightForeArm", "RightArm"))
    print("x", x, "polo", pu, "braço entra", round(e * 1000, 1), "mm")
    if melhor is None or e < melhor[0] - 1e-4: melhor = (e, x, pu)
pernas = None
g["X_MAO"] = 0.35; g["POLO_U"] = 0.0
for ad in (0.0, 0.02, 0.04, 0.06):
    g["QUADRIL_Y"] = g["BORDA_Y"] + 0.33 - ad; pior = 0.0
    for fr in range(0, 40, 4):
        pose(fr); pior = max(pior, entra(("LeftLeg", "RightLeg", "LeftFoot", "RightFoot", "LeftUpLeg", "RightUpLeg")))
    print("quadril adiantado", ad, "perna entra", round(pior * 1000, 1), "mm")
    if pernas is None or pior < pernas[0] - 1e-4: pernas = (pior, ad)
melhor = (0, 0.35, 0.0)
json.dump({"X_MAO": melhor[1], "POLO_U": melhor[2], "ADIANTA": pernas[1]}, open("D:/Pipa Verse/Pipa-Verse/tools/animacao/barbearia_prm.json", "w"))
print("escolha:", melhor, pernas)
