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
# 17/10: antes de mexer/salvar — para o player e devolve o boneco ao lugar do arquivo (o player o desloca nos grinds)
import sys as _s
_t = _s.modules.get("_skate_player")
if _t:
    _t.acao = "parado"
    if getattr(_t, "tick", None):
        try: bpy.app.timers.unregister(_t.tick)
        except Exception: pass
from mathutils import Vector as _V
bpy.data.objects["Genies"].location = _V((4.0, 48.09960174560547, 0.0)); bpy.data.objects["Genies"].rotation_euler = (0, 0, 0)
from mathutils import Vector, Matrix, Quaternion
exec(open("D:/Pipa Verse/Pipa-Verse/tools/skate_anim/medir_pes.py", encoding="utf-8").read())
OSSOS = [pb.name for pb in P if not pb.name.endswith('Bind')]
Wi = W.inverted(); FOLGA_OK = 0.0015
_REP0 = {l: ((W @ P[l + 'Foot'].matrix).to_3x3().normalized().inverted() @ (PH(l + 'Leg') - PH(l + 'Foot')).normalized()) for l in ('Left', 'Right')}; TOPO_SH = 0.059; SK_C = Vector((-0.079, -0.023, 0.0))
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
    if q.angle > rad(MAX_SOLA): q = Quaternion(q.axis, rad(MAX_SOLA))                       # no ar a sola gira no máximo 25°
    r = (q.to_matrix() @ Ra).to_4x4(); r.translation = m.translation; P[l + 'Foot'].matrix = r; upd()


# ---- lei do pé: giro em volta da canela (inversão/eversão) ≤ 28° (limite 30°)
_REP = _REP0
def _eixos_pe(l):
    s_ = (PH(l + 'Leg') - PH(l + 'Foot')).normalized(); f_ = (PH(l + 'ToeBase') - PH(l + 'Foot')).normalized()
    return s_, f_, (W @ P[l + 'Foot'].matrix).to_3x3().normalized()
def inversao(l):
    s_, f_, R_ = _eixos_pe(l); s0 = R_ @ _REP[l]; lat = f_.cross(s0).normalized()
    return math.degrees(math.asin(max(-1.0, min(1.0, s_.dot(lat)))))
def limitar_inversao(l, lim=28.0):
    """Gira o pé em volta do próprio comprimento (pivô no tornozelo) até o giro em volta da canela ficar ≤ lim."""
    for _ in range(12):
        v = inversao(l)
        if abs(v) <= lim: return
        f_ = (PH(l + 'ToeBase') - PH(l + 'Foot')).normalized(); Ra = (W @ P[l + 'Foot'].matrix).to_3x3().normalized()
        melhor = None
        for sg in (1, -1):
            q = Quaternion(f_, rad(sg * min(10.0, abs(v) - lim + 1.0))); manter_pe(l, q.to_matrix() @ Ra)
            if abs(inversao(l)) < abs(v): melhor = sg; break
            manter_pe(l, Ra)
        if melhor is None: return


LONGE = 0.08; MAX_SOLA = 180.0
PES_NO_SHAPE = globals().get('PES_NO_SHAPE', False)   # chão/grind: os dois pés têm que estar em cima do shape


def tornozelo_final(l):
    """Tornozelo além de −19° no fim do quadro: o calcanhar sobe girando em volta da bola do pé (que fica no shape)."""
    for _ in range(20):
        dd = torn_real(l)
        if dd >= -19.0: return
        ponta = PH(l + 'ToeBase'); fp = (W @ P[l + 'Foot'].matrix).to_3x3().normalized()
        eixo = (PH(l + 'Leg') - PH(l + 'Foot')).cross(PH(l + 'ToeBase') - PH(l + 'Foot')).normalized(); feito = False
        for sg in (1, -1):
            antes_ = {o: P[o].matrix.copy() for o in (l + 'UpLeg', l + 'Leg', l + 'Foot')}
            q = Quaternion(eixo, rad(sg * 2.0)); ik2(l + 'UpLeg', l + 'Leg', l + 'Foot', ponta - q @ (ponta - PH(l + 'Foot')), polo(l)); manter_pe(l, q.to_matrix() @ fp)
            if torn_real(l) > dd: feito = True; break
            for o in antes_: P[o].matrix = antes_[o]; upd()
        if not feito: return


