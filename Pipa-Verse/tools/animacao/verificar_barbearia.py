# Verificação completa da ação "barbearia_sentado" (06/10/2026), todos os quadros, pela MALHA:
# 1) nada do corpo entra na cadeira (glúteo/coxa no assento pode afundar até 10 mm: estofado);
# 2) contato: glúteo no assento e palma no topo do braço da cadeira (distância da malha);
# 3) tremor (aceleração que inverte de sinal em 3 quadros seguidos).
import bpy
from mathutils import Vector
g = {"__name__": "__main__", "SO_DEFINIR": True}
f = "D:/Pipa Verse/Pipa-Verse/tools/animacao/barbearia_sentado.py"
try: exec(compile(open(f, encoding="utf-8").read(), f, "exec"), g)
except RuntimeError as e:
    if str(e) != "SO_DEFINIR": raise
G = g["G"]; ARV = g["ARV_C"]; MESH = g["MESH"]; DONO = g["DONO"]; ASSENTO = g["ASSENTO"]
sc = bpy.context.scene; G.animation_data.action = bpy.data.actions["barbearia_sentado"]
D = [Vector(d) for d in ((1, 0, 0), (-1, 0, 0), (0, 1, 0), (0, -1, 0), (0, 0, 1), (0, 0, -1))]
ASSENTO_OK = ("Hips", "LeftUpLeg", "RightUpLeg", "Spine")
pior_ent = (0, None, None); glu = []; maos = {"Left": [], "Right": []}
for fr in range(120):
    sc.frame_set(fr); dg = bpy.context.evaluated_depsgraph_get(); me = MESH.evaluated_get(dg).to_mesh()
    vs = [MESH.matrix_world @ v.co for v in me.vertices]; MESH.evaluated_get(dg).to_mesh_clear()
    gz = []; mao = {"Left": 9.0, "Right": 9.0}
    for i, w in enumerate(vs):
        dn = DONO[i]
        loc, nrm, _, d = ARV.find_nearest(w)
        if loc is None: continue
        dentro = (w - loc).dot(nrm) < 0 and d < 0.1 and sum(1 for dd in D if (lambda h: h[0] is not None and h[1].dot(dd) > 0)(ARV.ray_cast(w + dd * 0.0005, dd, 1.5))) >= 5
        if dn.startswith(("LeftHand", "RightHand")):
            l = "Left" if dn.startswith("Left") else "Right"
            mao[l] = min(mao[l], -d if dentro else d)
        if dentro:
            lim = 0.010 if dn.startswith(ASSENTO_OK) and abs(w.z - ASSENTO) < 0.03 else 0.002
            if d > lim and d > pior_ent[0]: pior_ent = (d, fr, dn)
        if dn.startswith(ASSENTO_OK) and abs(w.z - ASSENTO) < 0.05: gz.append(w.z)
    glu.append(min(gz) - ASSENTO if gz else None)
    for l in maos: maos[l].append(mao[l])
print("ENTRA NA CADEIRA (pior):", "nada" if pior_ent[1] is None else f"{pior_ent[0]*1000:.1f} mm quadro {pior_ent[1]} {pior_ent[2]}")
gv = [x for x in glu if x is not None]
print("glúteo - assento (mm): min %.1f max %.1f" % (min(gv) * 1000, max(gv) * 1000))
# 06/10: mãos agora em cima das coxas: distância da malha da mão à malha da coxa do mesmo lado
from mathutils.bvhtree import BVHTree
cx = {"Left": [], "Right": []}
for fr in range(0, 120, 4):
    sc.frame_set(fr); dg = bpy.context.evaluated_depsgraph_get(); me = MESH.evaluated_get(dg).to_mesh()
    vs = [MESH.matrix_world @ v.co for v in me.vertices]; pol = [tuple(p.vertices) for p in me.polygons]; MESH.evaluated_get(dg).to_mesh_clear()
    for l in cx:
        arv = BVHTree.FromPolygons(vs, [p for p in pol if all(DONO[i].startswith(l + "UpLeg") for i in p)])
        cx[l].append(min(arv.find_nearest(vs[i])[3] for i, d in enumerate(DONO) if d.startswith(l + "Hand")))
for l in cx: print("palma %s à coxa (mm): min %.1f max %.1f" % (l, min(cx[l]) * 1000, max(cx[l]) * 1000))
OS = ("Hips", "Head", "LeftHand", "RightHand", "LeftForeArm", "RightForeArm", "LeftFoot", "RightFoot", "LeftLeg", "RightLeg")
pos = {}
for fr in range(120):
    sc.frame_set(fr); pos[fr] = {b: (G.matrix_world @ G.pose.bones[b].head).copy() for b in OS}
trem = []
for b in OS:
    acc = [((pos[(f + 1) % 120][b] - pos[f][b]) - (pos[f][b] - pos[(f - 1) % 120][b])) for f in range(120)]
    for k in range(120):
        a0, a1, a2 = acc[k - 1], acc[k], acc[(k + 1) % 120]
        if min(a0.length, a1.length, a2.length) > 0.003 and a1.dot(a0) < 0 and a1.dot(a2) < 0: trem.append((b, k))
print("tremor:", len(trem), trem[:10])
sc.frame_set(0)
