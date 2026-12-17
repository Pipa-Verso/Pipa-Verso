import bpy, math
from mathutils import Vector as V, Euler
arm = bpy.data.objects["Onca_rig"]; sc = bpy.context.scene; arm.hide_set(False); arm.show_in_front = True
for c in bpy.data.collections: c.hide_viewport = (c.name != "Onca_jogo")
win = bpy.context.window_manager.windows[0]; area = max((a for a in win.screen.areas if a.type == 'VIEW_3D'), key=lambda a: a.width * a.height); reg = [r for r in area.regions if r.type == 'WINDOW'][0]; sp = area.spaces[0]; r3 = sp.region_3d
sp.shading.type = 'MATERIAL'; sp.overlay.show_overlays = True
for nome, rot, alvo, d in globals().get("FOTOS", [("pz_lado", (90, 0, -90), (0, 0.0, 0.2), 2.2), ("pz_34", (75, 0, -140), (0, 0.2, 0.2), 2.0), ("pz_frente", (85, 0, 20), (0, -0.4, 0.2), 1.8)]):
    r3.view_perspective = 'PERSP'; r3.view_location = V(alvo); r3.view_distance = d; r3.view_rotation = Euler([math.radians(a) for a in rot]).to_quaternion()
    sc.render.resolution_x = 800; sc.render.resolution_y = 500; sc.render.filepath = rf"D:\Pipa Verse\Pipa-Verse\tools\fauna_br\fotos\{nome}.png"
    with bpy.context.temp_override(window=win, area=area, region=reg): bpy.ops.render.opengl(write_still=True, view_context=True)
