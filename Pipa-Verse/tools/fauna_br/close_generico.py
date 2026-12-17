# Fotos de perto padrão (lei da malha): rente ao chão dos 2 lados, por baixo, por trás, pescoço/rosto, coxa e pata da frente.
import bpy, math
from mathutils import Vector as V, Euler
OBJ = globals()["OBJ"]; ACAO = globals()["ACAO"]; QS = globals()["QS"]; P = globals()["P"]   # P: dict de alvos
g = bpy.data.objects[OBJ]; arm = bpy.data.objects[OBJ + "_rig"]; sc = bpy.context.scene; arm.hide_set(True)
for c in bpy.data.collections: c.hide_viewport = (c.name != OBJ + "_jogo")
arm.animation_data.action = bpy.data.actions[ACAO]
win = bpy.context.window_manager.windows[0]; area = max((a for a in win.screen.areas if a.type == 'VIEW_3D'), key=lambda a: a.width * a.height); reg = [r for r in area.regions if r.type == 'WINDOW'][0]; sp = area.spaces[0]; r3 = sp.region_3d
sp.shading.type = 'MATERIAL'; sp.overlay.show_overlays = False; sp.clip_start = 0.001; sp.clip_end = 50
VIS = {"rente_E": ((92, 0, 90), "barriga", 1.0), "rente_D": ((92, 0, -90), "barriga", 1.0), "baixo": ((160, 0, 30), "barriga", 1.2),
       "tras": ((100, 0, 0), "quadril", 1.0), "coxa": ((93, 0, 90), "coxa", 0.5), "frente_pata": ((93, 0, 90), "pata_f", 0.5),
       "rosto": ((85, 0, 0), "cabeca", 1.0), "rosto34": ((80, 0, -35), "cabeca", 1.0), "pescoco": ((80, 0, 50), "cabeca", 1.0)}
for q in QS:
    sc.frame_set(q); bpy.context.view_layer.update()
    for nome, (rot, alvo, k) in VIS.items():
        r3.view_perspective = 'PERSP'; r3.view_location = V(P[alvo]); r3.view_distance = P["dist"] * k; r3.view_rotation = Euler([math.radians(a) for a in rot]).to_quaternion()
        sc.render.resolution_x = 800; sc.render.resolution_y = 580; sc.render.filepath = rf"D:\Pipa Verse\Pipa-Verse\tools\fauna_br\fotos\cl_{OBJ}_{nome}_{q:02d}.png"
        with bpy.context.temp_override(window=win, area=area, region=reg): bpy.ops.render.opengl(write_still=True, view_context=True)
sp.overlay.show_overlays = True
