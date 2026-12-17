# pele da mão x manopla (cilindro: eixo em x, raio medido): dentro = mais perto do eixo que o raio, na faixa da manopla
import bpy
from mathutils import Vector
sc = bpy.context.scene; G = bpy.data.objects["Genies"]; G.animation_data.action = bpy.data.actions["parado_bmx"]
C = bpy.data.objects["Default"]; gr = {g.index: g.name for g in C.vertex_groups}
for fr in (0, 18):
    sc.frame_set(fr); dg = bpy.context.evaluated_depsgraph_get(); mc = C.evaluated_get(dg).to_mesh(); M = C.matrix_world
    for l, n in (("Left", "Grip"), ("Right", "Grip.001")):
        o = bpy.data.objects[n]; vs = [o.matrix_world @ v.co for v in o.data.vertices]; AX = (bpy.data.objects['BMX_Azul'].matrix_world.to_3x3() @ Vector((1, 0, 0))).normalized()
        c = sum(vs, Vector()) / len(vs); x0, x1 = min((v - c).dot(AX) for v in vs), max((v - c).dot(AX) for v in vs)
        r = max(((v - c) - AX * (v - c).dot(AX)).length for v in vs)
        ds = []
        for v in mc.vertices:
            if v.groups and gr[max(v.groups, key=lambda x: x.weight).group].startswith(l + "Hand"):
                p = M @ v.co
                if x0 <= (p - c).dot(AX) <= x1:
                    d = ((p - c) - AX * (p - c).dot(AX)).length - r; ds.append((d, gr[max(v.groups, key=lambda x: x.weight).group]))
        ds.sort()
        print(fr, l, f"raio manopla {r*1000:.1f} mm | pele mais perto {ds[0][0]*1000:.1f} mm ({ds[0][1]}) | encostando (0–3 mm): {sum(1 for d,_ in ds if 0 <= d < 0.003)} | dentro: {sum(1 for d,_ in ds if d < 0)}")
    C.evaluated_get(dg).to_mesh_clear()
