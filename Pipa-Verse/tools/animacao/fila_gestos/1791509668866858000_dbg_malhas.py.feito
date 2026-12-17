import bpy
from mathutils import Vector
arm = bpy.data.objects['Genies']
dg = bpy.context.evaluated_depsgraph_get(); Ainv = arm.matrix_world.inverted()
for o in bpy.data.objects:
    if o.type != 'MESH' or o.hide_get() or not o.visible_get(): continue
    mods = [(m.type, getattr(m, 'object', None).name if getattr(m, 'object', None) else None, m.show_viewport) for m in o.modifiers]
    if not any(t == 'ARMATURE' for t, _, _ in mods): continue
    ev = o.evaluated_get(dg); me = ev.to_mesh(); M = Ainv @ o.matrix_world
    zs = [(M @ v.co) for v in me.vertices]
    print(o.name, len(zs), mods, "z", round(min(v.z for v in zs), 3), round(max(v.z for v in zs), 3), "x", round(min(v.x for v in zs), 3), round(max(v.x for v in zs), 3))
    ev.to_mesh_clear()
