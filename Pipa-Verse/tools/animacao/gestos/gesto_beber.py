# Gesto BEBER (08/10/2026). Ação "gesto_beber" no esqueleto Genies, 180 q (6 s) em LOOP; objeto "Lata" (Objetos dos npcs/
# coca_cola_soda_can.glb) animado quadro a quadro pela mão direita (filho de osso girava errado no Blender), encaixe em
# lata_encaixe.json. Lata proporcional: 12,2 cm num adulto de 1,70 m (aqui ALTURA/1,70).
# Roteiro: segura a lata em pé na altura da cintura (q0–38) → leva à boca (q38–62) → 1º gole, lata inclina e a cabeça vai um
# pouco para trás (q62–84) → afasta 2 cm e respira (q84–92) → 2º gole (q92–112) → baixa (q112–136) → segura (q136–179).
# Pegada: dedos envolvem a lata (cada dedo dobra até encostar no cilindro), polegar do outro lado. Corpo vivo (troca de peso com
# pés plantados por IK, respiração). Boca medida na malha do rosto (repouso) e levada pelo osso da cabeça.
# Calcula com a ação desligada e grava no fim. Lição do celular: o filtro de dedos NÃO pode pegar o osso da mão.
import bpy, math, json
from mathutils import Vector, Quaternion, Matrix

N = 180
arm = bpy.data.objects['Genies']; sc = bpy.context.scene; P = arm.pose.bones
lata = bpy.data.objects['Lata']; corpo = bpy.data.objects['Default']; rosto_m = bpy.data.objects['unified-face']


def ss(x):
    x = max(0.0, min(1.0, x)); return x * x * (3 - 2 * x)


def girar_para(pb, novo):
    m = pb.matrix.copy(); atual = (m.to_3x3() @ Vector((0, 1, 0))).normalized()
    q = atual.rotation_difference(novo.normalized())
    r = (q.to_matrix() @ m.to_3x3().normalized()).to_4x4(); r.translation = m.translation; pb.matrix = r
    bpy.context.view_layer.update()


def girar_seg(pb, filho, novo):
    m = pb.matrix.copy(); atual = (P[filho].head - pb.head).normalized()
    q = atual.rotation_difference(novo.normalized())
    r = (q.to_matrix() @ m.to_3x3().normalized()).to_4x4(); r.translation = m.translation; pb.matrix = r
    bpy.context.view_layer.update()


def girar_em(pb, eixo, ang):
    m = pb.matrix.copy(); q = Quaternion(eixo.normalized(), ang)
    r = (q.to_matrix() @ m.to_3x3().normalized()).to_4x4(); r.translation = m.translation; pb.matrix = r
    bpy.context.view_layer.update()


def ref():
    up = (P['Neck'].head - P['Hips'].head).normalized()
    right = (P['RightUpLeg'].head - P['LeftUpLeg'].head); right = (right - up * right.dot(up)).normalized()
    fwd = up.cross(right).normalized()
    if (P['RightToeBase'].head - P['RightFoot'].head).dot(fwd) < 0: fwd = -fwd
    return up, right, fwd


def zerar():
    for pb in P:
        pb.rotation_mode = 'QUATERNION'; pb.location = (0, 0, 0); pb.rotation_quaternion = (1, 0, 0, 0); pb.scale = (1, 1, 1)
    bpy.context.view_layer.update()


def eh_dedo(nome, lado):
    n = len(lado + 'Hand')
    return len(nome) > n and nome.startswith(lado + 'Hand') and nome[n] in 'IMRPT' and not nome.endswith('Bind')


def ponta(d, lado='Right'):
    pb = P[f'{lado}Hand{d}3']; L = 0.8 * (pb.head - P[f'{lado}Hand{d}2'].head).length
    return pb.head + pb.matrix.to_3x3().col[1].normalized() * L


def mao_ref():
    eixo = (P['RightHandMiddle1'].head - P['RightHand'].head).normalized()
    larg = P['RightHandIndex1'].head - P['RightHandPinky1'].head
    palma = (-eixo.cross(larg)).normalized()
    larg = (larg - eixo * larg.dot(eixo) - palma * larg.dot(palma)).normalized()
    return eixo, palma, larg


if arm.animation_data is None: arm.animation_data_create()
arm.animation_data.action = None
lata.parent = None
for nome in ('Celular',):
    if nome in bpy.data.objects:
        for o in [bpy.data.objects[nome]] + list(bpy.data.objects[nome].children_recursive): o.hide_set(True); o.hide_render = True