def colocar_pe(l):
    """Colocação direta do pé no shape (17/10, 2ª versão): sola no plano do shape + calcanhar levantado em volta da bola só o
    que o tornozelo exige (≤ −17°) + meio do pé a ≤ 2 cm da linha do meio do shape + vértice mais baixo da sola a 1 mm do
    plano de cima. Repete até as três coisas fecharem juntas; o quadril desce se a perna não alcança."""
    T = SK.matrix_world @ M0.inverted(); R = T.to_3x3().normalized(); c = T @ SK_C
    Lb = (R @ Vector((1, 0, 0))).normalized(); Fb = (R @ Vector((0, -1, 0))).normalized(); nrm = (R @ Vector((0, 0, 1))).normalized()
    topo = c + nrm * TOPO_SH
    if (PH(l + 'Foot') - UP * ANK0[l] - topo).dot(nrm) > LONGE: return False                    # pé longe do shape (no ar)
    alfa = 0.0; guardado = {pb.name: pb.matrix.copy() for pb in P if not pb.name.endswith('Bind')}
    lim0 = len(bio.fora(bio.medir()))
    for _ in range(10):
        sola_paralela(l); limitar_inversao(l)
        if alfa > 0.0:                                                                           # calcanhar sobe em volta da bola
            ponta = PH(l + 'ToeBase'); dirp = (PH(l + 'ToeBase') - PH(l + 'Foot')); eixo = nrm.cross(dirp).normalized()
            q = Quaternion(eixo, rad(alfa)); fp = (W @ P[l + 'Foot'].matrix).to_3x3().normalized()
            for sgn in (1, -1):
                qq = Quaternion(eixo, rad(sgn * alfa)); t_novo = ponta - qq @ (ponta - PH(l + 'Foot'))
                if (t_novo - topo).dot(nrm) > (PH(l + 'Foot') - topo).dot(nrm): q = qq; break   # o calcanhar SOBE
            t_novo = ponta - q @ (ponta - PH(l + 'Foot')); rp = q.to_matrix() @ fp
            m_ = P[l + 'Foot'].matrix.copy(); r_ = (Wi.to_3x3() @ rp).to_4x4(); r_.translation = Wi @ t_novo; P[l + 'Foot'].matrix = r_; upd()
        limitar_inversao(l)                                               # o calcanhar também não pode torcer o pé
        rp = (W @ P[l + 'Foot'].matrix).to_3x3().normalized()
        # largura: meio do pé a ≤ 2 cm da linha do meio
        meio = (PH(l + 'Foot') + PH(l + 'ToeBase')) / 2; off = (meio - c).dot(Lb)
        alvo = PH(l + 'Foot') - Lb * (off - max(-0.02, min(0.02, off)))
        # altura: vértice mais baixo da sola (sobre o shape) a 1 mm do plano de cima
        m_ = P[l + 'Foot'].matrix.copy(); m_.translation = Wi @ alvo; P[l + 'Foot'].matrix = m_; upd()
        vs = _malha(); d = []; arv = _bvh_obj(DECK)
        for i_ in _PE[l]:                                                  # altura real do shape embaixo (nose/tail sobem)
            v = vs[i_]; rel = v - c
            if abs(rel.dot(Lb)) > 0.10 or abs(rel.dot(Fb)) > 0.40: continue
            h = arv.ray_cast(v + nrm * 0.30, -nrm, 0.45)
            d.append((v - h[0]).dot(nrm) if h[0] is not None else (v - topo).dot(nrm))
        if d: alvo = alvo - nrm * (min(d) - 0.001)
        for tent in range(12):
            ik2(l + 'UpLeg', l + 'Leg', l + 'Foot', alvo, polo(l)); manter_pe(l, rp)
            falta = (PH(l + 'Foot') - alvo).length
            if falta <= 0.002: break
            mh = P['Hips'].matrix.copy(); mh.translation += Wi.to_3x3() @ (-UP * (falta + 0.002)); P['Hips'].matrix = mh; upd()
        dd = torn_real(l)
        if dd >= -17.5: break
        alfa += (-17.0 - dd)
    if len(bio.fora(bio.medir())) > lim0:                                 # o ajuste quebrou uma junta: desfaz este pé
        for pb in P:
            if pb.name in guardado: pb.matrix = guardado[pb.name]
        upd(); return False
    return True


