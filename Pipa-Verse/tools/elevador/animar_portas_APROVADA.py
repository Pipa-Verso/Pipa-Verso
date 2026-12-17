# Animação das portas do elevador do Eduardo (09/10/2026): abrir e fechar, nas duas cabines (térreo e topo).
# As folhas do modelo vêm ABERTAS (bordas internas a ±0,68 do eixo); fechadas, as duas se encontram no meio: cada uma corre
# 0,68 m no X local do conjunto do elevador. Tempo de elevador de verdade: abre em 2,0 s, fica aberta 2,0 s, fecha em 2,5 s
# (fechar é mais lento), com aceleração e frenagem suaves (Bézier com tangentes planas nas pontas = sem tranco).
import bpy, re
from mathutils import Vector

FPS = 24
CURSO = 0.68
T_FECHADA0, T_ABRE, T_ABERTA, T_FECHA, T_FIM = 0.5, 2.0, 2.0, 2.5, 1.0     # segundos
cena = bpy.context.scene
cena.render.fps = FPS
f0 = 1
f_ab0 = f0 + round(T_FECHADA0 * FPS)            # começa a abrir
f_ab1 = f_ab0 + round(T_ABRE * FPS)             # aberta
f_fe0 = f_ab1 + round(T_ABERTA * FPS)           # começa a fechar
f_fe1 = f_fe0 + round(T_FECHA * FPS)            # fechada
f_fim = f_fe1 + round(T_FIM * FPS)
cena.frame_start, cena.frame_end = f0, f_fim

def lado(o):
    """+1 se a folha está do lado +X do conjunto (abre para +X), −1 se do lado −X (pelo centro da malha)."""
    g = o.parent; Mi = g.matrix_world.inverted()
    c = sum(((Mi @ (o.matrix_world @ Vector(v))) for v in o.bound_box), Vector()) / 8
    return 1.0 if c.x > 0 else -1.0

feitas = []
for o in bpy.data.objects:
    if not (re.match(r"^T\d+_Elevador_(Terreo|Topo)_Door_(left|right)$", o.name)): continue   # todas as torres
    o.animation_data_clear()
    if "x_aberta" not in o: o["x_aberta"] = o.location.x          # posição do arquivo dele = aberta
    xa = o["x_aberta"]; s = lado(o); xf = xa - s * CURSO
    o["abre_para"] = s; o["curso"] = CURSO
    for f, x in ((f0, xf), (f_ab0, xf), (f_ab1, xa), (f_fe0, xa), (f_fe1, xf), (f_fim, xf)):
        o.location.x = x; o.keyframe_insert("location", index=0, frame=f)
    act = o.animation_data.action
    fcs = act.fcurves if hasattr(act, "fcurves") else [fc for lay in act.layers for st in lay.strips for cb in st.channelbags for fc in cb.fcurves]
    for fc in fcs:
        for k in fc.keyframe_points:
            k.interpolation = 'BEZIER'; k.handle_left_type = k.handle_right_type = 'AUTO_CLAMPED'   # tangente plana nas paradas
    feitas.append((o.name, round(xa, 3), round(xf, 3), s))
cena.frame_set(f0)
print("portas animadas:", feitas)
print(f"quadros: fechada até {f_ab0}, abre {f_ab0}→{f_ab1}, aberta até {f_fe0}, fecha {f_fe0}→{f_fe1}, fim {f_fim} ({FPS} fps)")