for o in [lata] + list(lata.children_recursive): o.hide_set(False); o.hide_render = False
if lata.animation_data: lata.animation_data_clear()
zerar()
up0, right0, fwd0 = ref()
PE0 = {l: P[l + 'Foot'].matrix.copy() for l in ('Right', 'Left')}
PERNA = {l: ((P[l + 'Leg'].head - P[l + 'UpLeg'].head).length, (P[l + 'Foot'].head - P[l + 'Leg'].head).length) for l in ('Right', 'Left')}
TORN0 = {l: math.degrees((P[l + 'Foot'].head - P[l + 'Leg'].head).angle(P[l + 'Foot'].tail - P[l + 'Foot'].head)) for l in ('Right', 'Left')}
ALTURA = (P['Head'].tail - P['RightToeBase'].head).z + 0.02
ESC = ALTURA / 1.70
H, R = 0.122 * ESC, 0.033 * ESC                                  # lata 350 ml: 12,2 × 6,6 cm num adulto
lata.scale = (H / 4.021,) * 3; lata.rotation_mode = 'QUATERNION'; bpy.context.view_layer.update()
print(f"altura do esqueleto {ALTURA:.2f} m → lata {H*100:.1f} cm aqui")

# ---------------------------------------------------------------- boca (na malha, no repouso) no espaço do osso Head
dg = bpy.context.evaluated_depsgraph_get(); ev = rosto_m.evaluated_get(dg); me = ev.to_mesh()
Ainv = arm.matrix_world.inverted(); Mc = Ainv @ rosto_m.matrix_world
cab = P['Head'].head
vs = [Mc @ v.co for v in me.vertices]
rosto = [v for v in vs if (v - cab).dot(up0) > -0.04 and abs((v - cab).dot(right0)) < 0.02 and (v - cab).dot(fwd0) > 0]
frente = max(rosto, key=lambda v: (v - cab).dot(fwd0))                      # ponta do nariz
queixo = min((v for v in rosto if (v - cab).dot(fwd0) > (frente - cab).dot(fwd0) - 0.035), key=lambda v: (v - cab).dot(up0))
ev.to_mesh_clear()
boca = queixo.lerp(frente, 0.42)
boca = boca - right0 * (boca - cab).dot(right0)                             # no meio do rosto
BOCA_H = P['Head'].matrix.inverted() @ boca
print(f"boca: {(boca - cab).dot(up0)*100:.1f} cm acima e {(boca - cab).dot(fwd0)*100:.1f} cm à frente do osso da cabeça")

# ---------------------------------------------------------------- pegada (no repouso) — medida na PELE (malha), dedo em dobradiça
# (v1 reprovada 09/10: eixo de dobra calculado por articulação entortava os dedos; toque medido no osso deixava a pele atravessar)
eixo, palma, larg = mao_ref(); W = P['RightHand'].head.copy()
Zl = larg
idx_g = {vg.index: vg.name for vg in corpo.vertex_groups}
SEG = {}
for v in corpo.data.vertices:
    for e in v.groups:
        n = idx_g.get(e.group, '')
        if e.weight > 0.4 and n.startswith('RightHand') and n.endswith('Bind'): SEG.setdefault(n, []).append(v.index)
TODOS = sorted({i for l in SEG.values() for i in l})


def pele():
    bpy.context.view_layer.update()
    dg_ = bpy.context.evaluated_depsgraph_get(); ev_ = corpo.evaluated_get(dg_); me_ = ev_.to_mesh()
    Mc_ = arm.matrix_world.inverted() @ corpo.matrix_world
    out = {i: Mc_ @ me_.vertices[i].co for i in TODOS}
    ev_.to_mesh_clear(); return out


centro = None


def sdist(p):
    v = p - centro; h = v.dot(Zl)
    if abs(h) > H / 2: return 1.0                                   # além das pontas da lata: não conta
    return (v - Zl * h).length - R


def radial(p):
    v = p - centro; return (v - Zl * v.dot(Zl)).length - R


def seg_min(pts, nome):
    return min((sdist(pts[i]) for i in SEG.get(nome, [])), default=1.0)


