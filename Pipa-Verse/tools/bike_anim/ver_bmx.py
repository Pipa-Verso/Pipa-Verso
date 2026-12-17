import bpy
from mathutils import Vector
SRC = r"D:\Pipa Verse\Pipa-Verse\Elementos Cenario\Bikes\bmx-bikes\source\Bike.blend"
with bpy.data.libraries.load(SRC, link=False) as (src, dst):
    print("objetos no arquivo:", len(src.objects), "| coleções:", list(src.collections))
    dst.objects = list(src.objects)
col = bpy.data.collections.get("BMX") or bpy.data.collections.new("BMX")
if col.name not in bpy.context.scene.collection.children: bpy.context.scene.collection.children.link(col)
for o in dst.objects:
    if o and o.name not in col.objects: col.objects.link(o)
bpy.context.view_layer.update()
def bb(o):
    cs = [o.matrix_world @ Vector(c) for c in o.bound_box]
    return (Vector((min(c.x for c in cs), min(c.y for c in cs), min(c.z for c in cs))), Vector((max(c.x for c in cs), max(c.y for c in cs), max(c.z for c in cs))))
for o in sorted(dst.objects, key=lambda o: (o.parent.name if o.parent else "", o.name)):
    if o is None: continue
    mn, mx = bb(o) if o.type == 'MESH' else (o.matrix_world.translation, o.matrix_world.translation)
    print(f"{o.name:28s} {o.type:8s} pai={o.parent.name if o.parent else '-':20s} loc={tuple(round(v,3) for v in o.matrix_world.translation)} min={tuple(round(v,3) for v in mn)} max={tuple(round(v,3) for v in mx)} faces={len(o.data.polygons) if o.type=='MESH' else 0} mats={[m.name for m in o.data.materials] if o.type=='MESH' else ''}")
