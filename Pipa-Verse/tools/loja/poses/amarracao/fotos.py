# Fotos do viewport (render.opengl com view_context, no VIEW_3D): frente, perfil, 3/4 e zoom nas mãos.
# VISTAS (global, opcional) = lista de nomes; PASTA (global, opcional) = destino.
import bpy, math
from mathutils import Vector, Quaternion, Matrix
sc = bpy.context.scene; G = bpy.data.objects["Genies"]
PASTA = globals().get("PASTA", "D:/Pipa Verse/Pipa-Verse/tools/loja/poses/fotos")
PREF = globals().get("PREF", "amarracao_")
VISTAS = globals().get("VISTAS", ["frente", "perfil", "tres_quartos", "zoom_maos"])
W = G.matrix_world
def P(b): return W @ G.pose.bones[b].head
O = P("Hips"); O.z = 0
F = (P("LeftToeBase") - P("LeftFoot")); F.z = 0; F.normalize()
L = (P("LeftUpLeg") - P("RightUpLeg")); L.z = 0; L.normalize()
U = Vector((0, 0, 1))
MANTER = {"Genies", "Default", "unified-face", "amarracao_feixe", "amarracao_linha_esticada"}
for o in sc.objects:
    if o.type in ('MESH', 'CURVE') and o.name not in MANTER and not o.name.startswith(("Sol", "Luz")):
        o.hide_set(True); o.hide_render = True
area = next(a for w in bpy.context.window_manager.windows for a in w.screen.areas if a.type == 'VIEW_3D')
win = next(w for w in bpy.context.window_manager.windows if area in w.screen.areas[:])
reg = next(r for r in area.regions if r.type == 'WINDOW'); sp = area.spaces.active; r3 = sp.region_3d
sp.shading.type = 'MATERIAL'; sp.overlay.show_overlays = False
sc.render.resolution_x = 1400; sc.render.resolution_y = 1400; sc.render.image_settings.file_format = 'PNG'
mao = (P("LeftHand") + P("RightHand")) * 0.5
def vista(dir_, alvo, dist):
    r3.view_perspective = 'PERSP'; r3.view_location = alvo; r3.view_distance = dist
    d = dir_.normalized()                                  # de onde a câmera olha (do alvo para a câmera)
    z = d; x = U.cross(z).normalized(); y = z.cross(x)
    r3.view_rotation = Matrix((x, y, z)).transposed().to_quaternion()
CFG = {
    "frente": (F, O + U * 0.95, 2.2),
    "perfil": (-L, O + U * 0.95, 2.2),
    "tres_quartos": (F * 0.75 - L * 0.65 + U * 0.25, O + U * 0.95, 2.1),
    "zoom_maos": (F * 0.8 - L * 0.2 + U * 0.55, mao, 0.42),
    "zoom_esq": (F * 0.5 + L * 0.6 + U * 0.5, P("LeftHand") + F * 0.03, 0.22),
    "zoom_esq_baixo": (F * 0.6 - L * 0.2 - U * 0.6, P("LeftHand") + F * 0.03, 0.22),
    "zoom_dir": (F * 0.6 - L * 0.5 + U * 0.4, P("RightHand"), 0.24),
    "costas": (-F, O + U * 0.95, 2.2),
}
for nome in VISTAS:
    d, a, dist = CFG[nome]; vista(d, a, dist)
    sc.render.filepath = PASTA + "/" + PREF + nome + ".png"
    with bpy.context.temp_override(window=win, area=area, region=reg):
        bpy.ops.render.opengl(write_still=True, view_context=True)
    print("foto", nome)
vista(F * 0.75 - L * 0.65 + U * 0.25, O + U * 0.95, 2.1)
