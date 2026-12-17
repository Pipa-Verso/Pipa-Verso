# 17/10/2026 — LEI DO EDUARDO: "os pés não estão encostando no shape, você não pode permitir isso". Em TODO quadro, pé que está
# sobre o shape encosta nele (folga ≤ 1,5 mm na malha, sem entrar):
#  • shape no chão (andar, manual, grind, pouso): o pé desce até o shape (IK, o pé mantém a rotação); se a perna não alcança,
#    o quadril desce o que falta e os dois pés refazem o IK;
#  • shape fora do chão (pop e voo do ollie e das manobras): o SHAPE vai até os pés — sobe na normal até encostar no pé mais
#    baixo e inclina no eixo lateral (pivô no pé que já encostou) até encostar no outro; nos quadros em que o shape está girando
#    no flip/shove-it (act['giro_ini']..['giro_fim']) ele fica livre.
# Depois confere em todos os quadros: folga, pé dentro do shape, corpo×shape e biomecânica. A versão anterior de cada ação
# fica como <acao>_ANTES_PES (e _ANTES_PES_skate).
# Uso: ACOES_PES = [...] → exec
import bpy, math
from mathutils import Vector, Matrix, Quaternion
exec(open("D:/Pipa Verse/Pipa-Verse/tools/skate_anim/medir_pes.py", encoding="utf-8").read())
OSSOS = [pb.name for pb in P if not pb.name.endswith('Bind')]
Wi = W.inverted(); FOLGA_OK = 0.0015; TOPO_SH = 0.059; SK_C = Vector((-0.079, -0.023, 0.0))
_pts = None


def pontos_shape():
    global _pts
    if _pts is None:
        Mi = SK.matrix_world.inverted()
        _pts = [(Mi @ o.matrix_world) @ Vector(c) for o in SK.children_recursive if o.type == 'MESH' for c in o.bound_box]
    return _pts


def manter_pe(l, rot_pe):
    m_ = P[l + 'Foot'].matrix.copy(); r_ = (Wi.to_3x3() @ rot_pe).to_4x4(); r_.translation = m_.translation; P[l + 'Foot'].matrix = r_; upd()


def polo(l): return PH(l + 'Leg') + (PH(l + 'Leg') - (PH(l + 'UpLeg') + PH(l + 'Foot')) / 2) * 4


def normal_shape(): return ((SK.matrix_world @ M0.inverted()).to_3x3() @ Vector((0, 0, 1))).normalized()


def pe_ao_alvo(l, alvo):
    rp = (W @ P[l + 'Foot'].matrix).to_3x3().normalized(); ik2(l + 'UpLeg', l + 'Leg', l + 'Foot', alvo, polo(l)); manter_pe(l, rp)


def sola_paralela(l):
    """Lei do pé apoiado: a sola fica paralela ao shape (gira só o necessário para a normal da sola virar a normal do shape)."""
    Ra = P[l + 'Foot'].matrix.to_3x3().normalized(); up_a = Wi.to_3x3() @ UP
    sola = (Ra @ RF[l].inverted() @ up_a).normalized(); alvo = (Wi.to_3x3() @ normal_shape()).normalized()
    q = sola.rotation_difference(alvo); m = P[l + 'Foot'].matrix.copy()
    r = (q.to_matrix() @ Ra).to_4x4(); r.translation = m.translation; P[l + 'Foot'].matrix = r; upd()


def calcanhar(l):
    """Tornozelo além do limite com a sola plana (agachado no manual): o calcanhar sobe girando em volta da bola do pé, que fica
    no shape (mesma regra do retarget: −17° de dorsiflexão no máximo; +33° de flexão plantar)."""
    for _ in range(4):
        dd = torn_real(l)
        if -18.0 <= dd <= 34.0: return
        alvo_t = -17.0 if dd < -18.0 else 33.0
        ponta = PH(l + 'ToeBase'); fp = (W @ P[l + 'Foot'].matrix).to_3x3().normalized()
        eixo = (PH(l + 'Leg') - PH(l + 'Foot')).cross(PH(l + 'ToeBase') - PH(l + 'Foot')).normalized()
        feito = False
        for sgn in (1, -1):
            antes_ = {o: P[o].matrix.copy() for o in (l + 'UpLeg', l + 'Leg', l + 'Foot')}
            q = Quaternion(eixo, rad(sgn * (alvo_t - dd))); t_novo = ponta - q @ (ponta - PH(l + 'Foot'))
            ik2(l + 'UpLeg', l + 'Leg', l + 'Foot', t_novo, polo(l)); manter_pe(l, q.to_matrix() @ fp)
            if abs(torn_real(l) - alvo_t) < abs(dd - alvo_t): feito = True; break
            for o in (l + 'UpLeg', l + 'Leg', l + 'Foot'): P[o].matrix = antes_[o]; upd()
        if not feito: return


