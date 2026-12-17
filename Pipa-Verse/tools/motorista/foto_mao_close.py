import bpy, os
from mathutils import Vector
sc = bpy.context.scene; G = bpy.data.objects["Genies"]; O = G.matrix_world.translation.copy(); O.z = 0
w = bpy.context.window_manager.windows[0]; ar = [x for x in w.screen.areas if x.type == 'VIEW_3D'][0]; r = [x for x in ar.regions if x.type == 'WINDOW'][0]
rv = ar.spaces.active.region_3d; ar.spaces.active.lens = 50
esc = [o for o in bpy.data.collections["Mot_Onibus"].all_objects if o.type == 'MESH' and o.name not in ("Volante_Mercedes_0",) and not o.hide_get()]
for o in esc: o.hide_set(True)
sc.frame_set(10)
for nome, alvo, d in (("esq", (1.0, -4.66, 1.88), (0.6, -1, 0.7)), ("dir", (0.6, -4.66, 1.88), (-0.6, -1, 0.7)), ("cima", (0.8, -4.66, 1.88), (0.0, -0.4, 1))):
    rv.view_location = O + Vector(alvo); rv.view_distance = 0.55; rv.view_rotation = Vector(d).normalized().to_track_quat('Z', 'Y')
    with bpy.context.temp_override(window=w, area=ar, region=r): bpy.ops.render.opengl(view_context=True)
    bpy.data.images["Render Result"].save_render(os.path.join(r"D:\Pipa Verse\Pipa-Verse\tools\motorista\fotos", f"mao_{nome}.png"))
for o in esc: o.hide_set(False)
