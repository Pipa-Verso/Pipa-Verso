# Cria "levantar" (= sentar_APROVADA ao contrário) e "levantar_deitado" (= deitar_APROVADA ao contrário). As aprovadas não mudam.
import bpy
def reversa(src, nome):
    a = bpy.data.actions.get(nome)
    if a: bpy.data.actions.remove(a)
    s = bpy.data.actions[src]; r = s.copy(); r.name = nome; r.use_fake_user = True
    f0, f1 = s.frame_range; cb = r.layers[0].strips[0].channelbag(r.slots[0])
    for fc in cb.fcurves:
        pts = [(k.co[0], k.co[1]) for k in fc.keyframe_points]
        for k, (x, y) in zip(fc.keyframe_points, sorted(pts, key=lambda p: p[0])):
            pass
        vals = {x: y for x, y in pts}
        for k in fc.keyframe_points:
            k.co[1] = vals[f0 + f1 - k.co[0]]; k.handle_left[1] = k.co[1]; k.handle_right[1] = k.co[1]; k.interpolation = 'LINEAR'
        fc.update()
    r.frame_start, r.frame_end = f0, f1; r.use_frame_range = True
    return r
reversa("sentar_APROVADA", "levantar"); reversa("deitar_APROVADA", "levantar_deitado")
bpy.ops.wm.save_mainfile(); print(sorted(a.name for a in bpy.data.actions if not a.name.startswith("chicken")))
