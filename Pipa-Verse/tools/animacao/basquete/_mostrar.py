# deixa UMA animação do basquete tocando no viewport (3/4, overlays), bola junto; ACAO global
import bpy
from mathutils import Vector
ACAO = globals().get("ACAO", "bq_drible_parado")
sc = bpy.context.scene; G = bpy.data.objects["Genies"]; B = bpy.data.objects["BolaBasquete"]
G.animation_data.action = bpy.data.actions[ACAO]; B.animation_data.action = bpy.data.actions["bola_" + ACAO]
fr = bpy.data.actions[ACAO].frame_range; sc.frame_start, sc.frame_end = int(fr[0]), int(fr[1]); sc.render.fps = 30; sc.frame_set(0)
for o in ("Tabela", "Aro"): 
    if bpy.data.objects.get(o): bpy.data.objects[o].hide_set(False)
for w in bpy.context.window_manager.windows:
    for a in w.screen.areas:
        if a.type == 'VIEW_3D':
            sp = a.spaces.active; sp.overlay.show_overlays = True; sp.shading.type = 'SOLID'; rv = sp.region_3d
            rv.view_location = G.matrix_world @ G.pose.bones['Hips'].head + Vector((0, 0, -0.1)); rv.view_distance = 3.2 if ACAO in ("bq_arremesso", "bq_bandeja") else 2.6
            rv.view_rotation = Vector((-0.8, -0.75, 0.3)).normalized().to_track_quat('Z', 'Y')
            with bpy.context.temp_override(window=w, area=a):
                if not bpy.context.screen.is_animation_playing: bpy.ops.screen.animation_play()
            break
bpy.ops.wm.save_mainfile(); print("tocando", ACAO)
