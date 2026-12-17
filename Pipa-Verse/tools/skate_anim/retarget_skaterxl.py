# 14/10/2026 — Animações do skate IGUAIS às do Skater XL: os clipes humanoides do jogo (extraídos com AssetRipper) foram aplicados
# pelo próprio Unity no esqueleto Genies (projeto temporário C:\re_skate\proj, Amostrar.cs) e gravados quadro a quadro em
# C:\re_skate\amostras\<clipe>.json (posição + rotação de cada osso, espaço Unity, corpo em volta do centro de massa).
# Aqui: converte Unity→Blender (x_b = −x_u, y_b = −z_u, z_b = y_u), aplica a rotação de cada osso no Genies (mesmo esqueleto),
# põe o shape do pacote onde está a prancha do jogo ("Armature/Bone" do clipe) e confere a biomecânica em todos os quadros.
# Uso: CLIPE = "R_Com_Pushing_Light"; ACAO = "sk_remar"; LACO = True  → exec
import bpy, json, math, os
from mathutils import Matrix, Vector, Quaternion
CLIPE = globals().get("CLIPE", "R_Com_Pushing_Light"); ACAO = globals().get("ACAO", "sk_remar"); LACO = globals().get("LACO", True)
CONTATO_CHAO = globals().get("CONTATO_CHAO", False)   # clipe em que um pé empurra/freia no chão (remar, freio)
OFF_Q0 = globals().get("OFF_Q0", False)               # altura pelo quadro 0 (ollie: shape sai do chão depois)
exec(open("D:/Pipa Verse/Pipa-Verse/tools/skate_anim/skate_base.py", encoding="utf-8").read())
SK = bpy.data.objects['Skate']
from mathutils.bvhtree import BVHTree
exec(open('D:/Pipa Verse/Pipa-Verse/tools/animacao/colisao.py', encoding='utf-8').read())
COLIS = []
for _n in ('Bola', 'Celular', 'Lata', '_Nome_Anim'):
    if bpy.data.objects.get(_n): bpy.data.objects[_n].hide_set(True)
d = json.load(open(rf"C:\re_skate\amostras\{CLIPE}.json"))
C = Matrix(((-1, 0, 0), (0, 0, -1), (0, 1, 0)))
def pos_u(v): return C @ Vector(v[:3])
def rot_u(v): q = Quaternion((v[6], v[3], v[4], v[5])); return C @ q.to_matrix() @ C.transposed()

