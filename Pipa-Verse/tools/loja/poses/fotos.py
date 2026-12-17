# 4 fotos da pose (frente, perfil, 3/4, zoom nas mãos) pelo viewport (opengl view_context=True) — 20/10/2026
import bpy, math, os
from mathutils import Vector
AQUI = "D:/Pipa Verse/Pipa-Verse/tools/loja/poses/fotos"
SUF = globals().get("SUF", "")
G = bpy.data.objects["Genies"]; sc = bpy.context.scene
FR = globals().get("FR", 0); sc.frame_set(FR)
O = G.matrix_world.translation.copy(); O.z = 0
Fw = Vector((0, -1, 0)); Lw = Vector((1, 0, 0)); U = Vector((0, 0, 1))
def P(b): return G.matrix_world @ G.pose.bones[b].head
mao = (P("LeftHand") + P("RightHand")) / 2
VISTAS = globals().get("VISTAS", [
    ("frente", O + U * 0.95, Fw, 3.0, 0.08),
    ("perfil", O + U * 0.95 + Fw * 0.15, -Lw, 3.0, 0.05),
    ("tres_quartos", O + U * 0.95 + Fw * 0.1, (Fw * 0.75 + Lw * 0.65).normalized(), 3.0, 0.22),
    ("zoom_maos", P("LeftHand") + Fw * 0.05, (Fw * 0.55 + Lw * 0.85).normalized(), 0.75, 0.25),
    ("zoom_mao_dir", P("RightHand") + Fw * 0.05, (Fw * 0.55 - Lw * 0.85).normalized(), 0.75, 0.25),
])
sc.render.resolution_x = 1000; sc.render.resolution_y = 1250; sc.render.resolution_percentage = 100
win = bpy.context.window_manager.windows[0]
area = max((a for a in win.screen.areas if a.type == 'VIEW_3D'), key=lambda a: a.width * a.height)
sp = area.spaces.active; r3 = sp.region_3d; reg = next(r for r in area.regions if r.type == 'WINDOW')
sp.shading.type = 'MATERIAL'; sp.overlay.show_overlays = False; r3.view_perspective = 'PERSP'; sp.lens = 50
feitos = []
for nome, alvo, dirc, dist, alto in VISTAS:
    d = (dirc + U * alto).normalized()
    r3.view_location = alvo; r3.view_distance = dist; r3.view_rotation = (-d).to_track_quat('-Z', 'Y')
    with bpy.context.temp_override(window=win, area=area, region=reg):
        bpy.ops.render.opengl(write_still=False, view_context=True)
    img = bpy.data.images["Render Result"]; arq = os.path.join(AQUI, f"{nome}{SUF}.png")
    img.save_render(arq); feitos.append(arq)
sp.overlay.show_overlays = True
print("\n".join(feitos))
