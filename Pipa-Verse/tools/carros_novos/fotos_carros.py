# Fotos 3/4 frente e 3/4 traseira de cada Veiculo_* (janela 3D em modo Material, pela câmera EP_cam)
import bpy, os, math
from mathutils import Vector
SAIDA = r"D:\Pipa Verse\Pipa-Verse\tools\carros_novos\fotos"
os.makedirs(SAIDA, exist_ok=True)
SO = globals().get("SO")      # lista de nomes (opcional)
ZOOM = globals().get("ZOOM", 1.0)
sc = bpy.context.scene
cam = bpy.data.objects["EP_cam"]; cam.data.lens = 50; cam.data.clip_start = 0.05
sc.camera = cam
area = next(a for w in bpy.context.window_manager.windows for a in w.screen.areas if a.type == "VIEW_3D")
win = next(w for w in bpy.context.window_manager.windows if area in w.screen.areas[:])
sp = area.spaces.active; sp.shading.type = "MATERIAL"; sp.shading.use_scene_world = True
sp.overlay.show_overlays = False; sp.region_3d.view_perspective = "CAMERA"
reg = next(r for r in area.regions if r.type == "WINDOW")
sc.render.resolution_x = 900; sc.render.resolution_y = 600
feitos = []
for raiz in sorted([o for o in bpy.data.objects if o.name.startswith("Veiculo_")], key=lambda o: o.name):
    nome = raiz.name[8:]
    if SO and nome not in SO: continue
    pts = [o.matrix_world @ Vector(c) for o in raiz.children_recursive if o.type == "MESH" for c in o.bound_box]
    mn = Vector((min(p.x for p in pts), min(p.y for p in pts), min(p.z for p in pts)))
    mx = Vector((max(p.x for p in pts), max(p.y for p in pts), max(p.z for p in pts)))
    c = (mn + mx) / 2; L = (mx - mn).length
    for lado, d in (("frente", Vector((0.55, 1.0, 0.35))), ("tras", Vector((-0.55, -1.0, 0.35)))):
        cam.location = c + d.normalized() * L * 1.05 / ZOOM
        alvo = c + Vector((0, (mx.y - c.y) * 0.5 * (1 if lado == "frente" else -1), 0)) if ZOOM > 1 else c
        cam.rotation_euler = (alvo - cam.location).to_track_quat("-Z", "Y").to_euler()
        with bpy.context.temp_override(window=win, area=area, region=reg):
            bpy.ops.render.opengl(view_context=True)
        arq = os.path.join(SAIDA, f"{nome}_{lado}.png")
        bpy.data.images["Render Result"].save_render(arq); feitos.append(arq)
sp.overlay.show_overlays = True; sp.region_3d.view_perspective = "PERSP"
print(len(feitos), "fotos")
