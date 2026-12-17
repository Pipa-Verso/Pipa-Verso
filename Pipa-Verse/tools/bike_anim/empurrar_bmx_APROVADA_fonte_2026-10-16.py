# 16/10/2026 — Empurrar a BMX pelo guidão com as duas mãos (Eduardo; mesma tecla Z do pegar o skate).
# pegar_guidao_bmx (16 q): em pé ao lado ESQUERDO da bike, as mãos vão das laterais às manoplas e fecham (soltar = ao contrário).
# empurrar_bmx (2 q): a pose segurando; no jogo as pernas e o quadril seguem o andar normal e a bike rola ao lado.
# A bike fica 27 cm à direita e 33 cm atrás do centro do corpo (manoplas a 92 cm do chão, braço de criança 41 cm),
# inclinada 4° para o lado dele; o corpo vira 15° para a bike. Ferramentas novas (skate): Biomecanica, colisão pela MALHA
# com cada peça da bike, braço × corpo, torção do antebraço repartida nos ForeArmTwist (¼ ½ ¾, ≤ 36° por junta).
import bpy, math
from mathutils import Vector, Matrix, Quaternion
exec(open("D:/Pipa Verse/Pipa-Verse/tools/skate_anim/skate_base.py", encoding="utf-8").read())
from mathutils.bvhtree import BVHTree
exec(open('D:/Pipa Verse/Pipa-Verse/tools/animacao/colisao.py', encoding='utf-8').read())
Minv = W.inverted()
BMX = bpy.data.objects['BMX_Azul']
for n in ('BMX_Vermelha', 'BMX_Lilas', 'BMX_Preta'):
    if bpy.data.objects.get(n): bpy.data.objects[n].hide_set(True)
for o in [BMX] + list(BMX.children):
    if o.animation_data: o.animation_data.action = None
PECAS = [c for c in BMX.children if c.type == 'MESH']
PERTO = [c for c in PECAS if c.name.startswith(('Bars', 'Grip', 'Stem', 'Forks', 'Frameset', 'Front Wheel', 'Seat', 'Pedal', 'Crankset'))]
R_MANOPLA = 0.0216
G0 = Vector((ORIG.x, ORIG.y, 0.0))
# ---- bike no lugar: 27 cm à direita, 33 cm atrás, inclinada 4° para o lado dele (topo vai para −RIGHT)
M_BIKE = Matrix.Translation(G0 + RIGHT * 0.30 - FWD * 0.33) @ Quaternion(-FWD, rad(4)).to_matrix().to_4x4()
REP = {c.name: Matrix([c["repouso"][i * 4:i * 4 + 4] for i in range(4)]) for c in BMX.children if "repouso" in c}
def bike_no_lugar():
    BMX.matrix_world = M_BIKE
    for c in BMX.children:
        if c.name in REP: c.matrix_world = M_BIKE @ REP[c.name]
    upd()
bike_no_lugar()
def centro(o): bb = [o.matrix_world @ Vector(v) for v in o.bound_box]; return sum(bb, Vector()) / 8
GRIP = {'Left': centro(bpy.data.objects['Grip']), 'Right': centro(bpy.data.objects['Grip.001'])}
if GRIP['Left'].dot(RIGHT) > GRIP['Right'].dot(RIGHT): GRIP = {'Left': GRIP['Right'], 'Right': GRIP['Left']}
EIXO_G = (GRIP['Right'] - GRIP['Left']).normalized()                 # eixo das manoplas (da esquerda para a direita)
B_UP = (M_BIKE.to_3x3() @ Vector((0, 0, 1))).normalized(); B_FWD = (M_BIKE.to_3x3() @ Vector((0, -1, 0))).normalized()

# ---- torção do antebraço (mesma do pegar o skate)
def rot_w(b): return (W @ P[b].matrix).to_3x3().normalized()
def girar_w(b, q):
    mm = W @ P[b].matrix; M = (q.to_matrix() @ rot_w(b)).to_4x4(); M.translation = mm.translation; P[b].matrix = Minv @ M; upd()
