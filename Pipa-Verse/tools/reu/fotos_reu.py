# 2B-reu: fotos de conferência (corpo inteiro e zoom das juntas), câmera relativa ao corpo
import bpy, os
exec(open("D:/Pipa Verse/Pipa-Verse/tools/reu/vista_reu.py", encoding="utf-8").read())
from mathutils import Vector
G = bpy.data.objects["Genies"]
def _P(b): return G.matrix_world @ G.pose.bones[b].head
F_ = Vector((0, -1, 0)); L_ = Vector((1, 0, 0)); U_ = Vector((0, 0, 1))
VISTAS = {"frente": F_ + U_ * 0.15, "lado_d": -L_ + U_ * 0.1, "lado_e": L_ + U_ * 0.1, "tres_quartos": F_ - L_ * 0.8 + U_ * 0.35,
          "tras": -F_ + U_ * 0.2, "cima": U_ + F_ * 0.3}
def overlays(on):
    for a in bpy.context.screen.areas:
        if a.type == 'VIEW_3D': a.spaces[0].overlay.show_overlays = on
def fotos_corpo(quadros, pasta, vistas=("frente", "lado_d", "tres_quartos"), dist=2.6, w=700, h=700, alvo_z=0.85):
    os.makedirs(pasta, exist_ok=True); overlays(False); sc = bpy.context.scene; out = []
    for q in quadros:
        sc.frame_set(q)
        c = _P("Hips"); c.z = alvo_z
        for v in vistas:
            vista(c, VISTAS[v], dist); out.append(foto(os.path.join(pasta, f"q{q:03d}_{v}.png"), w, h))
    overlays(True); return out
JUNTAS = {"tornozelo_e": "LeftFoot", "tornozelo_d": "RightFoot", "joelho_e": "LeftLeg", "joelho_d": "RightLeg",
          "punho_e": "LeftHand", "punho_d": "RightHand", "cotovelo_e": "LeftForeArm", "cotovelo_d": "RightForeArm", "pescoco": "Neck",
          "mao_e": "LeftHandMiddle1", "mao_d": "RightHandMiddle1", "ombro_d": "RightArm", "ombro_e": "LeftArm"}
def fotos_juntas(quadros, pasta, juntas=None, dist=0.35, w=500, h=500, vistas=("frente", "lado_d")):
    os.makedirs(pasta, exist_ok=True); overlays(False); sc = bpy.context.scene; out = []
    for q in quadros:
        sc.frame_set(q)
        for nome, osso in (juntas or JUNTAS).items():
            c = _P(osso)
            for v in vistas:
                dv = VISTAS[v]
                if nome.endswith("_e") and v == "lado_d": dv = VISTAS["lado_e"]
                vista(c, dv, dist); out.append(foto(os.path.join(pasta, f"q{q:03d}_{nome}_{v}.png"), w, h))
    overlays(True); return out
