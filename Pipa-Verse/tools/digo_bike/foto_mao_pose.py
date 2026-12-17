import bpy, math
from mathutils import Euler
N = bpy.data.objects["Digo_genies"]; sc = bpy.context.scene
bpy.data.objects["Digo_corpo"].hide_set(False)
area = next(a for w in bpy.context.window_manager.windows for a in w.screen.areas if a.type == 'VIEW_3D')
win = next(w for w in bpy.context.window_manager.windows if area in w.screen.areas[:])
reg = next(r for r in area.regions if r.type == 'WINDOW'); r3 = area.spaces[0].region_3d
area.spaces[0].overlay.show_bones = False
for q in (0, 18):
    sc.frame_set(q)
    for L in ("Left", "Right"):
        c = N.matrix_world @ N.pose.bones[f"{L}HandMiddle1"].head
        for nome, rot in (("lado", (80, 0, 90 if L == "Left" else -90)), ("cima", (0, 0, 0)), ("frente", (85, 0, 0))):
            r3.view_location = c; r3.view_rotation = Euler([math.radians(x) for x in rot]).to_quaternion(); r3.view_distance = 0.55
            sc.render.filepath = rf"D:\Pipa Verse\Pipa-Verse\tools\digo_bike\fotos\mp_q{q:02d}_{L}_{nome}.png"
            with bpy.context.temp_override(window=win, area=area, region=reg): bpy.ops.render.opengl(write_still=True, view_context=True)
sc.frame_set(0); bpy.data.objects["Digo_corpo"].hide_set(True); print("ok")
