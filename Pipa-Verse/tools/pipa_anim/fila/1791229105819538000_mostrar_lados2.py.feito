import bpy
from mathutils import Vector
sc = bpy.context.scene; G = bpy.data.objects["Genies"]
G.animation_data.action = bpy.data.actions["empinar_lados_APROVADA"]
sc.frame_start = 0; sc.frame_end = 59; sc.frame_set(0)
w = bpy.context.window_manager.windows[0]; area = [a for a in w.screen.areas if a.type == 'VIEW_3D'][0]
sp = area.spaces.active; rv = sp.region_3d
sp.shading.type = 'MATERIAL'; sp.overlay.show_overlays = True
O = G.matrix_world.translation.copy(); O.z = 0
rv.view_location = O + Vector((0, -0.15, 0.95)); rv.view_distance = 2.4; rv.view_perspective = 'PERSP'
rv.view_rotation = Vector((0.45, -1.0, 0.3)).normalized().to_track_quat('Z', 'Y')
for o in bpy.context.selected_objects: o.select_set(False)
if not bpy.context.screen.is_animation_playing:
    with bpy.context.temp_override(window=w, area=area):
        bpy.ops.screen.animation_play()
print("tocando")
la = bpy.data.actions.get("linha_empinar_lados_APROVADA")
ln = bpy.data.objects.get("linha_empinar")
if la and ln and ln.animation_data: ln.animation_data.action = la
print("acao", G.animation_data.action.name, "linha", ln.animation_data.action.name if ln and ln.animation_data and ln.animation_data.action else None)