def assentar_pes():
    outro = {'Left': 'Right', 'Right': 'Left'}
    for _ in range(2):
        for l in ('Left', 'Right'):
            presos = (PH(outro[l] + 'Foot'), (W @ P[outro[l] + 'Foot'].matrix).to_3x3().normalized())
            if colocar_pe(l):                                              # o quadril pode ter descido: o outro pé volta ao lugar
                ik2(outro[l] + 'UpLeg', outro[l] + 'Leg', outro[l] + 'Foot', presos[0], polo(outro[l])); manter_pe(outro[l], presos[1])


def colar_no_chao(): pass


def encostar_normal():
    """Shape anda na própria normal até a menor folga ser 0,8 mm sem nada dentro. Devolve (maior folga, algo dentro)."""
    for _ in range(4):
        fg = [g for g in folga_pe().values() if g is not None]
        dentro = max(v[0] for v in pe_no_shape(DECK, normal_shape(), -10.0).values())
        if dentro > 0.0005: SK.matrix_world = Matrix.Translation(-normal_shape() * (dentro + 0.0008)) @ SK.matrix_world   # pé dentro: shape desce
        elif fg and min(fg) > 0.0012: SK.matrix_world = Matrix.Translation(normal_shape() * (min(fg) - 0.0008)) @ SK.matrix_world   # folga: shape sobe
        else: break
        upd()
    fg = [g for g in folga_pe().values() if g is not None]
    return (max(fg) if fg else 1.0), max(v[0] for v in pe_no_shape(DECK, normal_shape(), -10.0).values()) > 0.0015


def shape_aos_pes():
    """Ar (4ª versão, segura): fica a prancha do clipe APROVADO (nunca entra no corpo) e ela só SOBE na própria normal até
    encostar na sola — o máximo possível sem a malha do corpo cruzar o shape nem o pé entrar nele (busca binária)."""
    base = SK.matrix_world.copy(); n = normal_shape()
    def ok(d):
        SK.matrix_world = Matrix.Translation(n * d) @ base; upd()
        return not corpo_x_obj(DECK) and max(v[0] for v in pe_no_shape(DECK, normal_shape(), -10.0).values()) <= 0.0008
    if not ok(0.0):                                                      # o clipe já atravessa o pé: desce o mínimo até sair
        lo, hi = -0.10, 0.0
        if not ok(lo): SK.matrix_world = base; upd(); return
        for _ in range(8):
            mid = (lo + hi) / 2
            if ok(mid): lo = mid
            else: hi = mid
        SK.matrix_world = Matrix.Translation(n * lo) @ base; upd(); return
    fg = [g for g in folga_pe().values() if g is not None]
    if not fg or min(fg) <= FOLGA_OK: return
    lo, hi = 0.0, min(fg) - 0.0008
    if ok(hi): return
    for _ in range(7):
        mid = (lo + hi) / 2
        if ok(mid): lo = mid
        else: hi = mid
    SK.matrix_world = Matrix.Translation(n * lo) @ base; upd()