def torcao_par(a, b):
    ra = arm.data.bones[a].matrix_local.to_3x3().normalized(); rb = arm.data.bones[b].matrix_local.to_3x3().normalized()
    q = ((ra.inverted() @ rb).inverted() @ rot_w(a).inverted() @ rot_w(b)).to_quaternion(); t = math.degrees(2 * math.atan2(q.y, q.w)); return (t + 180) % 360 - 180
def distribuir_torcao(l):
    TW = [f'{l}ForeArmTwist{k}Bind' for k in (1, 2, 3)]; PAR = [(l + 'ForeArm', TW[0]), (TW[0], TW[1]), (TW[1], TW[2]), (TW[2], l + 'Hand')]
    for b in TW: P[b].rotation_quaternion = (1, 0, 0, 0); P[b].location = (0, 0, 0)
    upd(); t = torcao_par(l + 'ForeArm', l + 'Hand'); fa = (PH(l + 'Hand') - PH(l + 'ForeArm')).normalized(); melhor = None
    for sg in (1, -1):
        for b in TW: P[b].rotation_quaternion = (1, 0, 0, 0)
        upd()
        for b, fr in zip(TW, (0.25, 0.5, 0.75)): girar_w(b, Quaternion(fa, rad(t * fr * sg)))
        pior = max(abs(torcao_par(a, b)) for a, b in PAR)
        if melhor is None or pior < melhor[0]: melhor = (pior, sg)
    for b in TW: P[b].rotation_quaternion = (1, 0, 0, 0)
    upd()
    for b, fr in zip(TW, (0.25, 0.5, 0.75)): girar_w(b, Quaternion(fa, rad(t * fr * melhor[1])))
    return t, melhor[0]

# ---- mão na manopla: palma por cima, dedos fechando pela frente/por baixo (como o pedalar BMX aprovado)
D_WM = (PH('RightHandMiddle1') - PH('RightHand')).length
def palma_atual(l):
    e = (PH(l + 'HandMiddle1') - PH(l + 'Hand')).normalized(); lg = PH(l + 'HandIndex1') - PH(l + 'HandPinky1')
    return e, (-e.cross(lg) * (1 if l == 'Right' else -1)).normalized()
def orientar_mao(l, eixo_alvo, palma_alvo):
    girar_seg(P[l + 'Hand'], l + 'HandMiddle1', eixo_alvo.normalized())
    e, pa = palma_atual(l); alvo = (palma_alvo - e * palma_alvo.dot(e)).normalized(); ang = pa.angle(alvo)
    girar_em(P[l + 'Hand'], e, ang if pa.cross(alvo).dot(e) >= 0 else -ang)
def _dist_eixo(p, c): v = p - c; return (v - EIXO_G * v.dot(EIXO_G)).length
def fechar(l, c, r, w=1.0):
    """Dedos em volta da manopla: cada falange dobra até a junta seguinte ficar a r + 12 mm do eixo (pela geometria)."""
    ANG = {}
    for d in ('Index', 'Middle', 'Ring', 'Pinky'):
        for k in (1, 2, 3): P[f'{l}Hand{d}{k}'].rotation_quaternion = (1, 0, 0, 0)
        upd()
        if d == 'Pinky':                                   # dedinho fecha IGUAL ao anelar (a busca por falange o deixava torto para fora)
            for k in (1, 2, 3):
                pb = P[f'{l}HandPinky{k}']; e, pa = palma_atual(l); dd = (PT(pb.name) - PH(pb.name)).normalized()
                girar_em(pb, dd.cross(pa).normalized(), rad(ANG['Ring'][k] * w))
            g_ = [o for o in PERTO if o.name.startswith('Grip')]
            for _ in range(10):                            # pela malha: abre 3° se a pele do dedinho entrar na manopla
                ids = {i for i, dn in enumerate(_DONO) if dn.startswith(f'{l}HandPinky')}
                vs = _malha(); a_ = BVHTree.FromPolygons(vs, _POLYS)
                if not any(_POLYS[ia][0] in ids for o in g_ for ia, ib in a_.overlap(_bvh_obj(o))): break
                for k in (1, 2, 3):
                    pb = P[f'{l}HandPinky{k}']; e, pa = palma_atual(l); dd = (PT(pb.name) - PH(pb.name)).normalized()
                    girar_em(pb, dd.cross(pa).normalized(), rad(-3))
            continue
        ANG[d] = {}
        for k in (1, 2, 3):
            pb = P[f'{l}Hand{d}{k}']; e, pa = palma_atual(l)
            ponta = (lambda: PH(f'{l}Hand{d}{k + 1}')) if k < 3 else (lambda: PT(f'{l}Hand{d}3'))
            dd = (PT(pb.name) - PH(pb.name)).normalized(); ax = dd.cross(pa).normalized(); melhor = (9.0, 0)
            for a in range(0, 110, 3):
                pb.rotation_quaternion = (1, 0, 0, 0); upd(); girar_em(pb, ax, rad(a * w))
                er = abs(_dist_eixo(ponta(), c) - (r + 0.012))
                if er < melhor[0] - 1e-4: melhor = (er, a)
            pb.rotation_quaternion = (1, 0, 0, 0); upd(); girar_em(pb, ax, rad(melhor[1] * w))
            ANG[d][k] = melhor[1]
    t = [P[f'{l}HandThumb{k}'] for k in (1, 2, 3)]
    for b in t: b.rotation_quaternion = (1, 0, 0, 0)
    upd(); e, pa = palma_atual(l)
    for b in t[1:]:
        dd = (PT(b.name) - PH(b.name)).normalized(); ax = dd.cross(pa)
        if ax.length > 1e-4: girar_em(b, ax.normalized(), rad(40 * w))

