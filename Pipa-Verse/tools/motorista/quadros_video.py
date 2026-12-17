import bpy, os, json, bmesh
from mathutils import Vector
CARRO = bpy.app.driver_namespace.get("carro_motorista", "Chevette"); c = CARRO.lower()
C = json.load(open(r"D:\Pipa Verse\Pipa-Verse\tools\motorista\carros_medidas.json", encoding="utf-8"))[CARRO]
G = bpy.data.objects["Genies"]; O = G.matrix_world.translation.copy(); O.z = 0
col = bpy.data.collections["Mot_" + CARRO]; sc = bpy.context.scene
_NLA = [t for o in [bpy.data.objects['Genies']] + [bpy.data.objects[f'{CARRO}_{k}'] for k in ('Pedal_Acel','Pedal_Freio','Pedal_Embr','Alavanca')] if o.animation_data for t in o.animation_data.nla_tracks]
for t in _NLA: t.mute = True
PEC = {k: bpy.data.objects[f"{CARRO}_{k}"] for k in ("Pedal_Acel", "Pedal_Freio", "Pedal_Embr", "Alavanca")}
me = bpy.data.meshes.new("corte_q"); bm = bmesh.new(); bmesh.ops.create_cube(bm, size=1); bm.to_mesh(me); bm.free()
cort = bpy.data.objects.new("corte_quadros", me); sc.collection.objects.link(cort)
cort.location = O + Vector((C["quadril"][0] + 0.2 + 5, 0, 2)); cort.scale = (10, 20, 10); cort.hide_set(True)
mods = []
for o in col.all_objects:
    if o.type == 'MESH' and o.data.polygons and not o.hide_get() and o not in PEC.values():
        m = o.modifiers.new("corte_foto", 'BOOLEAN'); m.operation = 'DIFFERENCE'; m.object = cort; m.solver = 'FLOAT'; mods.append((o, m))
w = bpy.context.window_manager.windows[0]; ar = [x for x in w.screen.areas if x.type == 'VIEW_3D'][0]; r = [x for x in ar.regions if x.type == 'WINDOW'][0]
sp = ar.spaces.active; rv = sp.region_3d; sp.lens = 30
X = C["quadril"][0]
V = {"geral": ((X - 0.05, -0.45, 0.65), 1.55, (1, 0.35, 0.35)), "pes": ((X - 0.05, -0.72, 0.36), 0.95, (1, 0.05, 0.4)), "cambio": ((X - 0.25, -0.45, 0.65), 0.9, (0.6, 0.6, 0.6))}
def foto(acao, q, vista):
    G.animation_data.action = bpy.data.actions[acao]
    for k, o in PEC.items(): o.animation_data.action = bpy.data.actions.get(f"{k}_{acao}")
    sc.frame_set(q); loc, dist, d = V[vista]
    rv.view_location = O + Vector(loc); rv.view_distance = dist; rv.view_rotation = Vector(d).normalized().to_track_quat('Z', 'Y')
    with bpy.context.temp_override(window=w, area=ar, region=r): bpy.ops.render.opengl(view_context=True)
    bpy.data.images["Render Result"].save_render(os.path.join(r"D:\Pipa Verse\Pipa-Verse\tools\motorista\fotos", f"q_{acao}_{q}_{vista}.png"))
foto(f"marcha_1_2_{c}", 20, "cambio"); foto(f"marcha_1_2_{c}", 20, "pes"); foto(f"frear_{c}", 30, "pes"); foto(f"dirigir_{c}", 30, "pes")
for o, m in mods: o.modifiers.remove(m)
bpy.data.objects.remove(cort)
G.animation_data.action = bpy.data.actions[f"dirigir_{c}"]

for t in _NLA: t.mute = False
G.animation_data.action = None
for o in PEC.values(): o.animation_data.action = None
