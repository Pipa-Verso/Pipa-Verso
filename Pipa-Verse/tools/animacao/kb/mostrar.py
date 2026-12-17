# Mostra no Blender: guarda (30 q) -> GOLPE -> guarda (30 q), em laço, vista 3/4. GOLPE = nome da ação (global).
import bpy
from mathutils import Vector
ACAO = globals()["ACAO"]
sc = bpy.context.scene; G = bpy.data.objects["Genies"]; ad = G.animation_data
w = bpy.context.window_manager.windows[0]; area = [a for a in w.screen.areas if a.type == 'VIEW_3D'][0]; sp = area.spaces.active; rv = sp.region_3d
if bpy.context.screen.is_animation_playing:
    with bpy.context.temp_override(window=w, area=area): bpy.ops.screen.animation_cancel(restore_frame=False)
ad.action = None; ad.use_nla = True
for t in list(ad.nla_tracks):
    if t.name == "mostrar_kb": ad.nla_tracks.remove(t)
tr = ad.nla_tracks.new(); tr.name = "mostrar_kb"
a = bpy.data.actions[ACAO]; n = int(a.frame_range[1]) + 1
s1 = tr.strips.new("g1", 0, bpy.data.actions[globals().get("GUARDA", "kb_guarda_APROVADA")]); s1.action_frame_start = 0; s1.action_frame_end = 29
s2 = tr.strips.new(ACAO, 30, a)
s3 = tr.strips.new("g2", 30 + n, bpy.data.actions[globals().get("GUARDA", "kb_guarda_APROVADA")]); s3.action_frame_start = 0; s3.action_frame_end = 29
sc.frame_start = 0; sc.frame_end = 30 + n + 29; sc.frame_set(0)
sp.shading.type = 'MATERIAL'; sp.overlay.show_overlays = True; sp.overlay.show_bones = False
c = G.matrix_world.translation.copy(); c.z = 0.7
rv.view_location = c; rv.view_distance = 2.6; rv.view_perspective = 'PERSP'; rv.view_rotation = Vector((0.9, -0.6, 0.25)).normalized().to_track_quat('Z', 'Y')
bpy.ops.wm.save_mainfile()
with bpy.context.temp_override(window=w, area=area): bpy.ops.screen.animation_play()
print("tocando guarda ->", ACAO, "-> guarda |", [s.name for s in tr.strips], "| tocando:", bpy.context.screen.is_animation_playing)
