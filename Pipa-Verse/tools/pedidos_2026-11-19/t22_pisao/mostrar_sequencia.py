# T22 (22/11/2026): mostra em laço guarda (60 q, laço completo) -> kb_chute_chao -> kb_pisao_chao -> guarda (60 q), numa
# faixa NLA "mostrar_kb" (como o mostrar.py). Os golpes começam e terminam no q0 da guarda: a emenda não salta.
# SEQ (global) = lista de ações em sequência. Salva o .blend de aprovação e deixa tocando.
import bpy
from mathutils import Vector
SEQ = globals()["SEQ"]; GUARDA = globals().get("GUARDA", "kb_guarda_APROVADA")
sc = bpy.context.scene; G = bpy.data.objects["Genies"]; ad = G.animation_data
w = bpy.context.window_manager.windows[0]; area = [a for a in w.screen.areas if a.type == 'VIEW_3D'][0]; sp = area.spaces.active; rv = sp.region_3d
if bpy.context.screen.is_animation_playing:
    with bpy.context.temp_override(window=w, area=area): bpy.ops.screen.animation_cancel(restore_frame=False)
ad.action = None; ad.use_nla = True
for t in list(ad.nla_tracks):
    if t.name == "mostrar_kb": ad.nla_tracks.remove(t)
tr = ad.nla_tracks.new(); tr.name = "mostrar_kb"
t = 0
s = tr.strips.new("guarda_antes", t, bpy.data.actions[GUARDA]); s.action_frame_start = 0; s.action_frame_end = 59; t += 60
for a in SEQ:
    acao = bpy.data.actions[a]; n = int(acao.frame_range[1]) + 1
    tr.strips.new(a, t, acao); t += n
s = tr.strips.new("guarda_depois", t, bpy.data.actions[GUARDA]); s.action_frame_start = 0; s.action_frame_end = 59; t += 60
sc.frame_start = 0; sc.frame_end = t - 1; sc.frame_set(0); sc.render.fps = 30
sp.shading.type = 'MATERIAL'; sp.overlay.show_overlays = True; sp.overlay.show_bones = False
c = G.matrix_world.translation.copy() + Vector((0, -0.25, 0)); c.z = 0.6
rv.view_location = c; rv.view_distance = 2.8; rv.view_perspective = 'PERSP'; rv.view_rotation = Vector((0.9, -0.6, 0.25)).normalized().to_track_quat('Z', 'Y')
bpy.ops.wm.save_mainfile()
with bpy.context.temp_override(window=w, area=area): bpy.ops.screen.animation_play()
print("tocando:", [s.name for s in tr.strips], "| quadros", t)
