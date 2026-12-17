import bpy, math
from collections import Counter
sc = bpy.context.scene; G = bpy.data.objects["Genies"]; C = bpy.data.objects["Default"]; GC = bpy.data.objects["GuardaChuva"]
G.animation_data.action = bpy.data.actions["andar_guarda_chuva"]; GC.animation_data.action = bpy.data.actions["andar_guarda_chuva_guarda"]
GRP = {g.index: g.name for g in C.vertex_groups}; DONO = [GRP[max(v.groups, key=lambda x: x.weight).group] if v.groups else "" for v in C.data.vertices]
for q in (0, 18):
    sc.frame_set(q); dg = bpy.context.evaluated_depsgraph_get(); me = C.evaluated_get(dg).to_mesh(); W = C.matrix_world
    M = GC.matrix_world; P0 = M.translation; ax = M.to_3x3().normalized().col[2]; esc = M.to_scale()[0]; RH = 0.012 * esc
    pen = []
    for i, v in enumerate(me.vertices):
        if not DONO[i].startswith("RightHand"): continue
        w = W @ v.co - P0; t = w.dot(ax)
        if -0.065 * esc < t < 0.068 * esc:
            d = (w - ax * t).length
            if d < RH: pen.append((round((RH - d) * 1000, 1), DONO[i], round(t / esc * 1000)))
    C.evaluated_get(dg).to_mesh_clear()
    pen.sort(reverse=True); print("q", q, "RH mm", round(RH * 1000, 1), "n", len(pen), pen[:8], Counter(p[1] for p in pen).most_common(6))
