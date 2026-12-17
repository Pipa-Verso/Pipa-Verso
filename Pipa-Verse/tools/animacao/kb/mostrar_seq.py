# Mostra em laço: guarda (30 q) -> golpe -> guarda (20 q) -> golpe ... -> guarda. SEQ (global) = lista de ações.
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
t = 0; k = 0
def guarda(n):
    global t, k
    s = tr.strips.new("g%d" % k, t, bpy.data.actions[GUARDA]); s.action_frame_start = 0; s.action_frame_end = n - 1; t += n; k += 1
guarda(60)
for a in SEQ:
    acao = bpy.data.actions[a]; n = int(acao.frame_range[1]) + 1
    tr.strips.new(a, t, acao); t += n
    guarda(60)   # a guarda completa a volta: o golpe começa no q0 dela (sem salto)
sc.frame_start = 0; sc.frame_end = t - 1; sc.frame_set(0)
sp.shading.type = 'MATERIAL'; sp.overlay.show_overlays = True; sp.overlay.show_bones = False
c = G.matrix_world.translation.copy(); c.z = 0.7
rv.view_location = c; rv.view_distance = 2.6; rv.view_perspective = 'PERSP'; rv.view_rotation = Vector((0.9, -0.6, 0.25)).normalized().to_track_quat('Z', 'Y')
bpy.ops.wm.save_mainfile()
with bpy.context.temp_override(window=w, area=area): bpy.ops.screen.animation_play()
print("tocando:", [s.name for s in tr.strips], "| quadros", t)
