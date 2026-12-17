# Mostra no Blender, tocando em laço, a sequência completa do motorista do Chevette com pedais e câmbio (porta cortada só na tela).
import bpy, json, bmesh
from mathutils import Vector
CARRO = bpy.app.driver_namespace.get("carro_motorista", "Chevette"); c = CARRO.lower()
C = json.load(open(r"D:\Pipa Verse\Pipa-Verse\tools\motorista\carros_medidas.json", encoding="utf-8"))[CARRO]
G = bpy.data.objects["Genies"]; O = G.matrix_world.translation.copy(); O.z = 0
col = bpy.data.collections["Mot_" + CARRO]; sc = bpy.context.scene
for k in ("Fusca", "Chevette", "Kia", "Onibus"): bpy.data.collections["Mot_" + k].hide_viewport = (k != CARRO)
PEC = {k: bpy.data.objects[f"{CARRO}_{k}"] for k in ("Pedal_Acel", "Pedal_Freio", "Pedal_Embr", "Alavanca")}
SEQ = [f"dirigir_{c}", f"marcha_1_2_{c}", f"dirigir_{c}", f"marcha_2_3_{c}", f"dirigir_{c}", f"marcha_3_4_{c}", f"dirigir_{c}", f"pe_acel_freio_{c}", f"frear_{c}"]
def montar_nla(ob, prefixo):
    ad = ob.animation_data or ob.animation_data_create(); ad.action = None
    for t in list(ad.nla_tracks): ad.nla_tracks.remove(t)
    tr = ad.nla_tracks.new(); tr.name = "sequencia_motorista"; ini = 0
    for nome in SEQ:
        a = bpy.data.actions.get(prefixo + nome)
        n = int(bpy.data.actions[nome].frame_range[1] - bpy.data.actions[nome].frame_range[0]) + 1
        if a:
            st = tr.strips.new(nome, ini, a); st.blend_type = 'REPLACE'; st.extrapolation = 'HOLD_FORWARD'
        ini += n
    return ini
fim = montar_nla(G, "")
for k, o in PEC.items(): montar_nla(o, k + "_")
sc.frame_start, sc.frame_end = 0, fim - 1; sc.frame_set(0); sc.render.fps = 30
# corte da porta do motorista (modificador só para ver; não altera a malha)
cort = bpy.data.objects.get("corte_mostrar")
if not cort:
    me = bpy.data.meshes.new("corte_mostrar"); bm = bmesh.new(); bmesh.ops.create_cube(bm, size=1); bm.to_mesh(me); bm.free()
    cort = bpy.data.objects.new("corte_mostrar", me); sc.collection.objects.link(cort)
cort.location = O + Vector((C["quadril"][0] + 0.2 + 5, 0, 2)); cort.scale = (10, 20, 10); cort.hide_set(True); cort.hide_render = True
for o in ([] if CARRO == "Onibus" else col.all_objects):
    if o.type == 'MESH' and o.data.polygons and o not in PEC.values() and not o.modifiers.get("corte_mostrar"):
        m = o.modifiers.new("corte_mostrar", 'BOOLEAN'); m.operation = 'DIFFERENCE'; m.object = cort; m.solver = 'FLOAT'
w = bpy.context.window_manager.windows[0]; ar = [x for x in w.screen.areas if x.type == 'VIEW_3D'][0]; r = [x for x in ar.regions if x.type == 'WINDOW'][0]
sp = ar.spaces.active; sp.shading.type = 'MATERIAL'; sp.overlay.show_overlays = False; sp.lens = 30; rv = sp.region_3d; rv.view_perspective = 'PERSP'
X = C["quadril"][0]
rv.view_location = O + Vector((X - 0.05, -0.55, 0.55)); rv.view_distance = 1.75; rv.view_rotation = Vector((1, 0.3, 0.32)).normalized().to_track_quat('Z', 'Y')
with bpy.context.temp_override(window=w, area=ar, region=r):
    if not bpy.context.screen.is_animation_playing: bpy.ops.screen.animation_play()
print("tocando", fim, "quadros:", SEQ)
