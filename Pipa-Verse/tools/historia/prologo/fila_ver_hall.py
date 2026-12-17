import bpy, math, os
from mathutils import Vector, Euler
for o in bpy.data.objects:
    if o.name in ("Ref_Fundo",): pass
fotos = [((-1.0, 70.0, 2.2), 15.0, 0, 8, "hall_1.png"), ((9.8, 79.0, 2.2), 6.0, -40, 10, "hall_2.png"), ((-10.0, 72.0, 2.0), 8.0, 90, 6, "hall_3.png")]
for w in bpy.context.window_manager.windows:
    for a in w.screen.areas:
        if a.type != "VIEW_3D": continue
        s = a.spaces.active; s.shading.type = "MATERIAL"; s.overlay.show_overlays = False
        r = s.region_3d; r.view_perspective = "PERSP"
        for alvo, dist, ang, elev, arq in fotos:
            r.view_location = Vector(alvo); r.view_distance = dist
            r.view_rotation = Euler((math.radians(90 - elev), 0, math.radians(ang)), "XYZ").to_quaternion()
            with bpy.context.temp_override(window=w, area=a, region=[g for g in a.regions if g.type == "WINDOW"][0]):
                bpy.context.scene.render.resolution_x = 1400; bpy.context.scene.render.resolution_y = 800
                bpy.ops.render.opengl(view_context=True)
                bpy.data.images["Render Result"].save_render(os.path.join(r"D:\Pipa Verse\Pipa-Verse\tools\historia\fotos", arq))
        break
print("ok")