zerar()
OSSOS = [pb for pb in P if not pb.name.endswith('Bind') and pb.name in d['repouso']]
ordem = sorted(OSSOS, key=lambda pb: len(pb.parent_recursive))
R_REST_B = {pb.name: (W @ pb.matrix).to_3x3().normalized() for pb in OSSOS}          # Blender, repouso (mundo)
R_REST_U = {n: rot_u(v) for n, v in d['repouso'].items()}
q0 = d['q'][0]
# encaixe no mundo: o centro do corpo do jogo vai para onde está o quadril do Genies; o chão do jogo (Bone) vai para o CHAO
M0 = Matrix(SK['SK_M0']); SK_C = Vector((-0.079, -0.023, 0.0)); Z_RODA = 0.011; TOPO = 0.059
hq0 = pos_u(q0['Hips']); bone0 = pos_u(q0['Bone'])
_zs = [pos_u(q0['LeftFoot']).z] if OFF_Q0 else sorted(pos_u(fr['LeftFoot']).z for fr in d['q'])                     # pé da frente (esq.) fica no shape: tornozelo no topo do shape
OFF = Vector((PH('Hips').x - hq0.x, PH('Hips').y - hq0.y, (CHAO + Z_RODA + TOPO + ANK0['Left']) - _zs[len(_zs) // 2]))
Minv = W.inverted()
# shape: no repouso do clipe, centro entre os pés do quadro 0 sobre o chão; nose para onde o jogo anda (−y Blender)
meio0 = (pos_u(q0['LeftFoot']) + pos_u(q0['RightFoot'])) / 2 + OFF
SK_BASE = Matrix.Translation(Vector((meio0.x, meio0.y, CHAO + Z_RODA))) @ Matrix.Translation(-SK_C) @ M0
B0 = Matrix.Translation(bone0 + OFF) @ R_REST_U.get('Bone', Matrix.Identity(3)).to_4x4()
B0 = Matrix.Translation(bone0 + OFF) @ rot_u(q0['Bone']).to_4x4()


def aplicar(fr):
    """Põe o Genies na pose do quadro (rotação de cada osso do jogo, quadril na posição do jogo) sem atualizar a cena a cada osso."""
    alvo = {}
    for pb in ordem:
        n = pb.name; Rb = rot_u(fr[n]) @ R_REST_U[n].inverted() @ R_REST_B[n] if n in R_REST_U else R_REST_B[n]
        alvo[n] = Matrix.Translation(Minv @ (pos_u(fr[n]) + OFF)) @ (Minv.to_3x3() @ Rb).to_4x4()
    for pb in ordem:
        pb.rotation_mode = 'QUATERNION'
        pb.matrix = alvo[pb.name]
        if pb.name != 'Hips': pb.location = Vector((0, 0, 0))
        bpy.context.view_layer.update()
    upd()


BONE_ABS = globals().get("BONE_ABS", False)   # 17/10: manual/grind — o shape do jogo fica INCLINADO o clipe inteiro (manual 13°, 5-0 10°)
if BONE_ABS:
    _ride = json.load(open("C:/re_skate/amostras/R_CoM_Riding.json"))['q'][0]['Bone']
    R_RIDE = rot_u(_ride)                                                   # prancha do andar = shape plano
    _Mi = SK.matrix_world.inverted()
    _pts = [(_Mi @ o.matrix_world) @ Vector(c) for o in SK.children_recursive if o.type == 'MESH' for c in o.bound_box]


def skate_do_quadro(fr):
    if BONE_ABS:
        # giro do shape = prancha do clipe em relação à do andar; o shape gira no centro e assenta: o ponto mais baixo no chão
        Rrel = rot_u(fr['Bone']) @ R_RIDE.inverted()
        T = SK_BASE @ M0.inverted(); c = T @ SK_C
        Msk = Matrix.Translation(c) @ Rrel.to_4x4() @ Matrix.Translation(-c) @ SK_BASE
        zmin = min((Msk @ p).z for p in _pts); z0 = min((SK_BASE @ p).z for p in _pts)
        return Matrix.Translation(Vector((0, 0, z0 - zmin))) @ Msk
    Bf = Matrix.Translation(pos_u(fr['Bone']) + OFF) @ rot_u(fr['Bone']).to_4x4()
    return Bf @ B0.inverted() @ SK_BASE


def topo_shape(Msk, p):
    """Altura do topo do shape embaixo do ponto p (plano do shape), e se p está sobre ele."""
    T = Msk @ M0.inverted(); loc = T.inverted() @ p
    dentro = abs(loc.y - SK_C.y) < 0.40 and abs(loc.x - SK_C.x) < 0.11
    return (T @ Vector((loc.x, loc.y, TOPO))).z, dentro


PASSO = 1; COLIDIU = True
XSHAPE = []
ZMIN = {l: min(pos_u(fr[l + 'Foot']).z for fr in d['q']) for l in ('Left', 'Right')}
quadros = []; decks = []; medidas = []; trem_pos = {}; ajustes = []
N = len(d['q'])
for f, fr in enumerate(d['q']):
    aplicar(fr); Msk = skate_do_quadro(fr)
    PE_GUIA = OFF_Q0 and (not CLIPE.endswith('_Pop') or f > 3)   # no ar o shape segue os pés (no jogo ele é física presa aos pés)
    # contato: pé que está sobre o shape e a até 4 cm dele pousa no topo do shape (só o tornozelo desce/sobe, joelho acompanha)
    for l in ('Left', 'Right'):
        a = PH(l + 'Foot'); z_top, dentro = topo_shape(Msk, a)
        sola = a.z - ANK0[l]
        if dentro and -0.04 < sola - z_top < 0.06 and not PE_GUIA:
            dz = z_top - sola; fora_ = RIGHT if l == 'Right' else -RIGHT
            rot_pe = (W @ P[l + 'Foot'].matrix).to_3x3().normalized()
            ik2(l + 'UpLeg', l + 'Leg', l + 'Foot', a + UP * dz, PH(l + 'Leg') + (PH(l + 'Leg') - (PH(l + 'UpLeg') + PH(l + 'Foot')) / 2) * 4)
            m = P[l + 'Foot'].matrix.copy(); r = (Minv.to_3x3() @ rot_pe).to_4x4(); r.translation = m.translation; P[l + 'Foot'].matrix = r; upd()
            ajustes.append(round(dz * 1000))
        elif (not OFF_Q0 and sola < CHAO - 0.005) or (CONTATO_CHAO and not dentro and (pos_u(fr[l + 'Foot']).z - ZMIN[l]) < 0.03):   # pé no chão: nunca afunda; no ponto mais baixo do clipe, encosta
            hj = pos_u(fr[l + 'Foot']).z - ZMIN[l]; peso = 1.0 if sola < CHAO else max(0.0, 1.0 - hj / 0.03)
            dz = (CHAO - sola) * peso; rot_pe = (W @ P[l + 'Foot'].matrix).to_3x3().normalized()
            ik2(l + 'UpLeg', l + 'Leg', l + 'Foot', a + UP * dz, PH(l + 'Leg') + (PH(l + 'Leg') - (PH(l + 'UpLeg') + PH(l + 'Foot')) / 2) * 4)
            m = P[l + 'Foot'].matrix.copy(); r = (Minv.to_3x3() @ rot_pe).to_4x4(); r.translation = m.translation; P[l + 'Foot'].matrix = r; upd()
    def manter_pe(l, rot_pe):
        m_ = P[l + 'Foot'].matrix.copy(); r_ = (Minv.to_3x3() @ rot_pe).to_4x4(); r_.translation = m_.translation; P[l + 'Foot'].matrix = r_; upd()
    def polo(l): return PH(l + 'Leg') + (PH(l + 'Leg') - (PH(l + 'UpLeg') + PH(l + 'Foot')) / 2) * 4
    # PÉ × SHAPE e PÉ × CHÃO pela malha (15/10): no chão o pé sobe o necessário; no ar (o shape segue os pés) o shape desce.
    # Roda logo depois de pousar os pés (antes de tornozelo/quadril/pernas) e de novo no fim.
    def _pe_solido():
        global Msk
        SK.matrix_world = Msk; upd(); DECK = bpy.data.objects['Skating_Board']
        def _nrm(): return ((Msk @ M0.inverted()).to_3x3() @ UP).normalized()
        for _ in range(4):
            pp = pe_no_shape(DECK, _nrm(), -10.0 if PE_GUIA else 0.0)
            if max(max(v) for v in pp.values()) <= 0.0008: break
            if PE_GUIA and max(v[0] for v in pp.values()) > 0.0008:
                Msk = Matrix.Translation(-_nrm() * (max(v[0] for v in pp.values()) + 0.001)) @ Msk; SK.matrix_world = Msk; upd(); continue
            for l, (ps_, pc_) in pp.items():
                if max(ps_, pc_) <= 0.0008: continue
                dirz = _nrm() if ps_ >= pc_ else UP; rot_pe = (W @ P[l + 'Foot'].matrix).to_3x3().normalized()
                ik2(l + 'UpLeg', l + 'Leg', l + 'Foot', PH(l + 'Foot') + dirz * (max(ps_, pc_) + 0.001), polo(l)); manter_pe(l, rot_pe)
        if not PE_GUIA:                                        # no chão: perna cruzando o shape → pé sobre o shape sobe; pé ao lado se afasta
            for _ in range(15):
                X = [k for k in corpo_x_obj(DECK) if k.startswith('perna')]
                if not X: break
                cen = (Msk @ M0.inverted()) @ SK_C; nz = (Msk @ M0.inverted()).to_3x3() @ Vector((0, -1, 0))
                for k in X:
                    l = k.split('_')[1]; a_ = PH(l + 'Foot'); _, dentro_ = topo_shape(Msk, a_); rot_pe = (W @ P[l + 'Foot'].matrix).to_3x3().normalized()
                    if dentro_: alvo_ = a_ + _nrm() * 0.002
                    else:
                        lado_ = (a_ - cen) - nz.normalized() * (a_ - cen).dot(nz.normalized()); lado_.z = 0.0
                        alvo_ = a_ + (lado_.normalized() if lado_.length > 1e-4 else RIGHT) * 0.01
                    ik2(l + 'UpLeg', l + 'Leg', l + 'Foot', alvo_, polo(l)); manter_pe(l, rot_pe)
        if PE_GUIA:                                            # no ar: o shape se afasta (desce na normal) até nada cruzar o corpo
            for _ in range(40):
                if not corpo_x_obj(DECK): break
                Msk = Matrix.Translation(-_nrm() * 0.005) @ Msk; SK.matrix_world = Msk; upd()
    if not PE_GUIA: _pe_solido()
    for l in ('Left', 'Right'):
        # quadril: extensão além de −19° → o pé recua para baixo do quadril só o necessário (passos de 1 cm)
        for _ in range(20):
            if bio.medir()[l + '_quadril_flex'] >= -19.0: break
            a = PH(l + 'Foot'); h = PH(l + 'UpLeg'); v = Vector((h.x - a.x, h.y - a.y, 0.0))
            if v.length < 1e-4: break
            rot_pe = (W @ P[l + 'Foot'].matrix).to_3x3().normalized()
            ik2(l + 'UpLeg', l + 'Leg', l + 'Foot', a + v.normalized() * 0.01, polo(l)); manter_pe(l, rot_pe)
        # ponta do pé nunca entra no chão (a bola do pé fica 0,9 cm acima do CHAO como no repouso)
        for _ in range(2):
            falta = (CHAO + 0.009) - PH(l + 'ToeBase').z
            if falta <= 0.001 or OFF_Q0: break
            rot_pe = (W @ P[l + 'Foot'].matrix).to_3x3().normalized()
            ik2(l + 'UpLeg', l + 'Leg', l + 'Foot', PH(l + 'Foot') + UP * falta, polo(l)); manter_pe(l, rot_pe)
        # tornozelo: ponta para cima além de −17° → o calcanhar sobe girando em volta da ponta do pé
        for _ in range(3):
            dd = torn_real(l)
            if dd >= -17.0: break
            ponta = PH(l + 'ToeBase'); fp = (W @ P[l + 'Foot'].matrix).to_3x3().normalized()
            eixo = (PH(l + 'Leg') - PH(l + 'Foot')).cross(PH(l + 'ToeBase') - PH(l + 'Foot')).normalized()
            q = Quaternion(eixo, rad(-17.0 - dd)); nova = q.to_matrix() @ fp
            novo_torn = ponta - q @ (ponta - PH(l + 'Foot'))
            ik2(l + 'UpLeg', l + 'Leg', l + 'Foot', novo_torn, polo(l)); manter_pe(l, nova)
            if torn_real(l) < dd:                                                  # sentido errado: desfaz para o outro lado
                q = Quaternion(eixo, rad(2 * (dd - torn_real(l)))); manter_pe(l, q.to_matrix() @ (W @ P[l + 'Foot'].matrix).to_3x3().normalized())
    # LIMITES (15/10): o skatista do jogo agacha mais do que o nosso corpo permite (ollie). Corrige só o excesso, medindo de novo:
    # coluna → divide nas 3 vértebras; ombro para trás → braço gira para a frente; joelho/quadril → o quadril sobe de 1 em 1 cm
    # com os pés presos onde estão (IK), e por fim os joelhos abrem se a coxa entrar na barriga.
    def _girar_lim(chave, ossos, eixo_fn, lim, acima=True, passos=6):
        for _ in range(passos):
            v = bio.medir()[chave]; exc = (v - lim) if acima else (lim - v)
            if exc <= 0: return
            for sgn in (1, -1):
                antes_ = {o: P[o].matrix.copy() for o in ossos}
                for o in ossos: girar_em(P[o], eixo_fn(), rad(sgn * exc / len(ossos)))
                v2 = bio.medir()[chave]
                if ((v2 - lim) if acima else (lim - v2)) < exc: break
                for o in reversed(ossos): P[o].matrix = antes_[o]; upd()
    def _lado(): return (PH('RightUpLeg') - PH('LeftUpLeg')).normalized()
    _girar_lim('coluna_flex', ['Spine', 'Spine1', 'Spine2'], _lado, 59.0)
    for l in ('Left', 'Right'):
        _girar_lim(l + '_ombro_flex', [l + 'Arm'], _lado, -54.0, acima=False)
        _girar_lim(l + '_ombro_abd', [l + 'Arm'], lambda: (PH('Spine2') - PH('Hips')).normalized().cross(_lado()), -29.0, acima=False)
    pes_fix = {l: (PH(l + 'Foot'), (W @ P[l + 'Foot'].matrix).to_3x3().normalized()) for l in ('Left', 'Right')}
    for _ in range(8):
        m_ = bio.medir()
        if max(m_['Left_joelho_flex'], m_['Right_joelho_flex']) <= 139.0 and max(m_['Left_quadril_flex'], m_['Right_quadril_flex']) <= 124.0: break
        mh = P['Hips'].matrix.copy(); mh.translation += Minv.to_3x3() @ (UP * 0.01); P['Hips'].matrix = mh; upd()
        for l in ('Left', 'Right'):
            ik2(l + 'UpLeg', l + 'Leg', l + 'Foot', pes_fix[l][0], polo(l)); manter_pe(l, pes_fix[l][1])
    for l in ('Left', 'Right'):                              # perna cruzando para dentro (adução > 24°): pé vai para fora
        sg = 1 if l == 'Right' else -1
        for _ in range(25):
            if bio.medir()[l + '_quadril_abd'] >= -24.0: break
            rot_pe = (W @ P[l + 'Foot'].matrix).to_3x3().normalized()
            ik2(l + 'UpLeg', l + 'Leg', l + 'Foot', PH(l + 'Foot') + RIGHT * sg * 0.01, polo(l)); manter_pe(l, rot_pe)
    for _ in range(16):                                        # coxa na barriga: abre o joelho (perna gira no eixo quadril–tornozelo)
        cpo = {mb: medir_membro(mb)['corpo'] for mb in ('perna_Left', 'perna_Right')}
        if max(v[0] for v in cpo.values()) <= 0.002: break
        for mb, v in cpo.items():
            if v[0] <= 0.002: continue
            l = mb.split('_')[1]; sg = 1 if l == 'Right' else -1; ax = (PH(l + 'Foot') - PH(l + 'UpLeg')).normalized()
            k = PH(l + 'Leg') - PH(l + 'UpLeg'); fora_k = (RIGHT * sg - ax * (RIGHT * sg).dot(ax))
            ang = 4.0 if k.cross(fora_k).dot(ax) >= 0 else -4.0
            rot_pe = (W @ P[l + 'Foot'].matrix).to_3x3().normalized(); q = Quaternion(ax, rad(ang)); nk = PH(l + 'UpLeg') + q @ k
            ik2(l + 'UpLeg', l + 'Leg', l + 'Foot', PH(l + 'Foot'), nk + (nk - (PH(l + 'UpLeg') + PH(l + 'Foot')) / 2) * 4); manter_pe(l, rot_pe)
    # repete, depois de abrir os joelhos: quadril/joelho (sobe o quadril com os pés presos) e tornozelo (calcanhar sobe/desce)
    pes_fix = {l: (PH(l + 'Foot'), (W @ P[l + 'Foot'].matrix).to_3x3().normalized()) for l in ('Left', 'Right')}
    for _ in range(8):
        m_ = bio.medir()
        if max(m_['Left_joelho_flex'], m_['Right_joelho_flex']) <= 139.0 and max(m_['Left_quadril_flex'], m_['Right_quadril_flex']) <= 124.0: break
        mh = P['Hips'].matrix.copy(); mh.translation += Minv.to_3x3() @ (UP * 0.01); P['Hips'].matrix = mh; upd()
        for l in ('Left', 'Right'):
            ik2(l + 'UpLeg', l + 'Leg', l + 'Foot', pes_fix[l][0], polo(l)); manter_pe(l, pes_fix[l][1])
    for l in ('Left', 'Right'):
        for _ in range(4):
            dd = torn_real(l)
            if -18.0 <= dd <= 33.0: break
            alvo_t = -17.0 if dd < -18.0 else 32.0
            eixo = (PH(l + 'Leg') - PH(l + 'Foot')).cross(PH(l + 'ToeBase') - PH(l + 'Foot')).normalized()
            fp = (W @ P[l + 'Foot'].matrix).to_3x3().normalized()
            for sgn in (1, -1):
                q = Quaternion(eixo, rad(sgn * (alvo_t - dd))); manter_pe(l, q.to_matrix() @ fp)
                if abs(torn_real(l) - alvo_t) < abs(dd - alvo_t): break
                manter_pe(l, fp)
    MEDIR = (f % PASSO == 0) or COLIDIU or f == N - 1
    # PERNAS (15/10): o skatista do jogo é mais magro → joelhos/tornozelos do Genies se tocam. Abre os joelhos para fora girando a
    # perna em volta do eixo quadril–tornozelo (pé não sai do lugar); se os pés ainda se tocam, o pé de trás vai para o lado no shape.
    for tent in range(16 if MEDIR else 0):
        cp_ = {mb: medir_membro(mb)['membro'] for mb in ('perna_Left', 'perna_Right')}
        pen = max(v[0] for v in cp_.values())
        if pen <= 0.002: break
        baixo = min((v[3].z for v in cp_.values() if v[3] is not None), default=1.0) - CHAO < 0.16
        if baixo or tent >= 8:
            rot_pe = (W @ P['RightFoot'].matrix).to_3x3().normalized(); a_ = PH('RightFoot')
            ik2('RightUpLeg', 'RightLeg', 'RightFoot', a_ + RIGHT * 0.015, polo('Right')); manter_pe('Right', rot_pe)
        else:
            for l in ('Left', 'Right'):
                sg = 1 if l == 'Right' else -1; ax = (PH(l + 'Foot') - PH(l + 'UpLeg')).normalized()
                k = PH(l + 'Leg') - PH(l + 'UpLeg'); fora_k = (RIGHT * sg - ax * (RIGHT * sg).dot(ax))
                ang = 4.0 if k.cross(fora_k).dot(ax) >= 0 else -4.0
                rot_pe = (W @ P[l + 'Foot'].matrix).to_3x3().normalized(); q = Quaternion(ax, rad(ang))
                novo_joelho = PH(l + 'UpLeg') + q @ k
                ik2(l + 'UpLeg', l + 'Leg', l + 'Foot', PH(l + 'Foot'), novo_joelho + (novo_joelho - (PH(l + 'UpLeg') + PH(l + 'Foot')) / 2) * 4); manter_pe(l, rot_pe)
    # GIRO DO JOELHO (17/10, manobras): pé fora do plano da perna além de ±44° (flip: pé da frente virado para chutar a borda) →
    # a perna gira em volta do eixo quadril–tornozelo na direção do pé (o pé fica onde está), passos de 3°, sem passar do giro do quadril.
    for l in ('Left', 'Right'):
        for _ in range(20):
            m_ = bio.medir(); v_ = m_[l + '_joelho_rot']
            if abs(v_) <= 44.0: break
            ax = (PH(l + 'Foot') - PH(l + 'UpLeg')).normalized(); rot_pe = (W @ P[l + 'Foot'].matrix).to_3x3().normalized()
            melhor = None
            for sgn in (1, -1):
                antes_ = {o: P[o].matrix.copy() for o in (l + 'UpLeg', l + 'Leg', l + 'Foot')}
                k = PH(l + 'Leg') - PH(l + 'UpLeg'); nk = PH(l + 'UpLeg') + Quaternion(ax, rad(3.0 * sgn)) @ k
                ik2(l + 'UpLeg', l + 'Leg', l + 'Foot', PH(l + 'Foot'), nk + (nk - (PH(l + 'UpLeg') + PH(l + 'Foot')) / 2) * 4); manter_pe(l, rot_pe)
                m2 = bio.medir(); v2 = abs(m2[l + '_joelho_rot'])
                if v2 < abs(v_) and abs(m2[l + '_quadril_rot']) <= 59.0: melhor = sgn
                for o in (l + 'UpLeg', l + 'Leg', l + 'Foot'): P[o].matrix = antes_[o]; upd()
                if melhor: break
            if not melhor: break
            k = PH(l + 'Leg') - PH(l + 'UpLeg'); nk = PH(l + 'UpLeg') + Quaternion(ax, rad(3.0 * melhor)) @ k
            ik2(l + 'UpLeg', l + 'Leg', l + 'Foot', PH(l + 'Foot'), nk + (nk - (PH(l + 'UpLeg') + PH(l + 'Foot')) / 2) * 4); manter_pe(l, rot_pe)
    # BRAÇOS (15/10, tarde): braços DO CLIPE (pose T corrigida na amostragem). Só se a malha do braço entra no corpo/outro braço,
    # a mão sai na direção da normal o necessário (+1,5 cm), cotovelo no mesmo plano; registra o quanto foi afastado.
    for tent in range(4 if MEDIR else 0):
        cb = {mb: medir_membro(mb) for mb in ('braco_Left', 'braco_Right')}
        ruins = [(mb, v) for mb, v in cb.items() if max(v['corpo'][0], v['membro'][0]) > 0.002]
        if not ruins: break
        for mb, v in ruins:
            l = mb.split('_')[1]; alvo_c = v['corpo'] if v['corpo'][0] >= v['membro'][0] else v['membro']
            n_ = alvo_c[1] if alvo_c[1].length > 0 else (RIGHT if l == 'Right' else -RIGHT)
            rot_m = (W @ P[l + 'Hand'].matrix).to_3x3().normalized()
            ik2(l + 'Arm', l + 'ForeArm', l + 'Hand', PH(l + 'Hand') + n_ * (alvo_c[0] + 0.035), PH(l + 'ForeArm') + (PH(l + 'ForeArm') - (PH(l + 'Arm') + PH(l + 'Hand')) / 2) * 4)
            m_ = P[l + 'Hand'].matrix.copy(); r_ = (Minv.to_3x3() @ rot_m).to_4x4(); r_.translation = m_.translation; P[l + 'Hand'].matrix = r_; upd()
    cb = colisoes(('braco_Left', 'braco_Right')) if MEDIR else {'x': (0.0,)}
    cl = colisoes(('perna_Left', 'perna_Right')) if MEDIR else {'x': (0.0,)}
    COLIDIU = MEDIR and (max(v[0] for v in cb.values()) > 0.0005 or max(v[0] for v in cl.values()) > 0.0005) or (not MEDIR and COLIDIU)
    def _calcanhar():
            for l in ('Left', 'Right'):
                for _ in range(10):
                    dd = torn_real(l)
                    if dd >= -17.5: break
                    ponta = PH(l + 'ToeBase'); fp = (W @ P[l + 'Foot'].matrix).to_3x3().normalized()
                    eixo = (PH(l + 'Leg') - PH(l + 'Foot')).cross(PH(l + 'ToeBase') - PH(l + 'Foot')).normalized()
                    for sgn in ((1, -1) if not PE_GUIA else ()):
                        q = Quaternion(eixo, rad(sgn * (-17.0 - dd))); t_novo = ponta - q @ (ponta - PH(l + 'Foot'))
                        antes_ = {o: P[o].matrix.copy() for o in (l + 'UpLeg', l + 'Leg', l + 'Foot')}
                        ik2(l + 'UpLeg', l + 'Leg', l + 'Foot', t_novo, polo(l)); manter_pe(l, q.to_matrix() @ fp)
                        if torn_real(l) > dd: break
                        for o in (l + 'UpLeg', l + 'Leg', l + 'Foot'): P[o].matrix = antes_[o]; upd()
                    if torn_real(l) <= dd and PE_GUIA:                       # no ar: gira só o pé (o shape vem depois, seguindo os pés)
                        for sgn in (1, -1):
                            manter_pe(l, Quaternion(eixo, rad(sgn * (-17.0 - dd))).to_matrix() @ fp)
                            if torn_real(l) > dd: break
                            manter_pe(l, fp)
    _calcanhar()
    if globals().get('DEBUG_TORN'): print('DBG q', f, 'torn', round(torn_real('Left'), 1), round(torn_real('Right'), 1))
    if PE_GUIA:
        sol = {l: PH(l + 'Foot') - UP * ANK0[l] for l in ('Left', 'Right')}
        nariz = (M0.to_3x3() @ Vector((0, -1, 0))).normalized(); nariz = (nariz - UP * nariz.dot(UP)).normalized()
        dh = (sol['Left'] - sol['Right']).dot(nariz); dz_ = sol['Left'].z - sol['Right'].z
        pitch = max(-rad(35), min(rad(35), math.atan2(dz_, max(0.05, abs(dh))) * (1 if dh >= 0 else -1)))   # pop real: até ~35°
        lat = nariz.cross(UP).normalized(); meio = (sol['Left'] + sol['Right']) / 2
        Rp = Quaternion(lat, pitch).to_matrix().to_4x4()          # + = nose sobe (lat = nariz × cima)
        Msk = Matrix.Translation(meio) @ Rp @ Matrix.Translation(-Vector((0, 0, TOPO))) @ Matrix.Translation(Vector((-meio0.x, -meio0.y, -(CHAO + Z_RODA)))) @ SK_BASE
        Msk = Matrix.Translation(meio - (Msk @ M0.inverted() @ (SK_C + Vector((0, 0, TOPO))))) @ Msk
    _pe_solido()
    if not PE_GUIA: _calcanhar(); _pe_solido(); _calcanhar()
    DECK = bpy.data.objects['Skating_Board']; SK.matrix_world = Msk; upd()
    XS = corpo_x_obj(DECK); XSHAPE.append((f, XS)) if XS else None
    PE_SH = max(max(v) for v in pe_no_shape(DECK, ((Msk @ M0.inverted()).to_3x3() @ UP).normalized(), -10.0 if PE_GUIA else 0.0).values())
    COLIS.append((f, round(max(v[0] for v in cb.values()) * 1000), round(max(v[0] for v in cl.values()) * 1000), round(PE_SH * 1000)))
    m = bio.medir(); fora = bio.fora(m)
    for l in ('Right', 'Left'):
        tr = torn_real(l)
        if tr < -20 or tr > 35: fora.append((l + '_tornozelo', round(tr, 1), (-20, 35)))
    medidas.append((f, m, fora))
    if globals().get('DEBUG_TORN'): print('DBG fim q', f, round(torn_real('Right'), 1))
    quadros.append({pb.name: (pb.location.copy(), pb.rotation_quaternion.copy()) for pb in P})
    decks.append(Msk)
    trem_pos[f] = {b: PH(b) for b in ('Hips', 'Head', 'LeftHand', 'RightHand', 'LeftFoot', 'RightFoot')}

# QUADRO ISOLADO (15/10): junta fora num quadro só, com os dois vizinhos dentro → salto da conversão; vira a média dos vizinhos.
for f in range(1, N - 1):
    if medidas[f][2] and not medidas[f - 1][2] and not medidas[f + 1][2]:
        qa, qb = quadros[f - 1], quadros[f + 1]; novo = {}
        for n_b in qa:
            ra, rb = qa[n_b][1], qb[n_b][1]
            novo[n_b] = (qa[n_b][0].lerp(qb[n_b][0], 0.5), ra.slerp(rb if ra.dot(rb) >= 0 else -rb, 0.5))
        quadros[f] = novo
        la, ra_, sa = decks[f - 1].decompose(); lb, rb_, sb = decks[f + 1].decompose()
        decks[f] = Matrix.LocRotScale(la.lerp(lb, 0.5), ra_.slerp(rb_, 0.5), sa.lerp(sb, 0.5))
        print("quadro", f, "trocado pela média dos vizinhos:", [x[0] for x in medidas[f][2]])

# SUAVIZAÇÃO (15/10): a correção de colisão mexe a mão em alguns quadros → tremor. Média de 7 quadros (laço: circular) nas
# rotações dos braços, depois mede de novo colisão e posições em TODOS os quadros.
BR = [f"{l}{b}" for l in ('Left', 'Right') for b in ('Shoulder', 'Arm', 'ForeArm', 'Hand')]
for _ in range(2):
    novo = []
    for f in range(N):
        q_ = dict(quadros[f])
        for b in BR:
            ref = quadros[f][b][1]; soma = Quaternion((0, 0, 0, 0)); pes = 0.0
            for k, w in ((-3, 0.25), (-2, 0.5), (-1, 0.8), (0, 1.0), (1, 0.8), (2, 0.5), (3, 0.25)):
                g = (f + k) % N if LACO else min(max(f + k, 0), N - 1)
                qq = quadros[g][b][1].copy()
                if qq.dot(ref) < 0: qq.negate()
                soma = Quaternion((soma.w + qq.w * w, soma.x + qq.x * w, soma.y + qq.y * w, soma.z + qq.z * w)); pes += w
            soma.normalize(); q_[b] = (quadros[f][b][0], soma)
        novo.append(q_)
    quadros = novo
COLIS = []; XSHAPE2 = []
for f in range(N):
    for pb in P:
        if pb.name in quadros[f]: pb.location, pb.rotation_quaternion = quadros[f][pb.name]
    upd()
    cb = colisoes(('braco_Left', 'braco_Right')); cl = colisoes(('perna_Left', 'perna_Right'))
    SK.matrix_world = decks[f]; upd(); _n2 = ((decks[f] @ M0.inverted()).to_3x3() @ UP).normalized()
    _xs = corpo_x_obj(bpy.data.objects['Skating_Board'])
    if _xs: XSHAPE2.append((f, _xs))
    COLIS.append((f, round(max(v[0] for v in cb.values()) * 1000), round(max(v[0] for v in cl.values()) * 1000), round(max(max(v) for v in pe_no_shape(bpy.data.objects['Skating_Board'], _n2, -10.0 if (OFF_Q0 and (not CLIPE.endswith('_Pop') or f > 3)) else 0.0).values()) * 1000)))
    trem_pos[f] = {b: PH(b) for b in ('Hips', 'Head', 'LeftHand', 'RightHand', 'LeftFoot', 'RightFoot')}
    m = bio.medir(); fora = bio.fora(m)
    for l in ('Right', 'Left'):
        tr = torn_real(l)
        if tr < -20 or tr > 35: fora.append((l + '_tornozelo', round(tr, 1), (-20, 35)))
    medidas[f] = (f, m, fora)

for nome in (ACAO, ACAO + '_skate'):
    old = bpy.data.actions.get(nome)
    if old: bpy.data.actions.remove(old)
act = bpy.data.actions.new(ACAO); act.use_fake_user = True; arm.animation_data.action = act
seq = quadros + ([quadros[0]] if LACO else [])
for f, q in enumerate(seq):
    for pb in P:
        if pb.name.endswith('Bind'): continue
        pb.location, pb.rotation_quaternion = q[pb.name]
        pb.keyframe_insert('location', frame=f); pb.keyframe_insert('rotation_quaternion', frame=f)
if SK.animation_data is None: SK.animation_data_create()
SK.animation_data.action = bpy.data.actions.new(ACAO + '_skate'); SK.animation_data.action.use_fake_user = True; SK.rotation_mode = 'QUATERNION'
for f, Mw in enumerate(decks + ([decks[0]] if LACO else [])):
    SK.matrix_world = Mw; SK.keyframe_insert('location', frame=f); SK.keyframe_insert('rotation_quaternion', frame=f); SK.keyframe_insert('scale', frame=f)
sc.frame_start, sc.frame_end = 0, len(seq) - 1; sc.render.fps = 30; sc.frame_set(0); upd()

trem = []
for b in trem_pos[0]:
    acc = [((trem_pos[min(k + 1, N - 1)][b] - trem_pos[k][b]) - (trem_pos[k][b] - trem_pos[max(k - 1, 0)][b])) for k in range(N)]
    for k in range(1, N - 1):
        if min(acc[k].length, acc[k - 1].length, acc[k + 1].length) > 0.004 and acc[k].dot(acc[k - 1]) < 0 and acc[k].dot(acc[k + 1]) < 0: trem.append((b, k))
todas_fora = [(f, k, v, lim) for f, m, fora in medidas for (k, v, lim) in fora]
pior = {}
for f, m, _ in medidas:
    for k, v in m.items():
        if k not in pior or abs(v) > abs(pior[k][0]): pior[k] = (round(v, 1), f)
print(f"{CLIPE} → {ACAO}: {N} q | pés pousados no shape: {len(ajustes)} ajustes, maior {max((abs(x) for x in ajustes), default=0)} mm")
print(Biomecanica.resumo(pior, todas_fora))
print("tremor", len(trem), trem[:6])
print("INTERSEÇÃO corpo×shape (malha, final):", len(XSHAPE2), "quadros", XSHAPE2[:8])
print("COLISÃO (mm, pior por quadro): braços", max(c[1] for c in COLIS), "| pernas", max(c[2] for c in COLIS), "| PÉ×SHAPE/CHÃO", max(c[3] for c in COLIS), [c[0] for c in COLIS if c[3] > 1][:12], "| quadros com braço > 3 mm:", [c[0] for c in COLIS if c[1] > 3][:12], "| pernas > 3 mm:", [c[0] for c in COLIS if c[2] > 3][:12])
print("tornozelos (+ ponta p/ baixo) esq", [round(m['Left_tornozelo']) for f, m, _ in medidas][::max(1, N // 8)], "dir", [round(m['Right_tornozelo']) for f, m, _ in medidas][::max(1, N // 8)])
bpy.ops.wm.save_mainfile(filepath=bpy.data.filepath); print("salvo")