# lata: eixo atravessando a palma na altura das juntas da base, indicador ~1,2 cm abaixo da tampa
c0 = W + eixo * ((P['RightHandMiddle1'].head - W).dot(eixo) * 0.80)
c0 = c0 + Zl * ((P['RightHandIndex1'].head - c0).dot(Zl) - (H / 2 - 0.030))
# desce a lata até a pele da palma encostar (primeiro toque)
pts = pele()
for i_ in range(120):
    centro = c0 + palma * (R + 0.06 - i_ * 0.0005)
    if min(seg_min(pts, 'RightHandBind'), *(seg_min(pts, f'RightHand{d}1Bind') for d in ('Index', 'Middle', 'Ring', 'Pinky'))) <= 0.0005: break
print(f"lata encostou na palma a {(centro - c0).dot(palma)*100:.1f} cm do punho (R {R*100:.1f})")

DEDOS = ('Index', 'Middle', 'Ring', 'Pinky')
DOBRADICA = {d: (P[f'RightHand{d}2'].head - P[f'RightHand{d}1'].head).normalized().cross(palma).normalized() for d in DEDOS}
LIM = (85.0, 100.0, 75.0)


def por_dedo(d, a1, a2, a3, eixo_d=None):
    ax = eixo_d or DOBRADICA[d]
    for k in (1, 2, 3):
        pb = P[f'RightHand{d}{k}']; pb.rotation_quaternion = (1, 0, 0, 0); pb.location = (0, 0, 0); pb.scale = (1, 1, 1)
    bpy.context.view_layer.update()
    for k, a in zip((1, 2, 3), (a1, a2, a3)):
        if abs(a) > 1e-6: girar_em(P[f'RightHand{d}{k}'], ax, math.radians(a))


def fechar(d, eixo_d=None, lim=LIM):
    """fecha em 3 etapas até a pele de cada falange encostar (≤0,5 mm), como a mão real envolve um cilindro."""
    a = [0.0, 0.0, 0.0]; passo = 2.0
    for etapa in (0, 1, 2):
        juntas = (0, 1, 2) if etapa == 0 else ((1, 2) if etapa == 1 else (2,))
        while True:
            prox = list(a)
            for j in juntas: prox[j] = min(lim[j], a[j] + passo * (0.66 if (j == 2 and etapa < 2) else 1.0))
            if prox == a: break
            por_dedo(d, *prox, eixo_d=eixo_d); pts = pele()
            m = [seg_min(pts, f'RightHand{d}{k}Bind') for k in (1, 2, 3)]
            if min(m[j] for j in range(etapa, 3)) <= 0.0005:
                if min(m) < -0.0015: por_dedo(d, *a, eixo_d=eixo_d)        # passou do ponto: fica no passo anterior
                else: a = prox
                break
            a = prox
    por_dedo(d, *a, eixo_d=eixo_d)
    return a


ANG = {}
for d in DEDOS: ANG[d] = fechar(d)
# polegar: oposição (gira a base em volta do eixo da mão para o lado oposto aos dedos) + dobradiça própria até encostar
q_pol = {k: (1, 0, 0, 0) for k in (1, 2, 3)}
# polegar (v3, 09/10 — v2 reprovada: dobra de ~80° nas duas juntas + base girada em volta do eixo da mão = polegar torto em gancho).
# Polegar de quem segura lata: quase reto, DEITADO atrás da lata, juntas pouco dobradas, polpa encostada.
# 1) base do polegar só APONTA (giro mínimo, sem torcer) para um ponto de apoio atrás da lata; 2) dobra pequena no eixo do próprio
# osso (MCP ≤ 30°, IP ≤ 35°) até a polpa encostar na pele; 3) nota: atrás dos dedos, falange do meio rente, menos dobra.
def pol_zero():
    for k in (1, 2, 3):
        pb = P[f'RightHandThumb{k}']; pb.rotation_quaternion = (1, 0, 0, 0); pb.location = (0, 0, 0); pb.scale = (1, 1, 1)
    bpy.context.view_layer.update()


