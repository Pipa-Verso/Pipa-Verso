import bpy, mathutils
raiz = bpy.data.objects["Torre_T3_NE_torre_vidro_escura"]
if raiz.location.x < 200: raiz.location.x += 371.0; raiz.location.y += 371.5
for o in bpy.data.objects:
    if o.parent is None and o is not raiz and "escada_mao" in o.keys(): bpy.data.objects.remove(o, do_unlink=True)
bpy.context.view_layer.update()
def desc(o):
    r = [o]
    for c in o.children: r += desc(c)
    return r
for o in desc(raiz):
    bb = [o.matrix_world @ mathutils.Vector(c) for c in o.bound_box] if o.type == 'MESH' else [o.matrix_world.translation]
    mn = [min(v[i] for v in bb) for i in range(3)]; mx = [max(v[i] for v in bb) for i in range(3)]
    print(o.name, o.type, "escada" if "escada_mao" in o.keys() else "", [round(v, 2) for v in mn], [round(v, 2) for v in mx], len(o.data.polygons) if o.type == 'MESH' else "")
