import bpy, os
from mathutils import Vector
P = r"D:\Pipa Verse\Pipa-Verse\Elementos Cenario\Arvores"
bib = bpy.data.collections["Biblioteca_ref"]
tmp = bpy.data.collections.get("Teste_arvores") or bpy.data.collections.new("Teste_arvores")
if tmp.name not in bpy.context.scene.collection.children: bpy.context.scene.collection.children.link(tmp)
w = bpy.context.window_manager.windows[0]
a = [x for x in w.screen.areas if x.type == 'VIEW_3D'][0]
x = 400.0
for f in sorted(os.listdir(P)):
    if not f.endswith(".glb"): continue
    antes = set(bpy.data.objects)
    with bpy.context.temp_override(window=w, area=a):
        bpy.ops.import_scene.gltf(filepath=os.path.join(P, f))
    novos = [o for o in bpy.data.objects if o not in antes]
    bpy.context.view_layer.update()
    ms = [o for o in novos if o.type == 'MESH']
    cs = [o.matrix_world @ Vector(c) for o in ms for c in o.bound_box]
    mn = Vector((min(c.x for c in cs), min(c.y for c in cs), min(c.z for c in cs))); mx = Vector((max(c.x for c in cs), max(c.y for c in cs), max(c.z for c in cs)))
    tris = sum(len(o.data.polygons) for o in ms)
    print(f, "objs", len(novos), "malhas", [o.data.name for o in ms][:4], "tam", tuple(round(v, 2) for v in (mx - mn)), "zmin", round(mn.z, 2), "faces", tris,
          "mats", sorted({m.name for o in ms for m in o.data.materials if m})[:5])
    raiz = [o for o in novos if o.parent is None]
    for o in novos:
        for c in list(o.users_collection): c.objects.unlink(o)
        tmp.objects.link(o)
    for r in raiz: r.location = r.location + Vector((x, 0, -mn.z))
    x += 15
    bpy.data.collections.get(tmp.name)