pol_zero()
HINGE_T = {k: P[f'RightHandThumb{k}'].matrix.to_3x3().normalized().col[0].copy() for k in (2, 3)}   # eixo X do osso (repouso)
melhor_p = None
for th in range(110, 211, 10):                   # ângulo em volta da lata a partir do lado da palma (180 = oposto)
    for hh in (-0.010, 0.0, 0.010, 0.020, 0.030):
        lado = Quaternion(Zl, math.radians(th)) @ (-palma)
        alvo = centro + Zl * ((P['RightHandIndex1'].head - centro).dot(Zl) - 0.01 + hh) + lado * (R + 0.008)
        pol_zero()
        t2 = P['RightHandThumb2'].head.copy(); dir0 = (ponta('Thumb') - t2).normalized()
        q = dir0.rotation_difference((alvo - t2).normalized())
        if math.degrees(q.angle) > 75: continue                                   # a base do polegar não gira tanto
        girar_em(P['RightHandThumb1'], q.axis, q.angle)
        # rotação de referência dos ossos 2/3 depois da mira (a dobra é aplicada a partir daqui)
        for sinal in (1.0, -1.0):
            a2 = a3 = 0.0; toque = False
            while a2 <= 30 and a3 <= 35:
                for k, ang in ((2, a2), (3, a3)):
                    P[f'RightHandThumb{k}'].rotation_quaternion = (1, 0, 0, 0)
                bpy.context.view_layer.update()
                ax2 = P['RightHandThumb2'].matrix.to_3x3().normalized().col[0]
                if a2: girar_em(P['RightHandThumb2'], ax2, math.radians(a2 * sinal))
                ax3 = P['RightHandThumb3'].matrix.to_3x3().normalized().col[0]
                if a3: girar_em(P['RightHandThumb3'], ax3, math.radians(a3 * sinal))
                pts = pele(); m = [seg_min(pts, f'RightHandThumb{k}Bind') for k in (1, 2, 3)]
                if min(m) <= 0.0005: toque = True; break
                a2 += 2.0; a3 += 2.4
            if not toque or min(m) < -0.0015: continue
            # a última junta continua curvando até a ponta acompanhar a lata (sem ficar espetada para fora), máx 45°
            def gap3(pp): return sum(max(0.0, radial(pp[i_])) for i_ in SEG['RightHandThumb3Bind']) / max(1, len(SEG['RightHandThumb3Bind']))
            g_ant = gap3(pts)
            while a3 < 45:
                a3n = a3 + 2.0
                P['RightHandThumb3'].rotation_quaternion = (1, 0, 0, 0); bpy.context.view_layer.update()
                girar_em(P['RightHandThumb3'], P['RightHandThumb3'].matrix.to_3x3().normalized().col[0], math.radians(a3n * sinal))
                pts_n = pele(); m_n = [seg_min(pts_n, f'RightHandThumb{k}Bind') for k in (1, 2, 3)]
                if min(m_n) < -0.0010 or gap3(pts_n) >= g_ant - 1e-5:
                    P['RightHandThumb3'].rotation_quaternion = (1, 0, 0, 0); bpy.context.view_layer.update()
                    girar_em(P['RightHandThumb3'], P['RightHandThumb3'].matrix.to_3x3().normalized().col[0], math.radians(a3 * sinal))
                    break
                a3 = a3n; pts = pts_n; m = m_n; g_ant = gap3(pts_n)
            pts = pele(); m = [seg_min(pts, f'RightHandThumb{k}Bind') for k in (1, 2, 3)]
            p3 = [pts[i_] for i_ in SEG['RightHandThumb3Bind']]; pc = min(p3, key=radial); v = pc - centro; v = (v - Zl * v.dot(Zl)).normalized()
            atras = v.dot(-eixo)
            gap2 = sum(max(0.0, radial(pts[i_])) for i_ in SEG['RightHandThumb2Bind']) / max(1, len(SEG['RightHandThumb2Bind']))
            alto = max(0.0, max((pts[i_] - centro).dot(Zl) for i_ in SEG['RightHandThumb3Bind']) - (H / 2 - 0.004))
            nota = -atras * 60 + gap2 * 2500 + gap3(pts) * 3000 + alto * 4000 + (a2 + a3) * 0.15 + math.degrees(q.angle) * 0.1 + max(0.0, -min(m)) * 20000
            if melhor_p is None or nota < melhor_p[0]:
                melhor_p = (nota, (th, hh, round(math.degrees(q.angle))), [a2, a3], None, math.degrees(v.angle(-palma)), min(m),
                            {k: P[f'RightHandThumb{k}'].rotation_quaternion.copy() for k in (1, 2, 3)})
