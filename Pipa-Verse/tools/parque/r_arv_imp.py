import bpy, os
from mathutils import Vector
P = r"D:\Pipa Verse\Pipa-Verse\Elementos Cenario\Arvores"
lib = bpy.data.collections.get("Arvores_glb") or bpy.data.collections.new("Arvores_glb")
if lib.name not in bpy.context.scene.collection.children: bpy.context.scene.collection.children.link(lib)
w = bpy.context.window_manager.windows[0]; a = [x for x in w.screen.areas if x.type == 'VIEW_3D'][0]
for f in sorted(os.listdir(P)):
    if not f.endswith(".glb"): continue
    antes = set(bpy.data.objects)
    with bpy.context.temp_override(window=w, area=a):
        bpy.ops.import_scene.gltf(filepath=os.path.join(P, f))
    novos = [o for o in bpy.data.objects if o not in antes]
    bpy.context.view_layer.update()
    ms = [o for o in novos if o.type == 'MESH']
    pts = [o.matrix_world @ Vector(c) for o in ms for c in o.bound_box]
    mn = [min(p[i] for p in pts) for i in range(3)]; mx = [max(p[i] for p in pts) for i in range(3)]
    mats = set(m.name for o in ms for m in o.data.materials if m)
    imgs = set(n.image.name for o in ms for m in o.data.materials if m and m.use_nodes for n in m.node_tree.nodes if n.type == 'TEX_IMAGE' and n.image)
    print(f, "malhas", len(ms), "faces", sum(len(o.data.polygons) for o in ms), "dim", [round(mx[i]-mn[i],2) for i in range(3)], "mats", list(mats)[:5], "imgs", list(imgs)[:5])
    for o in novos:
        for c in o.users_collection: c.objects.unlink(o)
        lib.objects.link(o)
        o["glb"] = f
# conferir escadas
pr = [o for o in bpy.data.collections["Cidade_borda"].objects if o.name.startswith("Predio_") and "_" not in o.name[7:]]
sem = [o.name for o in pr if not any(c.name.endswith("_EscadaMao") for c in o.children)]
print("predios", len(pr), "sem escada", sem)
