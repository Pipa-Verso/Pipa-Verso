import bpy, os
from mathutils import Vector
bpy.context.view_layer.update()
def caixa(o):
    cs = [o.matrix_world @ Vector(b) for b in o.bound_box]
    return f"x {min(v.x for v in cs):7.1f} {max(v.x for v in cs):7.1f} y {min(v.y for v in cs):7.1f} {max(v.y for v in cs):7.1f} z {min(v.z for v in cs):6.2f} {max(v.z for v in cs):6.2f}"
for cn in ("LN_Terreno", "LN_Vegetacao"):
    c = bpy.data.collections.get(cn)
    print("==", cn, len(c.all_objects) if c else None)
    if c:
        for o in list(c.all_objects)[:12]:
            if o.type == 'MESH': print("   ", o.name[:30].ljust(30), caixa(o), len(o.data.polygons), [m.name for m in o.data.materials if m][:3])
p = r"D:\Pipa Verse\Pipa-Verse\cenarios\Mapa Relo City\Vila do Relo\Vila do Relo.blend"
with bpy.data.libraries.load(p, link=True) as (src, dst):
    dst.scenes = list(src.scenes)[:1]
sc = dst.scenes[0]; vl = sc.view_layers[0]
def anda(lc, n):
    c = lc.collection; print("   " * n + f"- {c.name} ({len(c.all_objects)}){' [EXCL]' if lc.exclude else ''}")
    if n < 2:
        for k in lc.children: anda(k, n + 1)
print("== Vila"); [anda(k, 1) for k in vl.layer_collection.children]
print("raiz:", [o.name for o in sc.collection.objects][:10])
for l in list(bpy.data.libraries): bpy.data.batch_remove(ids=[l])
