import bpy, os
from mathutils import Vector
sc = bpy.context.scene
w = bpy.context.window_manager.windows[0]; ar = [x for x in w.screen.areas if x.type == 'VIEW_3D'][0]; r = [x for x in ar.regions if x.type == 'WINDOW'][0]
with bpy.context.temp_override(window=w, area=ar):
    if bpy.context.screen.is_animation_playing: bpy.ops.screen.animation_cancel(restore_frame=False)
n = 0
for o in bpy.data.collections["Mot_Onibus"].all_objects:
    m = o.modifiers.get("corte_mostrar")
    if m: o.modifiers.remove(m); n += 1
print("cortes tirados do ônibus:", n)
G = bpy.data.objects["Genies"]; O = G.matrix_world.translation.copy(); O.z = 0
rv = ar.spaces.active.region_3d
rv.view_location = O + Vector((0.8, -4.45, 1.85)); rv.view_distance = 1.1; rv.view_rotation = Vector((0.35, -1, 0.6)).normalized().to_track_quat('Z', 'Y')
esc = [o for o in bpy.data.collections["Mot_Onibus"].all_objects if o.type == 'MESH' and not o.name.startswith(("Onibus_", "Volante")) and not o.hide_get()]
for o in esc: o.hide_set(True)
for f in (5, 40, 75, 110, 150, 200, 260, 330, 400):
    sc.frame_set(f)
    with bpy.context.temp_override(window=w, area=ar, region=r): bpy.ops.render.opengl(view_context=True)
    bpy.data.images["Render Result"].save_render(os.path.join(r"D:\Pipa Verse\Pipa-Verse\tools\motorista\fotos", f"chk_{f:03d}.png"))
for o in esc: o.hide_set(False)
