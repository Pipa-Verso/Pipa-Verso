import bpy
from mathutils import Vector
FBX = r"D:\Pipa Verse\Pipa-Verse\PipaVerse-Unity63\Assets\SimpleBikeControl\Models\BikeTest.fbx"
antes = set(bpy.data.objects)
bpy.ops.import_scene.fbx(filepath=FBX)
novos = [o for o in bpy.data.objects if o not in antes]
col = bpy.data.collections.get("Bike") or bpy.data.collections.new("Bike")
if col.name not in bpy.context.scene.collection.children: bpy.context.scene.collection.children.link(col)
for o in novos:
    for c in list(o.users_collection): c.objects.unlink(o)
    col.objects.link(o)
raiz = [o for o in novos if o.parent is None]
print("raízes:", [(o.name, o.type, tuple(round(v, 3) for v in o.location), tuple(round(v, 3) for v in o.rotation_euler), tuple(round(v, 3) for v in o.scale)) for o in raiz])
bpy.context.view_layer.update()
for o in novos:
    if o.type != 'MESH': continue
    cs = [o.matrix_world @ Vector(c) for c in o.bound_box]
    mn = Vector((min(c.x for c in cs), min(c.y for c in cs), min(c.z for c in cs))); mx = Vector((max(c.x for c in cs), max(c.y for c in cs), max(c.z for c in cs)))
    print(o.name, "pai", o.parent.name if o.parent else None, "min", tuple(round(v, 3) for v in mn), "max", tuple(round(v, 3) for v in mx))
