import bpy, os
from mathutils import Vector, Quaternion
CARRO = bpy.app.driver_namespace.get("carro_motorista", "Fusca"); TAG = bpy.app.driver_namespace.get("tag_foto", "v1")
col = bpy.data.collections["Mot_" + CARRO]
G = bpy.data.objects["Genies"]; O = G.matrix_world.translation.copy(); O.z = 0
sc = bpy.context.scene; sc.frame_set(0)
w = bpy.context.window_manager.windows[0]; ar = [x for x in w.screen.areas if x.type == 'VIEW_3D'][0]; r = [x for x in ar.regions if x.type == 'WINDOW'][0]
sp = ar.spaces.active; sp.shading.type = 'MATERIAL'; sp.overlay.show_overlays = False; rv = sp.region_3d; sp.lens = 50
EXT = ("skin", "nodamage", "glass", "chrome", "black", "lights", "undercarriage", "Lataria", "Vidros", "GLASS", "mask", "bory", "portas")
def ocultar(ext, lado_motorista_apenas=False):
    oc = []
    for o in col.all_objects:
        if o.type != 'MESH' or "_Roda_" in o.name: continue
        ms = " ".join(m.name for m in o.data.materials if m)
        if ext and any(k.lower() in ms.lower() for k in EXT): o.hide_set(True); oc.append(o)
    return oc
def foto(nome, loc, dist, d):
    rv.view_perspective = 'PERSP'; rv.view_location = O + Vector(loc); rv.view_distance = dist; rv.view_rotation = Vector(d).normalized().to_track_quat('Z', 'Y')
    with bpy.context.temp_override(window=w, area=ar, region=r): bpy.ops.render.opengl(view_context=True)
    bpy.data.images["Render Result"].save_render(os.path.join(r"D:\Pipa Verse\Pipa-Verse\tools\motorista\fotos", f"{CARRO.lower()}_{nome}_{TAG}.png"))
foto("fora_lado", (0.3, -0.3, 0.9), 3.2, (1, 0.15, 0.2))
foto("fora_frente", (0.25, -0.6, 0.95), 3.0, (0.25, -1, 0.25))
oc = ocultar(True)
INT = ("interior", "Bancos", "Painel", "PecasInternas", "Carpet", "Volante", "varios")
for o in col.all_objects:                                  # corte: só o interior (banco, painel, volante, assoalho)
    if o.type == 'MESH' and not o.hide_get() and ("_Roda_" in o.name or not any(k.lower() in " ".join(m.name for m in o.data.materials if m).lower() for k in INT)):
        o.hide_set(True); oc.append(o)
foto("corte_lado", (0.27, -0.35, 0.7), 2.4, (1, 0.05, 0.05))
foto("corte_cima", (0.27, -0.4, 0.75), 2.2, (0.4, 0.3, 1))
foto("corte_frente", (0.27, -0.4, 0.8), 2.0, (0.1, -1, 0.15))
for o in oc: o.hide_set(False)