def centrar_pe(l):
    """Pé em cima do shape de verdade: o meio do pé (tornozelo–bola) vai para a linha do meio da largura do shape (±2 cm),
    andando só na largura do shape (o pé não gira). Só para pé perto do shape (até 25 cm de lado e 8 cm acima do topo)."""
    T = SK.matrix_world @ M0.inverted(); R = T.to_3x3().normalized(); c = T @ SK_C
    Lb = (R @ Vector((1, 0, 0))).normalized(); nrm = (R @ Vector((0, 0, 1))).normalized()
    meio = (PH(l + 'Foot') + PH(l + 'ToeBase')) / 2; off = (meio - c).dot(Lb)
    alto = (PH(l + 'Foot') - UP * ANK0[l] - (c + nrm * TOPO_SH)).dot(nrm)
    if abs(off) > 0.25 or alto > 0.08 or abs(off) <= 0.02: return
    pe_ao_alvo(l, PH(l + 'Foot') - Lb * (off - math.copysign(0.02, off)))


def assentar_pes():
    """Ordem: sola paralela ao shape → calcanhar (limite do tornozelo) → centraliza na largura (o giro do pé muda o meio dele)."""
    for l in ('Left', 'Right'):
        T = SK.matrix_world @ M0.inverted(); c = T @ SK_C; nrm = (T.to_3x3().normalized() @ Vector((0, 0, 1))).normalized()
        if (PH(l + 'Foot') - UP * ANK0[l] - (c + nrm * TOPO_SH)).dot(nrm) > 0.08: continue        # pé longe do shape (no ar)
        sola_paralela(l); calcanhar(l)
        for _ in range(3): centrar_pe(l)


def colar_no_chao():
    """Shape no chão: os pés descem até o shape; o quadril desce se a perna não alcança."""
    for _ in range(6):
        fg = folga_pe(); nrm = normal_shape(); falta = {}
        for l, g in fg.items():
            if g is None or g <= FOLGA_OK: continue
            l_ = l; alvo = PH(l_ + 'Foot') - nrm * (g - 0.0008)
            pe_ao_alvo(l_, alvo)
        fg2 = folga_pe()
        resto = max([g for g in fg2.values() if g is not None] + [0.0])
        if resto <= FOLGA_OK: return
        # perna curta: quadril desce o que falta (pés presos onde estão)
        presos = {l: (PH(l + 'Foot'), (W @ P[l + 'Foot'].matrix).to_3x3().normalized()) for l in ('Left', 'Right')}
        mh = P['Hips'].matrix.copy(); mh.translation += Wi.to_3x3() @ (-UP * (resto + 0.001)); P['Hips'].matrix = mh; upd()
        for l in ('Left', 'Right'):
            ik2(l + 'UpLeg', l + 'Leg', l + 'Foot', presos[l][0], polo(l)); manter_pe(l, presos[l][1])


def shape_aos_pes():
    """Shape fora do chão: sobe até o pé mais baixo e inclina no eixo lateral até o outro pé."""
    for _ in range(4):
        fg = {l: g for l, g in folga_pe().items() if g is not None}
        if not fg or max(fg.values()) <= FOLGA_OK: return
        nrm = normal_shape(); g0 = min(fg.values())
        if g0 > FOLGA_OK:
            SK.matrix_world = Matrix.Translation(nrm * (g0 - 0.0008)) @ SK.matrix_world; upd(); continue
        if len(fg) < 2: return
        perto = min(fg, key=fg.get); longe = max(fg, key=fg.get)
        T = SK.matrix_world @ M0.inverted(); F = (T.to_3x3() @ Vector((0, -1, 0))).normalized(); L = F.cross(nrm).normalized()
        piv = PH(perto + 'Foot') - UP * ANK0[perto]; alvo = PH(longe + 'Foot') - UP * ANK0[longe]
        dist = (alvo - piv).dot(F)
        if abs(dist) < 0.05: return
        ang = math.atan2(fg[longe] - 0.0008, abs(dist)) * (1 if dist > 0 else -1)
        for sg in (1, -1):
            antes = SK.matrix_world.copy()
            SK.matrix_world = Matrix.Translation(piv) @ Quaternion(L, sg * ang).to_matrix().to_4x4() @ Matrix.Translation(-piv) @ antes; upd()
            g2 = folga_pe().get(longe)
            if g2 is not None and g2 < fg[longe]: break
            SK.matrix_world = antes; upd()


