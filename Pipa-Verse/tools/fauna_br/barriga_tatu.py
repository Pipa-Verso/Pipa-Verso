# Câmera RENTE AO CHÃO olhando a barriga de lado (vista do print do Eduardo) + vista de baixo pra cima, no repouso e nos quadros do andar.
import bpy, math
from mathutils import Vector as V, Euler
g = bpy.data.objects["Tatu"]; arm = bpy.data.objects["Tatu_rig"]; sc = bpy.context.scene; arm.hide_set(True)
for c in bpy.data.collections: c.hide_viewport = (c.name != "Tatu_jogo")
win = bpy.context.window_manager.windows[0]; area = max((a for a in win.screen.areas if a.type == 'VIEW_3D'), key=lambda a: a.width * a.height); reg = [r for r in area.regions if r.type == 'WINDOW'][0]; sp = area.spaces[0]; r3 = sp.region_3d
sp.shading.type = 'MATERIAL'; sp.overlay.show_overlays = False; sp.clip_start = 0.001; sp.clip_end = 50
def foto(nome, rot, alvo, dist):
    r3.view_perspective = 'PERSP'; r3.view_location = alvo; r3.view_distance = dist; r3.view_rotation = Euler([math.radians(a) for a in rot]).to_quaternion()
    sc.render.resolution_x = 1000; sc.render.resolution_y = 700; sc.render.filepath = rf"D:\Pipa Verse\Pipa-Verse\tools\fauna_br\fotos\{nome}.png"
    with bpy.context.temp_override(window=win, area=area, region=reg): bpy.ops.render.opengl(write_still=True, view_context=True)
ac = arm.animation_data.action
for nome_q, q in (("rep", None), ("q0", 0), ("q3", 3), ("q6", 6), ("q8", 8)):
    if q is None:
        arm.animation_data.action = None
        for pb in arm.pose.bones: pb.location = (0, 0, 0); pb.rotation_quaternion = (1, 0, 0, 0)
    else: arm.animation_data.action = ac; sc.frame_set(q)
    bpy.context.view_layer.update()
    foto(f"barriga_{nome_q}_lado", (92, 0, 90), V((0, -0.19, 0.05)), 0.30)      # rente ao chão, lado esquerdo
    foto(f"barriga_{nome_q}_outro", (92, 0, -90), V((0, -0.19, 0.05)), 0.30)    # rente ao chão, lado direito
    foto(f"barriga_{nome_q}_perto", (95, 0, 60), V((0.0, -0.17, 0.06)), 0.18)   # bem perto, de baixo, 3/4
    foto(f"barriga_{nome_q}_baixo", (178, 0, 0), V((0, -0.19, 0.05)), 0.40)     # de baixo pra cima
arm.animation_data.action = ac; sp.overlay.show_overlays = True
