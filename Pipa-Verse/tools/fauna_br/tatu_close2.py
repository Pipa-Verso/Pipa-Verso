import bpy, math
from mathutils import Vector as V, Euler
g = bpy.data.objects["Tatu"]; arm = bpy.data.objects["Tatu_rig"]; sc = bpy.context.scene; arm.hide_set(True); arm.animation_data.action = bpy.data.actions[globals().get("ACAO_C", "tt_andar")]
win = bpy.context.window_manager.windows[0]; area = max((a for a in win.screen.areas if a.type == 'VIEW_3D'), key=lambda a: a.width * a.height); reg = [r for r in area.regions if r.type == 'WINDOW'][0]; sp = area.spaces[0]; r3 = sp.region_3d
sp.shading.type = 'MATERIAL'; sp.overlay.show_overlays = False; sp.clip_start = 0.001
def foto(nome, rot, alvo, dist):
    r3.view_location = alvo; r3.view_distance = dist; r3.view_rotation = Euler([math.radians(a) for a in rot]).to_quaternion()
    sc.render.resolution_x = 900; sc.render.resolution_y = 650; sc.render.filepath = rf"D:\Pipa Verse\Pipa-Verse\tools\fauna_br\fotos\{nome}.png"
    with bpy.context.temp_override(window=win, area=area, region=reg): bpy.ops.render.opengl(write_still=True, view_context=True)
for q in globals().get("QS_C", (3, 6)):
    sc.frame_set(q); bpy.context.view_layer.update()
    foto(f"tc_q{q}_coxa", (93, 0, 90), V((0.05, -0.08, 0.05)), 0.12)
    foto(f"tc_q{q}_tras", (100, 0, 0), V((0, -0.06, 0.06)), 0.22)
    foto(f"tc_q{q}_baixo", (160, 0, 30), V((0, -0.17, 0.04)), 0.26)
    foto(f"tc_q{q}_frente", (93, 0, 90), V((0.04, -0.27, 0.05)), 0.12)
    foto(f"tc_q{q}_pescoco", (88, 0, -40), V((0.0, -0.32, 0.12)), 0.20)
    foto(f"tc_q{q}_pescoco2", (88, 0, 40), V((0.0, -0.32, 0.12)), 0.20)
    foto(f"tc_q{q}_cara", (85, 0, 0), V((0.0, -0.30, 0.09)), 0.32)
    foto(f"tc_q{q}_cara34", (80, 0, -35), V((0.0, -0.30, 0.09)), 0.32)
    foto(f"tc_q{q}_nuca", (45, 0, 180), V((0.0, -0.30, 0.15)), 0.20)
    foto(f"tc_q{q}_rente", (92, 0, -90), V((0, -0.19, 0.05)), 0.30)
sp.overlay.show_overlays = True
