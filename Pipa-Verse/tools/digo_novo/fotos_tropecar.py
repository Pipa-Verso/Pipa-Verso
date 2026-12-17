# Fotos de cada fase do digo_tropecar (render OpenGL do viewport, câmera seguindo o quadril). Saída: fotos/tropecar/
import bpy, sys, importlib, os, math
sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/digo_novo")
import foto_lib; importlib.reload(foto_lib)
from mathutils import Vector
foto_lib.PASTA = r"D:/Pipa Verse/Pipa-Verse/tools/digo_novo/fotos/tropecar/"
os.makedirs(foto_lib.PASTA, exist_ok=True)
R = bpy.data.objects["Digo_novo_rig"]; M = bpy.data.objects["Digo_novo_malha"]
for o in bpy.context.view_layer.objects: o.hide_set(o.name not in (R.name, M.name))
R.animation_data.action = bpy.data.actions[globals().get("ACAO", "digo_tropecar")]
sc = bpy.context.scene
QS = globals().get("QS", (1, 15, 27, 30, 36, 42, 48, 55, 58, 66, 76, 82, 86, 90, 96, 100, 110, 118, 128, 135))
VISTAS = globals().get("VISTAS", (("lado", 90, 2.9, 8), ("frente", -35, 2.9, 12)))
PERTO = globals().get("PERTO", True)


def quadril():
    bpy.context.view_layer.update(); return R.matrix_world @ R.pose.bones["Hips"].head


for q in QS:
    sc.frame_set(q); h = quadril()
    for nome, yaw, dist, pit in VISTAS:
        foto_lib.render(f"q{q:03d}_{nome}", (h.x, h.y, 0.55), dist, yaw, pit, res=(900, 700))
if PERTO:
    def osso(n): return R.matrix_world @ R.pose.bones[n].head
    for q, alvo, nome, yaw, dist, pit in (
            (55, "LeftHand", "maos_impacto", -10, 0.9, 25), (62, "LeftHand", "maos_chao", 40, 0.8, 20), (62, "RightHand", "mao_dir_chao", -40, 0.8, 20),
            (66, "LeftLeg", "joelho_esq_chao", 70, 0.8, 10), (66, "LeftToeBase", "pe_esq_dedos", 110, 0.6, 15), (66, "RightToeBase", "pe_dir_atras", -110, 0.8, 15),
            (27, "RightToeBase", "engancha_pe_dir", 80, 0.8, 10), (84, "RightUpLeg", "levantando_q84", 70, 1.4, 10), (88, "RightUpLeg", "levantando_q88", 70, 1.4, 10),
            (14, "LeftHand", "segurando_pipa", -30, 0.9, 10)):
        sc.frame_set(q); p = osso(alvo)
        foto_lib.render(f"perto_{nome}_q{q:03d}", (p.x, p.y, p.z), dist, yaw, pit, res=(900, 700))
sc.frame_set(1)