def no_chao():
    z0 = min((SK.matrix_world @ p).z for p in pontos_shape())
    return z0 <= CHAO + 0.006


for nome in ACOES_PES:
    a = bpy.data.actions.get(nome); b = bpy.data.actions.get(nome + "_skate")
    if not a or not b: print(nome, "não existe"); continue
    for x, suf in ((a, ""), (b, "_skate")):
        nm = nome + "_ANTES_PES" + suf
        if not bpy.data.actions.get(nm): c = x.copy(); c.name = nm; c.use_fake_user = True
    G.animation_data.action = a; SK.animation_data.action = b; n = int(a.frame_range[1]) + 1
    gi, gf = a.get('giro_ini', -1), a.get('giro_fim', -2)
    ruins = []; fora_t = []; dentro = []; xsh = []
    for f in range(n):
        sc.frame_set(f); upd()
        if gi <= f <= gf: pass                                            # shape girando no flip: livre
        elif no_chao():
            assentar_pes(); colar_no_chao()
            for _ in range(8):                                            # a sola cruza o côncavo entre vértices: o pé sobe 1 mm
                xs = [k for k in corpo_x_obj(DECK) if k.startswith('perna')]
                if not xs: break
                for k in xs: l_ = k.split('_')[1]; pe_ao_alvo(l_, PH(l_ + 'Foot') + normal_shape() * 0.001)
        else:
            antes_sk = SK.matrix_world.copy(); shape_aos_pes(); assentar_pes()
            if max(v[0] for v in pe_no_shape(DECK, normal_shape(), -10.0).values()) > 0.0015:   # a inclinação piorou: só sobe
                SK.matrix_world = antes_sk; upd()
                fg = [g for g in folga_pe().values() if g is not None]
                if fg and min(fg) > FOLGA_OK: SK.matrix_world = Matrix.Translation(normal_shape() * (min(fg) - 0.0008)) @ SK.matrix_world; upd()
            for _ in range(20):                                           # nada da malha do corpo dentro do shape: o shape desce 1 mm
                if not corpo_x_obj(DECK) and max(v[0] for v in pe_no_shape(DECK, normal_shape(), -10.0).values()) <= 0.0008: break
                SK.matrix_world = Matrix.Translation(-normal_shape() * 0.001) @ SK.matrix_world; upd()
        for pb in P:
            if pb.name.endswith('Bind'): continue
            pb.keyframe_insert('location', frame=f); pb.keyframe_insert('rotation_quaternion', frame=f)
        SK.keyframe_insert('location', frame=f); SK.keyframe_insert('rotation_quaternion', frame=f)
    for f in range(n):                                                    # confere tudo de novo, já gravado
        sc.frame_set(f); upd()
        if not (gi <= f <= gf):
            for l, g in folga_pe().items():
                if g is not None and g > 0.003: ruins.append((f, l[0], round(g * 1000)))
        pp = pe_no_shape(DECK, normal_shape(), -10.0)
        if max(v[0] for v in pp.values()) > 0.0015: dentro.append((f, round(max(v[0] for v in pp.values()) * 1000)))
        xs = corpo_x_obj(DECK)
        if xs: xsh.append((f, xs))
        fo = bio.fora(bio.medir())
        if fo: fora_t.append((f, fo[:2]))
    print(f"{nome}: {n} q | pé solto >3 mm: {len(ruins)} {ruins[:6]} | pé dentro do shape >1,5 mm: {len(dentro)} {dentro[:4]} | corpo×shape: {len(xsh)} | biomecânica fora: {len(fora_t)} {fora_t[:2]}")
bpy.ops.wm.save_mainfile(filepath=bpy.data.filepath)
