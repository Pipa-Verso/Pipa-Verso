# vídeo das animações do motorista (porta do motorista cortada só na tela): uma vista 3/4 por dentro pela porta e uma dos pés
import bpy, os, json, bmesh
from mathutils import Vector
CARRO = bpy.app.driver_namespace.get("carro_motorista", "Chevette"); c = CARRO.lower()
C = json.load(open(r"D:\Pipa Verse\Pipa-Verse\tools\motorista\carros_medidas.json", encoding="utf-8"))[CARRO]
G = bpy.data.objects["Genies"]; O = G.matrix_world.translation.copy(); O.z = 0
col = bpy.data.collections["Mot_" + CARRO]; sc = bpy.context.scene
PEC = {k: bpy.data.objects[f"{CARRO}_{k}"] for k in ("Pedal_Acel", "Pedal_Freio", "Pedal_Embr", "Alavanca")}
me = bpy.data.meshes.new("corte_v"); bm = bmesh.new(); bmesh.ops.create_cube(bm, size=1); bm.to_mesh(me); bm.free()
cort = bpy.data.objects.new("corte_video", me); sc.collection.objects.link(cort)
cort.location = O + Vector((C["quadril"][0] + 0.2 + 5, 0, 2)); cort.scale = (10, 20, 10); cort.hide_set(True); cort.hide_render = True
mods = []
for o in col.all_objects:
    if o.type == 'MESH' and o.data.polygons and not o.hide_get() and o not in PEC.values():
        m = o.modifiers.new("corte_foto", 'BOOLEAN'); m.operation = 'DIFFERENCE'; m.object = cort; m.solver = 'FLOAT'; mods.append((o, m))
w = bpy.context.window_manager.windows[0]; ar = [x for x in w.screen.areas if x.type == 'VIEW_3D'][0]; r = [x for x in ar.regions if x.type == 'WINDOW'][0]
sp = ar.spaces.active; sp.shading.type = 'MATERIAL'; sp.overlay.show_overlays = False; rv = sp.region_3d; sp.lens = 30; rv.view_perspective = 'PERSP'
sc.render.resolution_x, sc.render.resolution_y = 1280, 720; sc.render.fps = 30
sc.render.image_settings.media_type = 'VIDEO'; sc.render.ffmpeg.format = 'MPEG4'; sc.render.ffmpeg.codec = 'H264'; sc.render.ffmpeg.constant_rate_factor = 'HIGH'
X = C["quadril"][0]
VISTAS = {"geral": ((X - 0.05, -0.45, 0.65), 1.55, (1, 0.35, 0.35)), "pes": ((X - 0.05, -0.72, 0.36), 0.95, (1, 0.05, 0.4))}
SAIDA = r"D:\Pipa Verse\Pipa-Verse\tools\motorista\videos"; os.makedirs(SAIDA, exist_ok=True)
CLIPES = [f"dirigir_{c}", f"pe_acel_freio_{c}", f"frear_{c}", f"marcha_1_2_{c}", f"marcha_2_3_{c}", f"marcha_3_4_{c}"]
for nome in CLIPES:
    a = bpy.data.actions.get(nome)
    if not a: continue
    G.animation_data.action = a
    for k, o in PEC.items():
        pa = bpy.data.actions.get(f"{k}_{nome}"); o.animation_data_create(); o.animation_data.action = pa
    q0, q1 = int(a.frame_range[0]), int(a.frame_range[1]); sc.frame_start, sc.frame_end = q0, q1
    for vn, (loc, dist, d) in VISTAS.items():
        rv.view_location = O + Vector(loc); rv.view_distance = dist; rv.view_rotation = Vector(d).normalized().to_track_quat('Z', 'Y')
        sc.render.filepath = os.path.join(SAIDA, f"{nome}_{vn}_")
        with bpy.context.temp_override(window=w, area=ar, region=r): bpy.ops.render.opengl(animation=True, view_context=True)
    print(nome, "gravado")
for o, m in mods: o.modifiers.remove(m)
bpy.data.objects.remove(cort)
G.animation_data.action = bpy.data.actions[f"dirigir_{c}"]
print(sorted(os.listdir(SAIDA)))