_, OPOS, APOL, DOBP, VOLTA, PENP, QP = melhor_p
for k in (1, 2, 3): P[f'RightHandThumb{k}'].rotation_quaternion = QP[k]
bpy.context.view_layer.update()
for d in DEDOS: por_dedo(d, *ANG[d])
pts = pele()
pen = {n: round(-min(0.0, seg_min(pts, n)) * 1000, 1) for n in SEG}
toque = {d: round(min(seg_min(pts, f'RightHand{d}{k}Bind') for k in (1, 2, 3)) * 1000, 1) for d in DEDOS + ('Thumb',)}
print("dedos (MCP, PIP, DIP °):", {d: tuple(round(x) for x in ANG[d]) for d in DEDOS})
p3 = [pts[i] for i in SEG['RightHandThumb3Bind']]; pc = min(p3, key=sdist); vv = pc - centro; vv = (vv - Zl * vv.dot(Zl)).normalized()
gp = sum(max(0.0, radial(pts[i])) for i in SEG['RightHandThumb2Bind']) / max(1, len(SEG['RightHandThumb2Bind']))
g3 = sum(max(0.0, radial(pts[i])) for i in SEG['RightHandThumb3Bind']) / max(1, len(SEG['RightHandThumb3Bind']))
print(f"polegar: falange do meio a {gp*1000:.1f} mm e ponta a {g3*1000:.1f} mm da lata (média)")
print(f"polegar: oposição {OPOS}°, dobra {APOL}, {VOLTA:.0f}° de volta; lado de trás {vv.dot(-eixo):+.2f} (1 = atrás dos dedos)")
print("pele dentro da lata (mm) — maior:", max(pen.values()), "| distância mínima de cada dedo à lata (mm):", toque)
DEDOS_Q = {pb.name: pb.rotation_quaternion.copy() for pb in P if eh_dedo(pb.name, 'Right')}
Xl = palma; Yl = Zl.cross(Xl)
Mlata = Matrix((Xl, Yl, Zl)).transposed().to_4x4(); Mlata.translation = centro
M_mao0 = P['RightHand'].matrix.copy()
M_lata_mao = M_mao0.inverted() @ Mlata
C_LATA = M_lata_mao.to_3x3()
EIXO_MAO_L = M_mao0.to_3x3().inverted() @ (P['RightHandMiddle1'].head - W).normalized()      # eixo da mão no espaço do osso

# ---------------------------------------------------------------- roteiro
def fase(f):
    """(a: 0 segurando → 1 na boca, inclinação da lata em graus a partir do vertical, cabeça para trás 0..1)"""
    if f < 38: return 0.0, 0.0, 0.0
    if f < 62: u = ss((f - 38) / 24.0); return u, 30 * u, 0.0
    if f < 84: u = ss((f - 62) / 10.0); return 1.0, 30 + 62 * u, u
    if f < 92: u = ss((f - 84) / 8.0); return 1.0 - 0.15 * math.sin(math.pi * u), 92 - 40 * math.sin(math.pi * u), 1 - 0.6 * math.sin(math.pi * u)
    if f < 112: u = ss((f - 92) / 8.0); return 1.0, 92 + 14 * u, 1.0
    if f < 136: u = ss((f - 112) / 24.0); return 1.0 - u, (106 * (1 - u)), 1.0 - u
    return 0.0, 0.0, 0.0


def peso_lado(f):
    x = math.sin(2 * math.pi * f / N + 1.0); return math.tanh(2.4 * x) / math.tanh(2.4)


def ik_perna(l, fwd):
    S = P[l + 'UpLeg'].head.copy(); T = PE0[l].translation.copy(); l1, l2 = PERNA[l]
    d = min((T - S).length, l1 + l2 - 1e-4); dv = (T - S).normalized()
    a = (l1 * l1 - l2 * l2 + d * d) / (2 * d); h = math.sqrt(max(0.0, l1 * l1 - a * a))
    pp = fwd - dv * fwd.dot(dv); pp.normalize(); E = S + dv * a + pp * h
    girar_seg(P[l + 'UpLeg'], l + 'Leg', E - S); girar_seg(P[l + 'Leg'], l + 'Foot', T - P[l + 'Leg'].head)
    m = PE0[l].copy(); m.translation = P[l + 'Foot'].head.copy(); P[l + 'Foot'].matrix = m
    bpy.context.view_layer.update()


def ik_braco(alvo, polo):
    S = P['RightArm'].head.copy()
    l1 = (P['RightForeArm'].head - S).length; l2 = (P['RightHand'].head - P['RightForeArm'].head).length
    d = min((alvo - S).length, l1 + l2 - 1e-4); dv = (alvo - S).normalized()
    a = (l1 * l1 - l2 * l2 + d * d) / (2 * d); h = math.sqrt(max(0.0, l1 * l1 - a * a))
    pp = (polo - S); pp = (pp - dv * pp.dot(dv)).normalized(); E = S + dv * a + pp * h
    girar_seg(P['RightArm'], 'RightForeArm', E - S); girar_seg(P['RightForeArm'], 'RightHand', alvo - P['RightForeArm'].head)


