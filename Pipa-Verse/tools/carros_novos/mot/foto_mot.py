# Fotos do motorista (janela 3D, modo Material): lado com porta/vidros escondidos, close das mãos e dos pés.
import bpy, os, math
from mathutils import Vector
CARRO = bpy.app.driver_namespace.get("carro_motorista", "Chevette"); c = CARRO.lower()
ACAO = globals().get("ACAO", f"dirigir_{c}"); Q = globals().get("Q", 28)
SAIDA = r"D:\Pipa Verse\Pipa-Verse\tools\carros_novos\mot\fotos"; os.makedirs(SAIDA, exist_ok=True)
G = bpy.data.objects["Genies"]; sc = bpy.context.scene
col = bpy.data.collections["Mot_" + CARRO]
PEC = {k: bpy.data.objects.get(f"{CARRO}_{k}") for k in ("Pedal_Acel", "Pedal_Freio", "Pedal_Embr", "Alavanca")}
_NLA = [t for o in [G] + [p for p in PEC.values() if p] if o.animation_data for t in o.animation_data.nla_tracks]
for t in _NLA: t.mute = True
G.animation_data.action = bpy.data.actions[ACAO]
for k, o in PEC.items():
    if o and bpy.data.actions.get(f"{k}_{ACAO}"): o.animation_data_create(); o.animation_data.action = bpy.data.actions[f"{k}_{ACAO}"]
sc.frame_set(Q)
esc = []
lado_mot = 1      # motorista em +X no referencial do motorista
for o in col.all_objects:
    if o.type != "MESH" or o.hide_get(): continue
    vs = [o.matrix_world @ Vector(cc) for cc in o.bound_box]; cx = sum(v.x for v in vs) / 8 - G.matrix_world.translation.x
    n = o.name.lower()
    if "glass" in n or "door" in n or ("body" in n and "glass" not in n) or (cx * lado_mot > 0.55):
        o.hide_set(True); esc.append(o)
cam = bpy.data.objects.get("FM_cam") or bpy.data.objects.new("FM_cam", bpy.data.cameras.new("FM_cam"))
if cam.name not in sc.collection.objects: sc.collection.objects.link(cam)
cam.data.clip_start = 0.01
area = next(a for w in bpy.context.window_manager.windows for a in w.screen.areas if a.type == "VIEW_3D"); win = bpy.context.window_manager.windows[0]
sp = area.spaces.active; sp.shading.type = "MATERIAL"; ov = sp.overlay.show_overlays; sp.overlay.show_overlays = False
reg = next(r for r in area.regions if r.type == "WINDOW"); cam_ant = sc.camera; sc.camera = cam; vp = sp.region_3d.view_perspective; sp.region_3d.view_perspective = "CAMERA"
sc.render.resolution_x = 900; sc.render.resolution_y = 700
def P(b): return G.matrix_world @ G.pose.bones[b].head
alvos = {"lado": (P("Hips") + Vector((1.6, -0.25, 0.25)), P("Hips") + Vector((0, -0.25, 0.0)), 35),
         "maos": ((P("LeftHand") + P("RightHand")) / 2 + Vector((0.45, 0.35, 0.25)), (P("LeftHand") + P("RightHand")) / 2, 35),
         "pes": ((P("LeftFoot") + P("RightFoot")) / 2 + Vector((-0.42, 0.30, 0.22)), (P("LeftFoot") + P("RightFoot")) / 2 + Vector((0, -0.08, 0)), 22)}
for tag, (pos, alvo, lente) in alvos.items():
    cam.data.lens = lente; cam.location = pos; cam.rotation_euler = (alvo - pos).to_track_quat("-Z", "Y").to_euler()
    with bpy.context.temp_override(window=win, area=area, region=reg):
        bpy.ops.render.opengl(view_context=True)
    bpy.data.images["Render Result"].save_render(os.path.join(SAIDA, f"{ACAO}_q{Q}_{tag}.png"))
for o in esc: o.hide_set(False)
sp.overlay.show_overlays = ov; sp.region_3d.view_perspective = vp; sc.camera = cam_ant
for t in _NLA: t.mute = False
print("fotos", ACAO, Q)