SWIVEL = {'Left': 0.0, 'Right': 0.0}
def braco_ate(l, alvo, eixo_m, palma):
    """Cotovelo girando em volta da linha ombro–pulso (10 em 10°, a partir do quadro anterior): o primeiro sem cruzar a bike,
    sem entrar no corpo, com as juntas e o giro do antebraço dentro do humano."""
    S = PH(l + 'Arm'); ax = (alvo - S).normalized(); fora = RIGHT if l == 'Right' else -RIGHT
    r0 = -UP * 0.7 + fora * 0.5; ref = (r0 - ax * ax.dot(r0)).normalized()
    for k in range(0, 19):
        for d in ((0,) if k == 0 else (k * 10, -k * 10)):
            ang = SWIVEL[l] + d; pd = Quaternion(ax, rad(ang)) @ ref
            ik2(l + 'Arm', l + 'ForeArm', l + 'Hand', alvo, S + (alvo - S) * 0.5 + pd * 0.3); orientar_mao(l, eixo_m, palma)
            if abs(torcao_par(l + 'ForeArm', l + 'Hand')) > 140: continue
            if any(k_.startswith(l + '_') and not k_.startswith((l + '_quadril', l + '_joelho', l + '_torn')) for k_, v_, li_ in bio.fora(bio.medir())): continue
            if colisoes(('braco_' + l,))['braco_' + l][0] > 0.002: continue          # braço × corpo
            SWIVEL[l] = ang; return True
    return False

