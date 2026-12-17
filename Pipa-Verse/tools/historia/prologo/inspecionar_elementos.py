# Importa cada .glb de cenarios/Elementos do quarto numa coleção temporária, mede e fotografa; depois apaga tudo.
import bpy, os, math
from mathutils import Vector, Euler

PASTA = r"D:\Pipa Verse\Pipa-Verse\cenarios\Elementos do quarto"
FOTOS = r"D:\Pipa Verse\Pipa-Verse\tools\historia\fotos"
escondidas = []
for c in bpy.context.scene.collection.children:
    if not c.hide_viewport:
        c.hide_viewport = True; escondidas.append(c)
for arq in sorted(os.listdir(PASTA)):
    if not arq.lower().endswith(".glb"):
        continue
    col = bpy.data.collections.new("INSPECAO")
    bpy.context.scene.collection.children.link(col)
    antes = set(bpy.data.objects)
    bpy.ops.import_scene.gltf(filepath=os.path.join(PASTA, arq))
    novos = [o for o in bpy.data.objects if o not in antes]
    for o in novos:
        for c in list(o.users_collection): c.objects.unlink(o)
        col.objects.link(o)
    bpy.context.view_layer.update()
    pts = [o.matrix_world @ Vector(c) for o in novos if o.type == "MESH" for c in o.bound_box]
    mn = Vector((min(p.x for p in pts), min(p.y for p in pts), min(p.z for p in pts)))
    mx = Vector((max(p.x for p in pts), max(p.y for p in pts), max(p.z for p in pts)))
    tris = sum(len(o.data.polygons) for o in novos if o.type == "MESH")
    print(f"== {arq}: tam {tuple(round(v, 3) for v in (mx - mn))} min {tuple(round(v, 3) for v in mn)} faces {tris}")
    for o in novos:
        if o.type == "MESH":
            print("   ", o.name, [m.name for m in o.data.materials][:4], len(o.data.polygons))
    centro = (mn + mx) / 2
    for w in bpy.context.window_manager.windows:
        for a in w.screen.areas:
            if a.type != "VIEW_3D": continue
            s = a.spaces.active; s.shading.type = "MATERIAL"; s.overlay.show_overlays = False
            r = s.region_3d; r.view_perspective = "PERSP"; r.view_location = centro
            r.view_distance = (mx - mn).length * 1.4
            r.view_rotation = Euler((math.radians(62), 0, math.radians(-35)), "XYZ").to_quaternion()
            with bpy.context.temp_override(window=w, area=a, region=[g for g in a.regions if g.type == "WINDOW"][0]):
                bpy.context.scene.render.resolution_x = 900; bpy.context.scene.render.resolution_y = 650
                bpy.ops.render.opengl(view_context=True)
                bpy.data.images["Render Result"].save_render(os.path.join(FOTOS, "elem_" + arq.replace(" ", "_").replace(".glb", ".png")))
            break
    for o in novos:
        bpy.data.objects.remove(o, do_unlink=True)
    bpy.data.collections.remove(col)
for c in escondidas:
    c.hide_viewport = False
print("fim")
