import bpy
R = r"D:\Pipa Verse\Pipa-Verse"
sc = bpy.context.scene
def col(n):
    c = bpy.data.collections.get(n)
    if c is None: c = bpy.data.collections.new(n); sc.collection.children.link(c)
    return c
# BMX: as 4 coleções do asset
with bpy.data.libraries.load(R + r"\Elementos Cenario\Bikes\bmx-bikes\source\Bike.blend") as (a, b):
    b.collections = a.collections
fb = col("_Fonte_BMX")
for c in b.collections: fb.children.link(c)
# skate
fs = col("_Fonte_Skate")
antes = set(bpy.data.objects)
bpy.ops.import_scene.fbx(filepath=R + r"\PipaVerse-Unity63\Assets\SkateBoard\Meshes\SkateBoard_V1.fbx", use_anim=False)
for o in set(bpy.data.objects) - antes:
    for c in o.users_collection: c.objects.unlink(o)
    fs.objects.link(o)
bpy.context.view_layer.update()
def info(o):
    d = o.dimensions; w = o.matrix_world.translation
    return f"{o.name:28s} {o.type:8s} dim=({d.x:.3f},{d.y:.3f},{d.z:.3f}) pos=({w.x:.3f},{w.y:.3f},{w.z:.3f}) par={o.parent.name if o.parent else '-'} mats={[m.name for m in getattr(o.data,'materials',[]) if m] if o.type=='MESH' else ''} tri={len(o.data.polygons) if o.type=='MESH' else ''}"
for c in b.collections[:1]:
    for o in c.all_objects: print(info(o))
for o in fs.objects: print(info(o))
bpy.ops.wm.save_mainfile()