def pose(w):
    """w = 0: em pé, braços soltos; w = 1: as duas mãos fechadas nas manoplas."""
    zerar()
    m = P['Hips'].matrix.copy(); m.translation += Minv.to_3x3() @ (-UP * 0.02 * w); P['Hips'].matrix = m; upd()
    girar_em(P['Hips'], UP, rad(-15 * w))                               # vira para a bike
    if (P['Hips'].head - P['Hips'].head).length == 0: pass
    tronco(10 * w, 0, -8 * w)
    for l, pt in (('Left', ORIG - RIGHT * 0.09 + FWD * 0.0), ('Right', ORIG + RIGHT * 0.07 + FWD * 0.04)):
        for c_ in range(0, 30, 3):
            pe_apoio(l, pt, calcanhar=c_, yaw_g=10 * w)
            if torn_real(l) >= -18: break
    braco_fk('Left', 6, 14, 18); braco_fk('Right', 6, 26, 18)        # braço direito solto abre: a bike está do lado
    if w <= 0.001: return
    for l in ('Left', 'Right'):
        c = GRIP[l]; palma = -B_UP; eixo_m = (B_FWD * 0.75 - B_UP * 0.65).normalized()
        dentro = EIXO_G if l == 'Left' else -EIXO_G                       # para o meio do guidão: o dedinho não passa da ponta da manopla
        palma_c = c + B_UP * (R_MANOPLA + 0.013) - B_FWD * 0.012 + dentro * 0.018
        pulso = palma_c - eixo_m * 0.55 * D_WM
        relax = PH(l + 'Hand'); topo = max(relax.z, pulso.z) + 0.06
        c1 = Vector((relax.x, relax.y, topo)); c2 = pulso + UP * 0.06
        a1, a2, a3 = relax.lerp(c1, w), c1.lerp(c2, w), c2.lerp(pulso, w)
        alvo = a1.lerp(a2, w).lerp(a2.lerp(a3, w), w)                     # arco: sobe e desce sobre a manopla
        e0 = (PH(l + 'Hand') - PH(l + 'ForeArm')).normalized()
        braco_ate(l, alvo, e0.lerp(eixo_m, w * w).normalized(), palma)
        fechar(l, c, R_MANOPLA, w=ss(max(0.0, (w - 0.6) / 0.4)))
        g_ = bpy.data.objects['Grip' if (centro(bpy.data.objects['Grip']) - c).length < 0.05 else 'Grip.001']
        for _ in range(12):                                    # mão (malha) entrando na manopla: a mão sobe 2 mm e fecha de novo
            if ('braco_' + l) not in corpo_x_obj(g_): break
            alvo = alvo + B_UP * 0.002; braco_ate(l, alvo, e0.lerp(eixo_m, w * w).normalized(), palma)
            fechar(l, c, R_MANOPLA, w=ss(max(0.0, (w - 0.6) / 0.4)))

def gravar(nome, ws):
    for x in (nome,):
        if bpy.data.actions.get(x): bpy.data.actions.remove(bpy.data.actions[x])
    a = bpy.data.actions.new(nome); a.use_fake_user = True; arm.animation_data.action = a
    rel = {'bio': [], 'col': [], 'bike': [], 'torc': [], 'mao': []}
    for f, w in enumerate(ws):
        pose(w)
        tq = [distribuir_torcao(l) for l in ('Left', 'Right')]
        m = bio.medir(); fora = bio.fora(m)
        for l in ('Right', 'Left'):
            tr = torn_real(l)
            if tr < -20 or tr > 35: fora.append((l + '_tornozelo', round(tr, 1), (-20, 35)))
        if fora: rel['bio'].append((f, fora[:3]))
        c = colisoes(); cm = max(v[0] for v in c.values())
        if cm > 0.002: rel['col'].append((f, round(cm * 1000)))
        xs = {}
        for o in PERTO:
            for k_, v_ in corpo_x_obj(o).items(): xs[f'{k_}×{o.name}'] = v_
        if xs: rel['bike'].append((f, xs))
        if max(abs(t[0]) for t in tq) > 144 or max(t[1] for t in tq) > 36: rel['torc'].append((f, [(round(t[0]), round(t[1])) for t in tq]))
        if w > 0.99:
            for l in ('Left', 'Right'):
                d_ = min(_dist_eixo(PH(f'{l}HandMiddle1'), GRIP[l]), _dist_eixo(PH(f'{l}HandIndex1'), GRIP[l])) - R_MANOPLA
                if d_ > 0.03: rel['mao'].append((f, l, round(d_ * 1000)))
        for pb in P:
            if pb.name.endswith('Bind') and 'ForeArmTwist' not in pb.name: continue
            pb.keyframe_insert('location', frame=f); pb.keyframe_insert('rotation_quaternion', frame=f)
    print(f"== {nome}: {len(ws)} q")
    for k, v in rel.items(): print(f"  {k}:", v[:6] or "0")

gravar('pegar_guidao_bmx', [ss(i / 15.0) for i in range(16)])
gravar('empurrar_bmx', [1.0, 1.0])
for nome in ('pegar_guidao_bmx',):
    pass
sc.frame_start, sc.frame_end = 0, 15; sc.render.fps = 30
arm.animation_data.action = bpy.data.actions['pegar_guidao_bmx']; sc.frame_set(15)
bpy.ops.wm.save_mainfile(filepath=bpy.data.filepath); print("salvo")
