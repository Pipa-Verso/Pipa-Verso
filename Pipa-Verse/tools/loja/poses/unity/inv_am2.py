import bpy
sc = bpy.context.scene
for n in ("amarracao_feixe", "amarracao_linha_esticada"):
    o = bpy.data.objects[n]; d = o.data
    print(n, "data anim:", d.animation_data.action.name if d.animation_data and d.animation_data.action else None, "bevel", d.bevel_depth, "splines", len(d.splines), [len(s.points) + len(s.bezier_points) for s in d.splines][:5])
def snap():
    dg = bpy.context.evaluated_depsgraph_get(); r = {}
    for n in ("amarracao_feixe", "amarracao_linha_esticada"):
        o = bpy.data.objects[n]; me = o.evaluated_get(dg).to_mesh(); r[n] = (o.matrix_world.copy(), [o.matrix_world @ v.co for v in me.vertices], [v.co.copy() for v in me.vertices]); o.evaluated_get(dg).to_mesh_clear()
    return r
sc.frame_set(0); a = snap()
for fr in (15, 30, 45):
    sc.frame_set(fr); b = snap()
    for k in a: print(fr, k, "mundo máx(mm)", round(max((p - q).length for p, q in zip(a[k][1], b[k][1])) * 1000, 2), "local máx(mm)", round(max((p - q).length for p, q in zip(a[k][2], b[k][2])) * 1000, 2), len(a[k][1]))
sc.frame_set(0)
