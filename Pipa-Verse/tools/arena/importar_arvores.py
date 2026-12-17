# Importa as árvores de Elementos Cenario/Arvores para a coleção _Arvores_assets (X 600+, longe do mapa) e mede cada uma.
import bpy, os
from mathutils import Vector
PASTA = r"D:\Pipa Verse\Pipa-Verse\Elementos Cenario\Arvores"
col = bpy.data.collections.get("_Arvores_assets") or bpy.data.collections.new("_Arvores_assets")
if col.name not in bpy.context.scene.collection.children: bpy.context.scene.collection.children.link(col)
for o in list(col.all_objects): bpy.data.objects.remove(o, do_unlink=True)
x = 600.0
w = bpy.context.window_manager.windows[0]
a = [ar for ar in w.screen.areas if ar.type == 'VIEW_3D'][0]
for f in ("palm_tree_png_realistic.glb", "arvore_tree1.glb", "teste_arvore_2.glb", "teste_arvore_4.glb"):
    antes = set(bpy.data.objects)
    with bpy.context.temp_override(window=w, area=a):
        bpy.ops.import_scene.gltf(filepath=os.path.join(PASTA, f))
    novos = [o for o in bpy.data.objects if o not in antes]
    raiz = bpy.data.objects.new("Arv_" + f[:-4], None); col.objects.link(raiz)
    for o in novos:
        for c in o.users_collection: c.objects.unlink(o)
        col.objects.link(o)
        if o.parent is None: o.parent = raiz
    bpy.context.view_layer.update()
    pts = [o.matrix_world @ Vector(c) for o in novos if o.type == 'MESH' for c in o.bound_box]
    mn = Vector((min(p.x for p in pts), min(p.y for p in pts), min(p.z for p in pts)))
    mx = Vector((max(p.x for p in pts), max(p.y for p in pts), max(p.z for p in pts)))
    tris = sum(len(o.data.polygons) for o in novos if o.type == 'MESH')
    print(f, "objs", len(novos), "malhas", [o.data.name for o in novos if o.type == 'MESH'][:4], "dim", tuple(round(v, 2) for v in (mx - mn)), "zmin", round(mn.z, 2), "faces", tris,
          "mats", sorted({m.name for o in novos if o.type == 'MESH' for m in o.data.materials if m})[:5])
    raiz.location = (x - (mn.x + mx.x) / 2, -(mn.y + mx.y) / 2, -mn.z); x += max(mx.x - mn.x, 5) + 4
bpy.context.view_layer.update()
from mathutils import Euler
import math
r3 = a.spaces[0].region_3d
r3.view_location = ((600 + x) / 2, 0, 5); r3.view_distance = (x - 600) * 0.9 + 10
r3.view_rotation = Euler((math.radians(80), 0, 0)).to_quaternion(); r3.view_perspective = 'PERSP'
