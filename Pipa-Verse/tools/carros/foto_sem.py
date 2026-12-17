import bpy, os
from mathutils import Vector
w = bpy.context.window_manager.windows[0]; a = [x for x in w.screen.areas if x.type == 'VIEW_3D'][0]; r = [x for x in a.regions if x.type == 'WINDOW'][0]
sp = a.spaces.active; sp.shading.type = 'MATERIAL'; sp.overlay.show_overlays = False; rv = sp.region_3d
v = bpy.data.materials["Sem_Lente_vermelha"].node_tree.nodes["Principled BSDF"].inputs["Emission Strength"]; v.default_value = 6.0
for nome, d, dist, alvo in (("sem_frente.png", (0.25, -1, 0.15), 2.4, 2.4), ("sem_geral.png", (0.6, -1, 0.3), 6, 1.7)):
    rv.view_location = Vector((40, 0, alvo)); rv.view_distance = dist; rv.view_rotation = Vector(d).normalized().to_track_quat('Z', 'Y')
    with bpy.context.temp_override(window=w, area=a, region=r): bpy.ops.render.opengl(view_context=True)
    bpy.data.images["Render Result"].save_render(os.path.join(r"D:\Pipa Verse\Pipa-Verse\tools\carros", nome))
sp.overlay.show_overlays = True
