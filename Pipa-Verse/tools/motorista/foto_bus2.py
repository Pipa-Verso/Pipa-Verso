import bpy, os
from mathutils import Vector
G = bpy.data.objects["Genies"]; O = G.matrix_world.translation.copy(); O.z = 0; sc = bpy.context.scene
for t in G.animation_data.nla_tracks: t.mute = True
G.animation_data.action = bpy.data.actions["dirigir_onibus"]; sc.frame_set(10)
P = lambda b: G.matrix_world @ G.pose.bones[b].head
for b in ("Hips", "LeftUpLeg", "LeftLeg", "LeftFoot", "RightLeg", "RightFoot", "RightToeBase"): print(b, tuple(round(x, 3) for x in P(b) - O))
for n in ("Onibus_Pedal_Acel", "Onibus_Pedal_Freio", "Onibus_Pedal_Embr", "Onibus_Volante", "Onibus_Cab_Banco"):
    o = bpy.data.objects[n]; cs = [o.matrix_world @ Vector(c) - O for c in o.bound_box]
    print(n, "min", tuple(round(min(c[k] for c in cs), 2) for k in range(3)), "max", tuple(round(max(c[k] for c in cs), 2) for k in range(3)))
w = bpy.context.window_manager.windows[0]; ar = [x for x in w.screen.areas if x.type == 'VIEW_3D'][0]; r = [x for x in ar.regions if x.type == 'WINDOW'][0]
rv = ar.spaces.active.region_3d
rv.view_location = O + Vector((0.83, -4.1, 1.6)); rv.view_distance = 2.4; rv.view_rotation = Vector((1, 0.1, 0.15)).normalized().to_track_quat('Z', 'Y')
col = bpy.data.collections["Mot_Onibus"]; esc = [o for o in col.all_objects if o.type == 'MESH' and not o.name.startswith("Onibus_") and not o.hide_get()]
for o in esc: o.hide_set(True)
with bpy.context.temp_override(window=w, area=ar, region=r): bpy.ops.render.opengl(view_context=True)
bpy.data.images["Render Result"].save_render(r"D:\Pipa Verse\Pipa-Verse\tools\motorista\fotos\bus_debug.png")
for o in esc: o.hide_set(False)
for t in G.animation_data.nla_tracks: t.mute = False
G.animation_data.action = None