def pose_corpo(f):
    """corpo (quadril/pernas/coluna/cabeça) do quadro f; devolve referenciais e o alvo da lata (posição, eixo)."""
    zerar()
    up, right, fwd = ref(); ap = peso_lado(f); a, incl, tras = fase(f)
    mh = P['Hips'].matrix.copy(); mh.translation = mh.translation + right * (0.022 * ap) - up * (0.003 + 0.004 * abs(ap))
    P['Hips'].matrix = mh; bpy.context.view_layer.update()
    girar_em(P['Hips'], fwd, math.radians(-2.4) * ap)
    for l in ('Right', 'Left'): ik_perna(l, fwd)
    girar_em(P['Spine'], fwd, math.radians(1.4) * ap)
    girar_em(P['Spine1'], fwd, math.radians(1.1) * ap)
    girar_em(P['Spine2'], right, math.radians(1.0) * math.sin(2 * math.pi * f / 90.0) + math.radians(2.0) * tras)
    up, right, fwd = ref()
    girar_em(P['Neck'], right, math.radians(5) * tras)
    girar_em(P['Head'], right, math.radians(7) * tras)
    girar_em(P['Head'], up, math.radians(9) * math.sin(2 * math.pi * f / N + 0.5) * (1 - a))
    boca_w = P['Head'].matrix @ BOCA_H
    pos_seg = P['Spine'].head + fwd * 0.20 + right * 0.10 + up * (0.03 + 0.008 * math.sin(2 * math.pi * f / 70.0))
    th = math.radians(incl)
    Z_t = (up * math.cos(th) - fwd * math.sin(th)).normalized()
    pos_boca = boca_w + fwd * 0.006 - Z_t * (H / 2) - up * (R * 0.75)
    return up, right, fwd, ap, a, pos_seg.lerp(pos_boca, a), Z_t, boca_w


L1 = (P['RightForeArm'].head - P['RightArm'].head).length; L2 = (P['RightHand'].head - P['RightForeArm'].head).length
MEIO_L = M_mao0.to_3x3().inverted() @ (P['RightHandMiddle2'].head - W)


def base_ref(right, fwd, Z_t):
    r0 = -right - Z_t * (-right).dot(Z_t)
    if r0.length < 1e-3: r0 = fwd - Z_t * fwd.dot(Z_t)
    return r0.normalized()


def opcoes(up, right, fwd, pos, Z_t, boca_w, prev):
    """procura a volta da mão na lata (φ) e o cotovelo (ψ) com o punho mais reto; penaliza cotovelo para dentro/alto e salto."""
    S = P['RightArm'].head.copy(); ref0 = base_ref(right, fwd, Z_t); col = (P['Neck'].head + P['Hips'].head) / 2
    melhor = None
    for phi in [x % 360 for x in range(-24, 25, 4)]:          # palma para dentro, dedos pela FRENTE da lata, polegar ATRÁS (Eduardo 09/10)
        X_t = Quaternion(Z_t, math.radians(phi)) @ ref0; Y_t = Z_t.cross(X_t)
        Rm = Matrix((X_t, Y_t, Z_t)).transposed() @ C_LATA.inverted()
        Wp = pos - Rm @ M_lata_mao.translation; em = Rm @ EIXO_MAO_L
        if (Wp - boca_w).length < 0.05 or (Wp + Rm @ MEIO_L - boca_w).length < 0.035: continue    # mão entre a lata e o rosto
        d = (Wp - S).length
        if d > L1 + L2 - 1e-4: continue
        dv = (Wp - S) / d; aa = (L1 * L1 - L2 * L2 + d * d) / (2 * d); hh = math.sqrt(max(0.0, L1 * L1 - aa * aa))
        u = (up - dv * up.dot(dv)).normalized(); v = dv.cross(u)
        for psi in range(0, 360, 6):
            E = S + dv * aa + (u * math.cos(math.radians(psi)) + v * math.sin(math.radians(psi))) * hh
            fa = (Wp - E).normalized(); punho = math.degrees(fa.angle(em))
            pen = 0.0
            if (E - S).dot(up) > 0.04: pen += ((E - S).dot(up) - 0.04) * 800          # cotovelo acima do ombro
            lat = (E - col).dot(right)
            if lat < 0.10: pen += (0.10 - lat) * 1500                                 # cotovelo para dentro do corpo
            if (E - S).dot(fwd) < -0.12: pen += (-0.12 - (E - S).dot(fwd)) * 400      # cotovelo muito para trás
            # braço não passa na frente do rosto: punho à direita e abaixo da boca; antebraço/cotovelo fora da frente da cara
            lado_p = (Wp - boca_w).dot(right); alto_p = (Wp - boca_w).dot(up)
            if lado_p < 0.03: pen += (0.03 - lado_p) * 2000
            if alto_p > 0.0: pen += alto_p * 1500
            for t_ in (0.25, 0.5, 0.75):
                q_ = E.lerp(Wp, t_); rel = q_ - boca_w
                if abs(rel.dot(right)) < 0.07 and -0.06 < rel.dot(up) < 0.12 and rel.dot(fwd) > -0.02: pen += 300   # na frente da cara
            c = punho + pen
            if prev: c += 0.4 * abs(((phi - prev[0] + 180) % 360) - 180) + 0.3 * abs(((psi - prev[1] + 180) % 360) - 180)
            if melhor is None or c < melhor[0]: melhor = (c, phi, psi, punho)
    return melhor


