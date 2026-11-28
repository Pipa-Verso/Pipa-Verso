# Fotos da escalar_laje em vários quadros (lado e trás), juntas numa folha: tools/animacao/fotos/folha_<vista>.png
import bpy, os
from mathutils import Vector
QUADROS = globals().get("QUADROS", [0, 8, 14, 20, 24, 28, 34, 40, 50, 60, 66, 72, 78, 84, 90, 96, 102, 108, 114, 124])
VISTAS = globals().get("VISTAS", ["lado", "tras"])
PASTA = r"D:\Pipa Verse\Pipa-Verse\tools\animacao\fotos"; os.makedirs(PASTA, exist_ok=True)
sc = bpy.context.scene; G = bpy.data.objects["Genies"]
w = bpy.context.window_manager.windows[0]; area = [a for a in w.screen.areas if a.type == 'VIEW_3D'][0]
sp = area.spaces.active; rv = sp.region_3d
sp.overlay.show_overlays = False; sp.shading.type = 'SOLID'
O = G.matrix_world.translation.copy(); O.z = 0
F = (G.matrix_world @ G.pose.bones["LeftToeBase"].head - G.matrix_world @ G.pose.bones["LeftFoot"].head); F.z = 0; F.normalize()
Lx = Vector((0, 0, 1)).cross(F).normalized()
arqs = {}
for vista in VISTAS:
    arqs[vista] = []
    for fr in QUADROS:
        sc.frame_set(fr); bpy.context.view_layer.update()
        hp = G.matrix_world @ G.pose.bones["Hips"].head
        rv.view_location = hp + Vector((0, 0, 0.1)); rv.view_distance = 3.2; rv.view_perspective = 'PERSP'
        d = (Lx * 1.0 - F * 0.15 + Vector((0, 0, 0.12))) if vista == "lado" else (-F * 1.0 + Lx * 0.35 + Vector((0, 0, 0.25)))
        rv.view_rotation = d.normalized().to_track_quat('Z', 'Y')
        sc.render.resolution_x, sc.render.resolution_y = 520, 560
        caminho = os.path.join(PASTA, f"{vista}_{fr:03d}.png")
        with bpy.context.temp_override(window=w, area=area):
            bpy.ops.render.opengl(view_context=True)
        bpy.data.images["Render Result"].save_render(caminho); arqs[vista].append(caminho)
sp.overlay.show_overlays = True
print({v: len(a) for v, a in arqs.items()})
