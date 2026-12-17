# 11/11/2026 — poses de teste da mão nova (aberta, fechada, segurando o carretel), só para medir e fotografar.
# O esqueleto *Bind é plano (dedos filhos da mão): a curva é composta à mão, junta por junta, em volta do eixo de dobra
# (perpendicular ao dedo e à normal do dorso). Para medir, a mão esquerda do esqueleto vai T para dentro da pele
# (mesma relação do corpo Base) e volta no fim.
import bpy, numpy as np
from mathutils import Matrix, Vector

ESQ = 'Esq_Digo_genies'
T = Vector((0.0426, -0.0046, 0.0087))
POSES = {   # graus por junta (1 = base do dedo, 2 = meio, 3 = ponta); polegar à parte
    'aberta': dict(dedo=(0, 0, 0), pol=(0, 0, 0)),
    'fechada': dict(dedo=(80, 95, 60), pol=(25, 35, 40)),
    'carretel': dict(dedo=(45, 55, 35), pol=(15, 25, 25)),
}
LIM = dict(dedo=((0, 90), (0, 110), (0, 90)), pol=((0, 60), (0, 80), (0, 80)))   # MCP/PIP/DIP (Kapandji)


def deslocar(sinal, esq=ESQ):
    arm = bpy.data.objects[esq]
    bpy.context.view_layer.objects.active = arm
    bpy.ops.object.mode_set(mode='EDIT')
    for b in arm.data.edit_bones:
        if b.name.startswith('LeftHand'):
            b.head = b.head + T * sinal; b.tail = b.tail + T * sinal
    bpy.ops.object.mode_set(mode='OBJECT')


def zerar(esq=ESQ):
    for pb in bpy.data.objects[esq].pose.bones: pb.matrix_basis.identity()
    bpy.context.view_layer.update()


def posar(nome, lado='Left', esq=ESQ):
    arm = bpy.data.objects[esq]; zerar(esq)
    c = POSES[nome]
    P = arm.data.bones[lado + 'HandBind'].head_local
    M1 = arm.data.bones[lado + 'HandMiddle1Bind'].head_local
    n = (M1 - P).cross(Vector((0, 1, 0))).normalized()     # normal do dorso (lado E)
    for f in ['Thumb', 'Index', 'Middle', 'Ring', 'Pinky']:
        angs = c['pol'] if f == 'Thumb' else c['dedo']
        J = [arm.data.bones[f'{lado}Hand{f}{i}Bind'].head_local.copy() for i in (1, 2, 3)]
        d = (J[2] - J[0]).normalized()
        k = d.cross(n).normalized()
        if f == 'Thumb':   # polegar dobra em direção ao dedo mínimo, por cima da palma
            k = d.cross((M1 - J[0]).normalized()).normalized()
        Tm = Matrix.Identity(4)
        for i in range(3):
            piv = Tm @ J[i]
            Tm = Matrix.Translation(piv) @ Matrix.Rotation(-np.radians(angs[i]), 4, k) @ Matrix.Translation(-piv) @ Tm
            pb = arm.pose.bones[f'{lado}Hand{f}{i + 1}Bind']
            pb.matrix = Tm @ arm.data.bones[pb.name].matrix_local
            bpy.context.view_layer.update()
    bpy.context.view_layer.update()


def medir_juntas(lado='Left'):
    """ângulo real de cada junta (entre segmentos consecutivos do dedo), comparado ao limite humano."""
    arm = bpy.data.objects[ESQ]; pb = arm.pose.bones; out = {}; fora = []
    for f in ['Thumb', 'Index', 'Middle', 'Ring', 'Pinky']:
        h = [pb[f'{lado}Hand{f}{i}Bind'].head for i in (1, 2, 3)]
        h0 = [arm.data.bones[f'{lado}Hand{f}{i}Bind'].head_local for i in (1, 2, 3)]
        ponta = h[2] + (h[2] - h[1]); ponta0 = h0[2] + (h0[2] - h0[1])
        base = pb[lado + 'HandBind'].head
        segs = [(base, h[0]), (h[0], h[1]), (h[1], h[2]), (h[2], ponta)]
        segs0 = [(base, h0[0]), (h0[0], h0[1]), (h0[1], h0[2]), (h0[2], ponta0)]
        for i in range(3):
            a = (segs[i + 1][1] - segs[i + 1][0]).normalized(); b = (segs[i][1] - segs[i][0]).normalized()
            a0 = (segs0[i + 1][1] - segs0[i + 1][0]).normalized(); b0 = (segs0[i][1] - segs0[i][0]).normalized()
            ang = np.degrees(a.angle(b)) - np.degrees(a0.angle(b0))
            lo, hi = LIM['pol' if f == 'Thumb' else 'dedo'][i]
            out[f'{f}{i + 1}'] = round(float(ang), 1)
            if ang < lo - 1 or ang > hi + 1: fora.append((f'{f}{i + 1}', round(float(ang), 1)))
    return out, fora