def opcoes_seguro(*args):
    m = opcoes(*args)
    if m is None: print("aviso: nenhuma opção no quadro; relaxando"); m = (999, 0, 270, 99)
    return m


# 1ª passada: escolhe φ/ψ por quadro (com continuidade), depois suaviza (média circular, janela 9)
esc = []; prev = None
for f in range(N):
    up, right, fwd, ap, a, pos, Z_t, boca_w = pose_corpo(f)
    m = opcoes_seguro(up, right, fwd, pos, Z_t, boca_w, prev); esc.append(m); prev = (m[1], m[2])


def suave(vals):
    out = []
    for i in range(N):
        sx = sum(math.cos(math.radians(vals[(i + k) % N])) for k in range(-4, 5)); sy = sum(math.sin(math.radians(vals[(i + k) % N])) for k in range(-4, 5))
        out.append(math.degrees(math.atan2(sy, sx)) % 360)
    return out


PHI = suave([m[1] for m in esc]); PSI = suave([m[2] for m in esc])
print("punho na escolha: %.0f–%.0f°" % (min(m[3] for m in esc), max(m[3] for m in esc)))

med = {'desliza': 0.0, 'torn': [], 'joelho': [], 'boca': [], 'punho': [], 'cot': []}
quadros = []; lata_m = []
for f in range(N):
    up, right, fwd, ap, a, pos, Z_t, boca_w = pose_corpo(f)
    S = P['RightArm'].head.copy(); ref0 = base_ref(right, fwd, Z_t)
    X_t = Quaternion(Z_t, math.radians(PHI[f])) @ ref0; Y_t = Z_t.cross(X_t)
    Rm = Matrix((X_t, Y_t, Z_t)).transposed() @ C_LATA.inverted()
    Wp = pos - Rm @ M_lata_mao.translation
    d = min((Wp - S).length, L1 + L2 - 1e-4); dv = (Wp - S).normalized()
    aa = (L1 * L1 - L2 * L2 + d * d) / (2 * d); hh = math.sqrt(max(0.0, L1 * L1 - aa * aa))
    u = (up - dv * up.dot(dv)).normalized(); v = dv.cross(u)
    E = S + dv * aa + (u * math.cos(math.radians(PSI[f])) + v * math.sin(math.radians(PSI[f]))) * hh
    girar_seg(P['RightArm'], 'RightForeArm', E - S)
    girar_seg(P['RightForeArm'], 'RightHand', Wp - P['RightForeArm'].head)
    fa = P['RightForeArm']; eixo_fa = (P['RightHand'].head - fa.head).normalized()
    Rrel = (fa.matrix.to_3x3().normalized().inverted() @ Rm).to_quaternion()
    tw = 2 * math.atan2(Rrel.y, Rrel.w); tw = (tw + math.pi) % (2 * math.pi) - math.pi
    for n, fr in (('RightForeArmTwist1Bind', 0.25), ('RightForeArmTwist2Bind', 0.5), ('RightForeArmTwist3Bind', 0.75)):
        if n in P: girar_em(P[n], eixo_fa, tw * fr)
    mm = Rm.to_4x4(); mm.translation = P['RightHand'].head.copy(); P['RightHand'].matrix = mm
    bpy.context.view_layer.update()
    for n, q in DEDOS_Q.items(): P[n].rotation_quaternion = q
    bpy.context.view_layer.update()
    med['punho'].append(math.degrees(eixo_fa.angle(P['RightHandMiddle1'].head - P['RightHand'].head)))
    med['cot'].append(math.degrees((P['RightForeArm'].head - P['RightArm'].head).angle(P['RightHand'].head - P['RightForeArm'].head)))
    # braço esquerdo solto
    girar_seg(P['LeftArm'], 'LeftForeArm', -up + right * (-0.14) + fwd * 0.04)
    girar_seg(P['LeftForeArm'], 'LeftHand', -up + right * (-0.08) + fwd * (0.18 + 0.03 * ap))
    bpy.context.view_layer.update()
    lm = P['RightHand'].matrix @ M_lata_mao; lata_m.append(lm.copy())
    if a > 0.99: med['boca'].append(((lm.translation + lm.to_3x3().col[2] * (H / 2)) - (P['Head'].matrix @ BOCA_H)).length)
    for l in ('Right', 'Left'):
        med['desliza'] = max(med['desliza'], (P[l + 'Foot'].head - PE0[l].translation).length)
        med['torn'].append(math.degrees((P[l + 'Foot'].head - P[l + 'Leg'].head).angle(P[l + 'Foot'].tail - P[l + 'Foot'].head)) - TORN0[l])
        med['joelho'].append(math.degrees((P[l + 'Leg'].head - P[l + 'UpLeg'].head).angle(P[l + 'Foot'].head - P[l + 'Leg'].head)))
    quadros.append({pb.name: (pb.location.copy(), pb.rotation_quaternion.copy()) for pb in P})

