ALVO=(1.6,1.8,1.0)
DIST=3.2
ANG=0
ELEV=18
ARQ="casa_quarto_frente.png"
ESCONDER=("Teto","Parede_Frente","Luminaria_Teto","Lampada_Teto","Fio_Teto","Garagem_Teto","Garagem_Parede_Frente","Garagem_Luminaria","Garagem_Lampada")
# Aponta o viewport do Blender (na tela) para um quarto e salva uma foto do viewport.
# Variáveis no topo trocadas por quem chama (QUARTO, ALVO, DIST, ANG, ELEV, ARQ).
import bpy, math, os
from mathutils import Vector, Euler

QUARTO = globals().get("QUARTO", "Quarto_Crianca")
ALVO = Vector(globals().get("ALVO", (1.6, 1.8, 0.9)))
DIST = globals().get("DIST", 6.0)
ANG = globals().get("ANG", -30.0)      # giro em volta do Z (graus)
ELEV = globals().get("ELEV", 55.0)     # inclinação (0 = horizontal, 90 = de cima)
ARQ = globals().get("ARQ", "ver.png")
ESCONDER = tuple(globals().get("ESCONDER", ("Teto", "Parede_Frente", "Luminaria_Teto", "Lampada_Teto", "Fio_Teto", "Garagem_Teto", "Garagem_Parede_Frente", "Garagem_Luminaria", "Garagem_Lampada")))

for nome in ("Quarto_Crianca", "Garagem", "Bau_Casa"):
    for o in bpy.data.collections[nome].all_objects:
        if any(o.name.startswith(e) for e in ESCONDER):
            o.hide_set(True)
        else:
            o.hide_set(False)

for w in bpy.context.window_manager.windows:
    for a in w.screen.areas:
        if a.type != "VIEW_3D":
            continue
        s = a.spaces.active
        s.shading.type = "MATERIAL"
        s.overlay.show_overlays = False
        r = s.region_3d
        r.view_perspective = "PERSP"
        r.view_location = ALVO
        r.view_distance = DIST
        r.view_rotation = Euler((math.radians(90 - ELEV), 0, math.radians(ANG)), "XYZ").to_quaternion()
        with bpy.context.temp_override(window=w, area=a, region=[g for g in a.regions if g.type == "WINDOW"][0]):
            bpy.context.scene.render.resolution_x = 1400
            bpy.context.scene.render.resolution_y = 900
            bpy.ops.render.opengl(view_context=True)
            caminho = os.path.join(r"D:\Pipa Verse\Pipa-Verse\tools\historia\fotos", ARQ)
            bpy.data.images["Render Result"].save_render(caminho)
            print("foto", caminho)
        break
