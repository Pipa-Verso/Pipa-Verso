import bpy, os
from mathutils import Vector
sc = bpy.context.scene; sc.frame_set(1)
R = bpy.data.objects["Veiculo_Onibus"]
w = bpy.context.window_manager.windows[0]; a = [x for x in w.screen.areas if x.type == 'VIEW_3D'][0]; r = [x for x in a.regions if x.type == 'WINDOW'][0]
sp = a.spaces.active; sp.shading.type = 'MATERIAL'; sp.overlay.show_overlays = False; rv = sp.region_3d; sp.lens = 35
teto = [o for o in bpy.data.collections["Onibus"].all_objects if o.name.startswith(("Carroceria", "vidros", "escotilha", "caixas", "detalhe-interno", "lampadas", "interior", "Cubo.00", "lanternas_0", "borrachas")) and not o.hide_get()]
def foto(nome, desl, dist, d, sem_teto=False):
    for o in teto: o.hide_set(sem_teto)
    rv.view_location = R.matrix_world @ Vector(desl); rv.view_distance = dist; rv.view_rotation = Vector(d).normalized().to_track_quat('Z', 'Y')
    with bpy.context.temp_override(window=w, area=a, region=r): bpy.ops.render.opengl(view_context=True)
    bpy.data.images["Render Result"].save_render(os.path.join(r"D:\Pipa Verse\Pipa-Verse\tools\carros", nome))
foto("dec_on_fora.png", (0, 0, 1.5), 15, (-0.8, 0.5, 0.35))
foto("dec_on_dentro.png", (0, 0, 1.6), 9, (0.25, -0.2, 1), True)
foto("dec_on_roda.png", (-1.2, -2.2, 0.6), 2.6, (-1, 0.1, 0.2))
for o in teto: o.hide_set(False)
