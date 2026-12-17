ALVO=(-33.0,55.0,1.6)
DIST=4.5
ANG=160
ELEV=8
ARQ="fachada_tijolo_leste.png"
# foto do viewport (na tela) olhando a fachada da G131 da rua; variáveis ALVO/DIST/ANG/ELEV/ARQ trocadas por quem chama
import bpy, math, os
from mathutils import Vector, Euler
ALVO = Vector(globals().get("ALVO", (-36.3, 55.0, 1.6)))
DIST = globals().get("DIST", 13.0); ANG = globals().get("ANG", 180.0); ELEV = globals().get("ELEV", 8.0); ARQ = globals().get("ARQ", "fachada_g131.png")
for w in bpy.context.window_manager.windows:
    for a in w.screen.areas:
        if a.type != "VIEW_3D": continue
        s = a.spaces.active; s.shading.type = "MATERIAL"; s.overlay.show_overlays = False
        r = s.region_3d; r.view_perspective = "PERSP"; r.view_location = ALVO; r.view_distance = DIST
        r.view_rotation = Euler((math.radians(90 - ELEV), 0, math.radians(ANG)), "XYZ").to_quaternion()
        with bpy.context.temp_override(window=w, area=a, region=[g for g in a.regions if g.type == "WINDOW"][0]):
            bpy.context.scene.render.resolution_x = 1400; bpy.context.scene.render.resolution_y = 900
            bpy.ops.render.opengl(view_context=True)
            p = os.path.join(r"D:\Pipa Verse\Pipa-Verse\tools\historia\fotos", ARQ)
            bpy.data.images["Render Result"].save_render(p); print("foto", p)
        break
