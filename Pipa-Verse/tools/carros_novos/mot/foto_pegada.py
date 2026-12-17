import bpy, os
from mathutils import Vector
CARRO = bpy.app.driver_namespace.get("carro_motorista", "Chevette"); ACAO = globals().get("ACAO", "dirigir_chevette"); Q = globals().get("Q", 28)
SAIDA = r"D:\Pipa Verse\Pipa-Verse\tools\carros_novos\mot\fotos"
G = bpy.data.objects["Genies"]; sc = bpy.context.scene; col = bpy.data.collections["Mot_" + CARRO]
for t in G.animation_data.nla_tracks: t.mute = True
G.animation_data.action = bpy.data.actions[ACAO]; sc.frame_set(Q)
esc = [o for o in col.all_objects if o.type == "MESH" and not o.hide_get() and o.name != f"{CARRO}_Volante"]
for o in esc: o.hide_set(True)
def P(b): return G.matrix_world @ G.pose.bones[b].head
cam = bpy.data.objects["FM_cam"]; cam.data.lens = 40
area = next(a for w in bpy.context.window_manager.windows for a in w.screen.areas if a.type == "VIEW_3D"); win = bpy.context.window_manager.windows[0]
sp = area.spaces.active; sp.overlay.show_overlays = False; reg = next(r for r in area.regions if r.type == "WINDOW"); sc.camera = cam; sp.region_3d.view_perspective = "CAMERA"
m = (P("LeftHand") + P("RightHand")) / 2
for tag, d in (("frente", Vector((0, -0.75, 0.12))), ("esq", Vector((0.45, -0.35, 0.05)))):
    cam.location = m + d; cam.rotation_euler = (m - cam.location).to_track_quat("-Z", "Y").to_euler()
    with bpy.context.temp_override(window=win, area=area, region=reg): bpy.ops.render.opengl(view_context=True)
    bpy.data.images["Render Result"].save_render(os.path.join(SAIDA, f"pegada_{ACAO}_q{Q}_{tag}.png"))
for o in esc: o.hide_set(False)
for t in G.animation_data.nla_tracks: t.mute = False
sp.overlay.show_overlays = True; sp.region_3d.view_perspective = "PERSP"
print("ok")
