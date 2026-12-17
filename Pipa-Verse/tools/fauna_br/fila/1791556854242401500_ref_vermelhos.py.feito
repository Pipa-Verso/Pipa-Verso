import bpy
g = bpy.data.objects["Quati"]; arm = bpy.data.objects["Quati_rig"]; sc = bpy.context.scene
def vermelhos(lim=0.5):
    dg = bpy.context.evaluated_depsgraph_get(); me = g.evaluated_get(dg).to_mesh(); pior = [0.0] * len(g.data.vertices)
    for e in g.data.edges:
        a, b = e.vertices; l0 = (g.data.vertices[a].co - g.data.vertices[b].co).length
        if l0 < 1e-6: continue
        r = (me.vertices[a].co - me.vertices[b].co).length / l0; dv = max(0.0, (r - 1.0) / 0.5, (1.0 - r) / 0.4)
        pior[a] = max(pior[a], dv); pior[b] = max(pior[b], dv)
    g.evaluated_get(dg).to_mesh_clear(); return sum(1 for d in pior if d > lim), sum(1 for d in pior if d > 1.0)
for ac in ("qt_andar_APROVADA", "qt_parado_APROVADA", "qt_fucar"):
    arm.animation_data.action = bpy.data.actions[ac]; f0, f1 = map(int, bpy.data.actions[ac].frame_range); m = (0, 0, 0)
    for f in range(f0, f1 + 1, 2):
        sc.frame_set(f); bpy.context.view_layer.update(); v = vermelhos()
        if v[0] > m[0]: m = (v[0], v[1], f)
    print(f"{ac}: pior q{m[2]} vermelhos(>0,5) {m[0]} muito vermelhos(>1) {m[1]}")
