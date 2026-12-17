# Prepara cada veículo: tira pais (mantém a posição), aplica a transformação na malha (cópia única), apaga vazios e lixo,
# e coloca cada carro lado a lado (x = 0, 8, 16, 26) para a gente olhar. Não muda escala ainda.
import bpy
from mathutils import Matrix, Vector
POS = {"Fusca": 0.0, "Chevette": 8.0, "Kia": 18.0, "Onibus": 34.0}
vl = bpy.context.view_layer; vl.update()
for nome, x in POS.items():
    col = bpy.data.collections[nome]
    obs = list(col.all_objects)
    mw = {o.name: o.matrix_world.copy() for o in obs}
    for o in obs:
        if o.type == 'MESH':
            if o.data.users > 1: o.data = o.data.copy()
    for o in obs: o.parent = None
    for o in obs:
        if o.type == 'MESH':
            o.matrix_world = Matrix.Identity(4); o.data.transform(mw[o.name])
    vazios = [o for o in obs if o.type != 'MESH']
    lixo = [o for o in obs if o.type == 'MESH' and (len(o.data.polygons) == 0 or o.name.startswith("Icosphere"))]
    bpy.data.batch_remove(ids=vazios + lixo)
    vl.update()
    ms = [o for o in col.all_objects]
    cs = [o.matrix_world @ v.co for o in ms for v in o.data.vertices]
    mn = Vector([min(c[k] for c in cs) for k in range(3)]); mx = Vector([max(c[k] for c in cs) for k in range(3)])
    c0 = (mn + mx) / 2
    for o in ms: o.data.transform(Matrix.Translation(Vector((x - c0.x, -c0.y, -mn.z))))
    print(nome, len(ms), "malhas; tamanho", tuple(round(v, 2) for v in mx - mn), "; tirei", len(vazios), "vazios e", [o for o in lixo] and len(lixo), "lixo")
w = bpy.context.window_manager.windows[0]; a = [x for x in w.screen.areas if x.type == 'VIEW_3D'][0]; r = [x for x in a.regions if x.type == 'WINDOW'][0]
sp = a.spaces.active; sp.shading.type = 'MATERIAL'; sp.overlay.show_overlays = False; rv = sp.region_3d; rv.view_perspective = 'PERSP'; sp.clip_end = 1000
rv.view_location = Vector((17, 0, 1.5)); rv.view_distance = 40; rv.view_rotation = Vector((0.15, -0.9, 0.35)).normalized().to_track_quat('Z', 'Y')
with bpy.context.temp_override(window=w, area=a, region=r): bpy.ops.render.opengl(view_context=True)
bpy.data.images["Render Result"].save_render(r"D:\Pipa Verse\Pipa-Verse\tools\carros\f_prep.png")
bpy.ops.wm.save_mainfile()
