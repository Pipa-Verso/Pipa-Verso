# foto do viewport (OpenGL, fora do Play): FOTOS = [(acao, quadro, alvo_osso_ou_None, offset_cam(x,y,z), dist_alvo_offset, arquivo)]
import bpy
from mathutils import Vector
G = bpy.data.objects["Genies"]; sc = bpy.context.scene; foto = bpy.data.objects["foto_ref"]
for n in ("Default", "char1", "t02_chao"):
    o = bpy.data.objects.get(n)
    if o: o.hide_set(n != "t02_chao")
foto.hide_viewport = False; foto.hide_set(False)
ar = next(a for a in bpy.context.screen.areas if a.type == 'VIEW_3D'); sp = ar.spaces[0]; r3 = sp.region_3d
sp.shading.type = 'MATERIAL'; sp.overlay.show_overlays = False; sp.lens = 50; sp.clip_start = 0.005
sc.render.resolution_x, sc.render.resolution_y = 1280, 900; sc.render.image_settings.file_format = 'PNG'
def slot(ob, act):
    ob.animation_data.action = act
    if ob.animation_data.action_slot is None and len(act.slots): ob.animation_data.action_slot = act.slots[0]
for acao, fr, osso, off, arq in FOTOS:
    slot(G, bpy.data.actions[acao]); fa = bpy.data.actions.get(acao + "_foto")
    if fa: slot(foto, fa)
    sc.frame_set(fr); bpy.context.view_layer.update()
    tgt = (G.matrix_world @ G.pose.bones[osso].head) if osso else foto.matrix_world.translation.copy()
    pos = tgt + Vector(off); d = tgt - pos
    r3.view_perspective = 'PERSP'; r3.view_rotation = d.normalized().to_track_quat('-Z', 'Y'); r3.view_location = tgt; r3.view_distance = d.length
    sc.render.filepath = arq
    with bpy.context.temp_override(area=ar, region=next(r for r in ar.regions if r.type == 'WINDOW')):
        bpy.ops.render.opengl(write_still=True, view_context=True)
    print("foto", arq)
