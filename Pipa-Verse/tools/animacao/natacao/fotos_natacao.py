# Fotos de uma ação de natação em várias fases (lado, frente, 3/4), com o plano de água de referência: tools/animacao/fotos/nat_<acao>_<vista>_<q>.png + folha
import bpy, os
from mathutils import Vector
ACAO = globals().get("ACAO", "boiar"); QUADROS = globals().get("QUADROS", [0, 6, 11, 17, 22, 28, 33, 39])
VISTAS = globals().get("VISTAS", ["lado", "frente", "tres_quartos"]); RX, RY = globals().get("RX", 420), globals().get("RY", 480)
PASTA = r"D:\Pipa Verse\Pipa-Verse\tools\animacao\fotos"; os.makedirs(PASTA, exist_ok=True)
sc = bpy.context.scene; G = bpy.data.objects["Genies"]; G.animation_data.action = bpy.data.actions[ACAO]
w = bpy.context.window_manager.windows[0]; area = [a for a in w.screen.areas if a.type == 'VIEW_3D'][0]
sp = area.spaces.active; rv = sp.region_3d
sp.overlay.show_overlays = False; sp.shading.type = 'SOLID'; sp.shading.color_type = 'MATERIAL'; sp.shading.show_backface_culling = False
sc.frame_set(0); bpy.context.view_layer.update()
F = (G.matrix_world @ G.pose.bones["LeftToeBase"].head - G.matrix_world @ G.pose.bones["LeftFoot"].head); F.z = 0; F.normalize()
Lx = Vector((0, 0, 1)).cross(F).normalized()
from PIL import Image
for vista in VISTAS:
    ims = []
    for fr in QUADROS:
        sc.frame_set(fr); bpy.context.view_layer.update()
        hp = G.matrix_world @ G.pose.bones["Hips"].head
        rv.view_location = hp + Vector((0, 0, -0.05)); rv.view_distance = globals().get("DIST", 3.4); rv.view_perspective = 'PERSP'
        d = {"lado": Lx * 1.0 + Vector((0, 0, 0.12)), "frente": F * 1.0 + Vector((0, 0, 0.15)), "tres_quartos": (F + Lx) * 0.7 + Vector((0, 0, 0.35)), "cima": Lx * 0.35 + Vector((0, 0, 1.0)), "baixo_lado": Lx * 1.0 - Vector((0, 0, 0.35))}[vista]
        rv.view_rotation = d.normalized().to_track_quat('Z', 'Y')
        sc.render.resolution_x, sc.render.resolution_y = RX, RY
        c = os.path.join(PASTA, f"nat_{ACAO}_{vista}_{fr:03d}.png")
        with bpy.context.temp_override(window=w, area=area): bpy.ops.render.opengl(view_context=True)
        bpy.data.images["Render Result"].save_render(c); ims.append(Image.open(c).convert("RGB"))
    folha = Image.new("RGB", (RX * len(ims), RY), "white")
    for i, im in enumerate(ims): folha.paste(im, (RX * i, 0))
    folha.save(os.path.join(PASTA, f"folha_{ACAO}_{vista}.png"))
sp.overlay.show_overlays = True; sc.frame_set(0)
print("folhas", VISTAS)
