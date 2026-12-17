import bpy, os, json
from mathutils import Vector
CARRO = bpy.app.driver_namespace.get("carro_motorista", "Chevette"); TAG = bpy.app.driver_namespace.get("tag_foto", "v1")
C = json.load(open(r"D:\Pipa Verse\Pipa-Verse\tools\motorista\carros_medidas.json", encoding="utf-8"))[CARRO]
G = bpy.data.objects["Genies"]; O = G.matrix_world.translation.copy(); O.z = 0
col = bpy.data.collections["Mot_" + CARRO]
ov = bpy.data.objects[C["volante"]]; cs = [ov.matrix_world @ Vector(c) for c in ov.bound_box]; cv = sum(cs, Vector()) / 8
oc = []
for o in col.all_objects:
    if o.type == 'MESH' and o.name != C["volante"] and not o.hide_get(): o.hide_set(True); oc.append(o)
w = bpy.context.window_manager.windows[0]; ar = [x for x in w.screen.areas if x.type == 'VIEW_3D'][0]; r = [x for x in ar.regions if x.type == 'WINDOW'][0]
sp = ar.spaces.active; sp.shading.type = 'MATERIAL'; sp.overlay.show_overlays = False; rv = sp.region_3d; sp.lens = 50; rv.view_perspective = 'PERSP'
for nome, d in (("maos_motorista", (0.05, 0.8, 0.6)), ("maos_frente", (0.0, -1, 0.25)), ("maos_lado", (1, -0.2, 0.2))):
    rv.view_location = cv; rv.view_distance = 0.9; rv.view_rotation = Vector(d).normalized().to_track_quat('Z', 'Y')
    with bpy.context.temp_override(window=w, area=ar, region=r): bpy.ops.render.opengl(view_context=True)
    bpy.data.images["Render Result"].save_render(os.path.join(r"D:\Pipa Verse\Pipa-Verse\tools\motorista\fotos", f"{CARRO.lower()}_{nome}_{TAG}.png"))
for o in oc: o.hide_set(False)
