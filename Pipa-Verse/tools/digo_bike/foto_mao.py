import bpy, math
from mathutils import Vector, Euler
N = bpy.data.objects["Digo_genies"]; sc = bpy.context.scene
N.data.pose_position = 'REST'; bpy.context.view_layer.update()
area = next(a for w in bpy.context.window_manager.windows for a in w.screen.areas if a.type == 'VIEW_3D')
win = next(w for w in bpy.context.window_manager.windows if area in w.screen.areas[:])
reg = next(r for r in area.regions if r.type == 'WINDOW'); sp = area.spaces[0]; r3 = sp.region_3d
sp.overlay.show_bones = True; sp.shading.type = 'SOLID'; sp.shading.xray_alpha = 0.5; sp.shading.show_xray = True
N.show_in_front = True
sc.render.resolution_x, sc.render.resolution_y = 900, 900
for L, s in (("Left", 1), ("Right", -1)):
    b = N.data.bones[f"{L}Hand"]; c = N.matrix_world @ ((b.head_local + N.data.bones[f"{L}HandMiddle2"].head_local) * 0.5)
    for nome, rot in (("cima", (0, 0, 0)), ("frente", (90, 0, 0))):
        r3.view_location = c; r3.view_rotation = Euler([math.radians(x) for x in rot]).to_quaternion(); r3.view_distance = 0.35
        sc.render.filepath = rf"D:\Pipa Verse\Pipa-Verse\tools\digo_bike\fotos\mao_{L}_{nome}.png"
        with bpy.context.temp_override(window=win, area=area, region=reg): bpy.ops.render.opengl(write_still=True, view_context=True)
sp.shading.show_xray = False; sp.shading.type = 'MATERIAL'; sp.overlay.show_bones = False; N.show_in_front = False
N.data.pose_position = 'POSE'; bpy.context.view_layer.update()
print("ok")
