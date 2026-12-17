import bpy, os, math
from mathutils import Vector, Euler
P = r"D:\Pipa Verse\Pipa-Verse\cenarios\Varal"
F = r"D:\Pipa Verse\Pipa-Verse\tools\historia\fotos"
for k, (arq, esc) in enumerate((("camiseta.glb", 1.0), ("camiseta 2.glb", 0.001))):
    bpy.ops.wm.read_homefile(use_empty=True)
    bpy.ops.import_scene.gltf(filepath=os.path.join(P, arq))
    for o in bpy.data.objects:
        if o.parent is None: o.scale = o.scale * esc
    bpy.context.view_layer.update()
    pts = [o.matrix_world @ Vector(c) for o in bpy.data.objects if o.type == "MESH" for c in o.bound_box]
    mn = Vector((min(p.x for p in pts), min(p.y for p in pts), min(p.z for p in pts))); mx = Vector((max(p.x for p in pts), max(p.y for p in pts), max(p.z for p in pts)))
    print(arq, "tam", tuple(round(v, 3) for v in mx - mn))
    for w in bpy.context.window_manager.windows:
        for a in w.screen.areas:
            if a.type != "VIEW_3D": continue
            s = a.spaces.active; s.shading.type = "MATERIAL"; s.overlay.show_overlays = False
            r = s.region_3d; r.view_perspective = "PERSP"; r.view_location = (mn + mx) / 2; r.view_distance = (mx - mn).length * 1.6
            for nome, rot in ((f"cam{k}_frente.png", (90, 0, 0)), (f"cam{k}_lado.png", (90, 0, 90))):
                r.view_rotation = Euler([math.radians(v) for v in rot], "XYZ").to_quaternion()
                with bpy.context.temp_override(window=w, area=a, region=[g for g in a.regions if g.type == "WINDOW"][0]):
                    bpy.context.scene.render.resolution_x = 800; bpy.context.scene.render.resolution_y = 650
                    bpy.ops.render.opengl(view_context=True)
                    bpy.data.images["Render Result"].save_render(os.path.join(F, nome))
            break
print("ok")
