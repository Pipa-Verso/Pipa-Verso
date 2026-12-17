# Conferência da escalar_laje (roda dentro do Blender):
# (1) malha do corpo DENTRO do bloco da laje (parede ou piso), por quadro, com a parte do corpo;
# (2) tremor: aceleração que troca de sentido em quadros seguidos (> 4 mm/quadro²) nos ossos principais.
import bpy
from mathutils import Vector
G = bpy.data.objects["Genies"]; M = bpy.data.objects["Default"]; sc = bpy.context.scene
ref = bpy.data.objects["laje_escalar_ref"]; bb = [ref.matrix_world @ Vector(c) for c in ref.bound_box]
G.animation_data.action = bpy.data.actions["escalar_laje"]
xs = [b.x for b in bb]; ys = [b.y for b in bb]; zs = [b.z for b in bb]
x0, x1, y0, y1, z0, z1 = min(xs), max(xs), min(ys), max(ys), min(zs), max(zs)
GRP = {gr.index: gr.name for gr in M.vertex_groups}
dono = [GRP[max(v.groups, key=lambda x: x.weight).group] if v.groups else "-" for v in M.data.vertices]
f0, f1 = int(sc.frame_start), int(sc.frame_end); ruins = []; pos = {}
OSSOS = ("Hips", "Head", "LeftHand", "RightHand", "LeftFoot", "RightFoot", "LeftLeg", "RightLeg", "LeftForeArm", "RightForeArm")
for fr in range(f0, f1 + 1):
    sc.frame_set(fr); dg = bpy.context.evaluated_depsgraph_get(); me = M.evaluated_get(dg).to_mesh(); W = M.matrix_world
    pior = (0.0, "")
    for i, v in enumerate(me.vertices):
        w = W @ v.co
        if x0 < w.x < x1 and y0 < w.y < y1 and z0 < w.z < z1:
            d = min(w.x - x0, x1 - w.x, w.y - y0, y1 - w.y, w.z - z0, z1 - w.z)
            if d > pior[0]: pior = (d, dono[i])
    M.evaluated_get(dg).to_mesh_clear()
    if pior[0] > 0.01: ruins.append((fr, round(pior[0] * 100, 1), pior[1]))
    pos[fr] = {b: (G.matrix_world @ G.pose.bones[b].head).copy() for b in OSSOS}
print("quadros com malha DENTRO da laje (> 1 cm):", len(ruins))
for r in ruins: print("   q%d %.1f cm %s" % r)
trem = []
for b in OSSOS:
    acc = [((pos[fr + 1][b] - pos[fr][b]) - (pos[fr][b] - pos[fr - 1][b])) for fr in range(f0 + 1, f1)]
    for k in range(1, len(acc) - 1):
        if min(acc[k].length, acc[k - 1].length, acc[k + 1].length) > 0.004 and acc[k].dot(acc[k - 1]) < 0 and acc[k].dot(acc[k + 1]) < 0:
            trem.append((b, f0 + 1 + k, round(acc[k].length * 1000, 1)))
print("tremor (osso, quadro, mm):", len(trem), trem[:30])
sc.frame_set(0)