act = bpy.data.actions.get('gesto_beber')
if act: bpy.data.actions.remove(act)
act = bpy.data.actions.new('gesto_beber'); act.use_fake_user = True
arm.animation_data.action = act
for f, q in enumerate(quadros + [quadros[0]]):
    for pb in P:
        pb.location, pb.rotation_quaternion = q[pb.name]
        pb.keyframe_insert('location', frame=f); pb.keyframe_insert('rotation_quaternion', frame=f)
for f, m in enumerate(lata_m + [lata_m[0]]):
    lata.matrix_world = arm.matrix_world @ m @ Matrix.Scale(lata.scale[0], 4)
    lata.keyframe_insert('location', frame=f); lata.keyframe_insert('rotation_quaternion', frame=f)
sc.frame_start, sc.frame_end = 0, N - 1; sc.frame_set(0)
loc, rot, _ = M_lata_mao.decompose()
json.dump({'osso': 'RightHand', 'pos': list(loc), 'rot_wxyz': list(rot), 'altura_m_aqui': H, 'altura_esqueleto_m': ALTURA},
          open(r'D:/Pipa Verse/Pipa-Verse/tools/animacao/gestos/lata_encaixe.json', 'w'), indent=1)
# lata no rosto? (malha avaliada nos quadros do gole)
pior = 0.0
for fq in (70, 80, 100, 108):
    sc.frame_set(fq); bpy.context.view_layer.update()
    dg = bpy.context.evaluated_depsgraph_get()
    for ob in (corpo, rosto_m):
        ev = ob.evaluated_get(dg); me = ev.to_mesh()
        inv = (arm.matrix_world @ lata_m[fq]).inverted(); Mw = ob.matrix_world
        mao_w = arm.matrix_world @ P['RightHand'].head
        for v in me.vertices:
            vw = Mw @ v.co
            if (vw - mao_w).length < 0.12: continue                      # a própria mão que segura
            p = inv @ vw
            if abs(p.z) < H / 2:
                pior = max(pior, R - math.hypot(p.x, p.y))
        ev.to_mesh_clear()
sc.frame_set(0)
print(f"lata no rosto/corpo: entrada máx {max(0, pior)*1000:.1f} mm | abertura–boca no gole {min(med['boca'])*100:.1f}–{max(med['boca'])*100:.1f} cm | punho {min(med['punho']):.0f}–{max(med['punho']):.0f}° | cotovelo dobra {min(med['cot']):.0f}–{max(med['cot']):.0f}°")
print(f"pés: deslizamento {med['desliza']*1000:.1f} mm | tornozelo {min(med['torn']):+.1f}…{max(med['torn']):+.1f}° | joelho {min(med['joelho']):.0f}–{max(med['joelho']):.0f}°")
print("ação gesto_beber:", N, "q")
