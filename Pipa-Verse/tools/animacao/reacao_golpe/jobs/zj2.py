ACAO="esquiva_esquerda"; QS=(22,); OSSO="RightArm"; NOME="zoomombroD_ee"
# fotos rentes de uma junta. Globais: ACAO, QS, OSSO, NOME
import bpy
from mathutils import Vector
sc=bpy.context.scene; G=bpy.data.objects["Genies"]; G.animation_data.use_nla=False; G.animation_data.action=bpy.data.actions[ACAO]; W=G.matrix_world
w=bpy.context.window_manager.windows[0]; area=[a for a in w.screen.areas if a.type=='VIEW_3D'][0]; sp=area.spaces.active; rv=sp.region_3d
ov=sp.overlay.show_overlays; sp.overlay.show_overlays=False; sp.shading.type='MATERIAL'; sc.render.resolution_x=sc.render.resolution_y=600; l0=sp.lens; sp.lens=70
D="D:/Pipa Verse/Pipa-Verse/tools/animacao/gta4_luta/fotos/"
for f in QS:
    sc.frame_set(f); c=W@G.pose.bones[OSSO].head
    for i,d in enumerate((Vector((1,0,0.3)),Vector((-1,0,0.3)),Vector((0,1,0.3)),Vector((0,-1,0.3)),Vector((0.3,0.3,1)),Vector((0.4,-0.4,-0.6)))):
        rv.view_location=c; rv.view_distance=0.55; rv.view_perspective='PERSP'; rv.view_rotation=d.normalized().to_track_quat('Z','Y')
        with bpy.context.temp_override(window=w, area=area): bpy.ops.render.opengl(view_context=True)
        bpy.data.images["Render Result"].save_render(D+f"{NOME}_{f:03d}_{i}.png")
sp.lens=l0; sp.overlay.show_overlays=ov; sp.overlay.show_bones=False
print("ok")