def pop_nose():
    """Pop (shape no chão, pé da frente longe): o NOSE sobe até o pé da frente — o shape gira nas rodas de trás e, quando o
    tail bate no chão, passa a girar na ponta do tail (o ponto mais baixo fica no chão). Até 35°."""
    fg = folga_pe(); g = fg.get('Left')
    if g is None or g <= 0.03: return
    T = SK.matrix_world @ M0.inverted(); R = T.to_3x3().normalized(); c = T @ SK_C
    Fb = (R @ Vector((0, -1, 0))).normalized(); nrm = (R @ Vector((0, 0, 1))).normalized(); Lb = Fb.cross(nrm).normalized()
    piv = c - Fb * 0.22; z0 = min((SK.matrix_world @ p).z for p in pontos_shape())
    base = SK.matrix_world.copy(); melhor = (g, base)
    for ang in range(2, 36, 2):
        for sg in (1, -1):
            M = Matrix.Translation(piv) @ Quaternion(Lb, rad(sg * ang)).to_matrix().to_4x4() @ Matrix.Translation(-piv) @ base
            z = min((M @ p).z for p in pontos_shape()); M = Matrix.Translation(Vector((0, 0, z0 - z))) @ M
            if (M.to_3x3() @ (M0.inverted().to_3x3() @ Vector((0, -1, 0)))).z <= 0: continue        # só nose para cima
            SK.matrix_world = M; upd(); g2 = folga_pe().get('Left')
            if g2 is not None and -0.001 <= g2 < melhor[0]: melhor = (g2, M)
    SK.matrix_world = melhor[1]; upd()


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
        for l in ('Left', 'Right'): limitar_inversao(l)                    # o clipe já vem torcido em alguns quadros
        if gi <= f <= gf: pass                                            # shape girando no flip: livre
        elif no_chao() and not any(g is not None and g > 0.10 for g in folga_pe().values()):
            fg0 = [g for g in folga_pe().values() if g is not None]
            if len(fg0) == 2 and min(fg0) > FOLGA_OK and min(fg0) < 0.05:     # os dois pés acima: o corpo inteiro desce (pernas iguais)
                mh = P['Hips'].matrix.copy(); mh.translation += Wi.to_3x3() @ (-normal_shape() * (min(fg0) - 0.0008)); P['Hips'].matrix = mh; upd()
            pop_nose(); LONGE = 0.12; assentar_pes(); LONGE = 0.08
            for _ in range(50):                                           # pé cruzando a borda do shape: sobe 1 mm até sair (máx. 5 cm)
                xs = [k for k in corpo_x_obj(DECK) if k.startswith('perna')]
                if not xs: break
                for k in xs: l_ = k.split('_')[1]; pe_ao_alvo(l_, PH(l_ + 'Foot') + normal_shape() * 0.001)
        else:
            antes_sk = SK.matrix_world.copy(); shape_aos_pes()

            z = min((SK.matrix_world @ p_).z for p_ in pontos_shape())
            if z < CHAO: SK.matrix_world = Matrix.Translation(Vector((0, 0, CHAO - z))) @ SK.matrix_world; upd()
            if max(v[0] for v in pe_no_shape(DECK, normal_shape(), -10.0).values()) > 0.0015:   # a inclinação piorou: só sobe
                SK.matrix_world = antes_sk; upd()
                fg = [g for g in folga_pe().values() if g is not None]
                if fg and min(fg) > FOLGA_OK: SK.matrix_world = Matrix.Translation(normal_shape() * (min(fg) - 0.0008)) @ SK.matrix_world; upd()
            for _ in range(50):                                           # ainda cruzando (o shape não pode descer mais): o pé sobe 1 mm
                xs = [k for k in corpo_x_obj(DECK) if k.startswith('perna')]
                if not xs: break
                for k in xs: l_ = k.split('_')[1]; pe_ao_alvo(l_, PH(l_ + 'Foot') + normal_shape() * 0.001)

        for l in ('Left', 'Right'): limitar_inversao(l); tornozelo_final(l)  # último passo: nada depois mexe na canela
        for _ in range(30):                                               # e nada da perna cruzando o shape: o pé sobe 1 mm
            xs = [k for k in corpo_x_obj(DECK) if k.startswith('perna')]
            if not xs: break
            for k in xs: l_ = k.split('_')[1]; pe_ao_alvo(l_, PH(l_ + 'Foot') + normal_shape() * 0.001)
        for pb in P:
            if pb.name.endswith('Bind'): continue
            pb.keyframe_insert('location', frame=f); pb.keyframe_insert('rotation_quaternion', frame=f)
        SK.keyframe_insert('location', frame=f); SK.keyframe_insert('rotation_quaternion', frame=f)
    for f in range(n):                                                    # confere tudo de novo, já gravado
        sc.frame_set(f); upd()
        if not (gi <= f <= gf):
            for l, g in folga_pe().items():
                if g is not None and g > 0.003: ruins.append((f, l[0], round(g * 1000)))
                if g is None and PES_NO_SHAPE: ruins.append((f, l[0], "FORA DO SHAPE"))
        pp = pe_no_shape(DECK, normal_shape(), -10.0)
        if max(v[0] for v in pp.values()) > 0.0015: dentro.append((f, round(max(v[0] for v in pp.values()) * 1000)))
        xs = corpo_x_obj(DECK)
        if xs: xsh.append((f, xs))
        fo = bio.fora(bio.medir())
        for l in ('Left', 'Right'):
            if abs(inversao(l)) > 30.0: fo.append((l + '_inversao', round(inversao(l)), (-30, 30)))
        if fo: fora_t.append((f, fo[:2]))
    print(f"{nome}: {n} q | pé solto >3 mm: {len(ruins)} {ruins[:6]} | pé dentro do shape >1,5 mm: {len(dentro)} {dentro[:4]} | corpo×shape: {len(xsh)} {xsh[:4]} | biomecânica fora: {len(fora_t)} {fora_t[:2]}")
bpy.ops.wm.save_mainfile(filepath=bpy.data.filepath)
