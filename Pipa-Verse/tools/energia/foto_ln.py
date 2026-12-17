import bpy, os
from mathutils import Vector
P = r"D:\Pipa Verse\Pipa-Verse\tools\energia\fotos"
w = bpy.context.window_manager.windows[0]; a = [x for x in w.screen.areas if x.type == 'VIEW_3D'][0]; r = [x for x in a.regions if x.type == 'WINDOW'][0]
sp = a.spaces.active; rv = sp.region_3d; sp.shading.type = 'MATERIAL'; sp.overlay.show_overlays = False; sp.clip_end = 2000
rv.view_perspective = 'PERSP'; sp.lens = 35
def foto(nome, loc, dist, d):
    rv.view_location = Vector(loc); rv.view_distance = dist; rv.view_rotation = Vector(d).normalized().to_track_quat('Z', 'Y')
    with bpy.context.temp_override(window=w, area=a, region=r): bpy.ops.render.opengl(view_context=True)
    bpy.data.images["Render Result"].save_render(os.path.join(P, nome))
ps = sorted([o for o in bpy.data.collections["Energia_LajeNova"].objects if o.name.startswith("PosteEnergia")], key=lambda o: o.name)
foto("ln_geral.png", (0, 0, 5), 230, (0.2, -0.7, 0.75))
for i in (2, 10, 18):
    p = ps[i].matrix_world.translation
    foto(f"ln_rua_{i}.png", (p.x, p.y, p.z + 5), 22, (0.8, -0.5, 0.18))
