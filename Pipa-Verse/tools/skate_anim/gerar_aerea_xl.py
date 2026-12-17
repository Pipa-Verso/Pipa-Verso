# 18/10/2026 — MANOBRAS AÉREAS com o CORPO DO SKATER XL de cada manobra (sk_trick_<x>: Pop/Loop/Release/Extend extraídos do jogo,
# no tempo do voo do jogo) e o SHAPE calculado (no Skater XL a prancha gira por física — o osso da prancha dos clipes fica parado —
# então o giro tem que ser calculado). Duas etapas (GERAR_ETAPA):
#  'corpo': copia sk_trick_<x> → xl_t_<x>; suaviza as emendas das fases (tremor no q3/q14 do lote de 17/10) no tronco/braços/cabeça;
#           q0–3 (pop): pés colados no shape do ollie novo (tail girando no chão, nunca dentro); q14+ (pouso): shape no chão
#           debaixo dos pés (mesmo lugar dos pés no shape do quadro 0) e pés colados por IK. Impossible: a perna da frente SOBE
#           (q4–12) para o shape dar a volta. Depois: destorcer_pernas (comprimento + torção).
#  'shape': q0–3 shape do pop; q11–13 (pegada) shape encaixado debaixo dos dois pés e encostado (1 mm); q4–10 o shape vai do pop
#           à pegada girando (flip/shove-it/impossible) e fica na posição MAIS PERTO do caminho em que nenhum vértice cruza o corpo
#           (+1,2 cm) nem o chão (busca em baixo/frente/lado); 180/bigspin: corpo e shape giram juntos na vertical.
# Grava vm_<x> (+ _skate), 'livre' = [4, 10] (pés soltos de propósito no giro).
import bpy, math
exec(open("D:/Pipa Verse/Pipa-Verse/tools/skate_anim/colar_pes.py", encoding="utf-8").read().split("\nfor nome in ACOES_PES:")[0])
from mathutils import Matrix, Vector, Quaternion
from mathutils.bvhtree import BVHTree
G.location = Vector((4.0, 48.09960174560547, 0.0)); G.rotation_euler = (0, 0, 0); upd(); G0 = G.matrix_world.copy()
MS = [o for o in SK.children_recursive if o.type == 'MESH']
GIROS = {"kickflip": (-360, 0, 0, 0), "heelflip": (360, 0, 0, 0), "pop_shove_it": (0, 180, 0, 0), "shove_360": (0, 360, 0, 0),
         "varial_kickflip": (-360, 180, 0, 0), "varial_heelflip": (360, -180, 0, 0), "hardflip": (-360, -180, 0, 0),
         "inward_heelflip": (360, 180, 0, 0), "tre_flip": (-360, 360, 0, 0), "laser_flip": (360, -360, 0, 0),
         "double_kickflip": (-720, 0, 0, 0), "impossible": (0, 0, 360, 0), "nollie": (0, 0, 0, 0),
         "fs_180": (0, -180, 0, -180), "bs_180": (0, 180, 0, 180), "bigspin": (0, 360, 0, 180)}
QUAIS = globals().get("AEREAS") or list(GIROS)
ETAPA = globals().get("GERAR_ETAPA", "corpo")
CEN = Vector((-0.079, -0.008, 0.03)); GIRO0, GIRO1, AR0, AR1 = 4, 11, 3, 14
PERNA = ('UpLeg', 'Leg', 'Foot', 'ToeBase')
OSSOS = [pb.name for pb in P if not pb.name.endswith('Bind')]


def fcs(a):
    """F-curves da ação (Blender 4.4+: ações em camadas → channelbag do slot)."""
    out = []
    for ly in a.layers:
        for st in ly.strips:
            for cb in st.channelbags: out += list(cb.fcurves)
    return out


def tirar_fc(a, fc):
    for ly in a.layers:
        for st in ly.strips:
            for cb in st.channelbags:
                if fc in list(cb.fcurves): cb.fcurves.remove(fc); return


def ss(x): x = max(0.0, min(1.0, x)); return x * x * (3 - 2 * x)


# malha do shape no espaço do objeto Skate
dg = bpy.context.evaluated_depsgraph_get(); VLOC = []; DPOL = []
SK.animation_data.action = bpy.data.actions['xl_ollie_v2_skate']; sc.frame_set(0); upd(); _Ski = SK.matrix_world.inverted()
for o in MS:
    ev = o.evaluated_get(dg); me = ev.to_mesh(); k = len(VLOC)
    VLOC += [_Ski @ (o.matrix_world @ v.co) for v in me.vertices]; DPOL += [tuple(k + i for i in p.vertices) for p in me.polygons]; ev.to_mesh_clear()
# pés no shape (quadro 0 do ollie novo): posição/giro do tornozelo no espaço do shape
G.animation_data.action = bpy.data.actions['xl_ollie_v2']; sc.frame_set(0); upd()
T00 = SK.matrix_world @ M0.inverted(); REL = {l: T00.inverted() @ (W @ P[l + 'Foot'].matrix) for l in ('Left', 'Right')}
_nose = (T00.to_3x3() @ Vector((0, -1, 0)))
FR, TR = ('Left', 'Right') if (PH('LeftFoot') - PH('RightFoot')).dot(_nose) > 0 else ('Right', 'Left')
R180 = Matrix.Translation(CEN) @ Matrix.Rotation(math.pi, 4, 'Z') @ Matrix.Translation(-CEN)     # shape virado (espaço do shape)


def zmin(M): return min((M @ v).z for v in VLOC)
def cruza(M, corpo): return bool(BVHTree.FromPolygons([M @ v for v in VLOC], DPOL).overlap(corpo))
def deck_M(T): return T @ M0                                                  # T (espaço do shape → mundo) → matriz do objeto Skate


def folga_l(l, nrm):
    vs = _malha(); arv = _bvh_obj(DECK); menor = None; sobre = 0
    for i in _PE[l]:
        v = vs[i]; h = arv.ray_cast(v + nrm * 0.002, -nrm, 0.25)
        if h[0] is None: continue
        sobre += 1; d = (v - h[0]).dot(nrm); menor = d if menor is None or d < menor else menor
    return menor if sobre >= 10 else None


def encaixe(rel):
    """Shape (espaço→mundo) que põe os pontos rel dos tornozelos onde estão os tornozelos agora; normal = média das solas."""
    af, ab = PH(FR + 'Foot'), PH(TR + 'Foot'); lf, lb = rel[FR].translation, rel[TR].translation
    up = Vector((0, 0, 0))
    for l in (FR, TR):
        Ra = P[l + 'Foot'].matrix.to_3x3().normalized(); up += (W.to_3x3() @ (Ra @ RF[l].inverted() @ (Wi.to_3x3() @ UP))).normalized()
    def base(x, n):
        x = x.normalized(); z = (n - x * n.dot(x)).normalized(); return Matrix((x, z.cross(x), z)).transposed()
    nl = (rel[FR].to_3x3() @ Vector((0, 0, 1)) * 0 + Vector((0, 0, 1)))
    R = base(af - ab, up.normalized()) @ base(lf - lb, nl).transposed()
    t = (af + ab) / 2 - R @ ((lf + lb) / 2)
    T = R.to_4x4(); T.translation = t; return T


def no_chao(T):
    """Mesmo yaw, shape reto (normal para cima), vértice mais baixo no chão."""
    F = T.to_3x3() @ Vector((0, -1, 0)); F.z = 0; F.normalize(); z = Vector((0, 0, 1)); y = -F; x = y.cross(z)
    R = Matrix((x, y, z)).transposed(); c = T @ CEN; Tn = R.to_4x4(); Tn.translation = c - R @ CEN
    M = deck_M(Tn); return Matrix.Translation(Vector((0, 0, CHAO + 0.0003 - zmin(M)))) @ Tn


def colar(l, alvo):
    ik2(l + 'UpLeg', l + 'Leg', l + 'Foot', alvo.translation, polo(l)); manter_pe(l, alvo.to_3x3().normalized())
    return (PH(l + 'Foot') - alvo.translation).length


def colar_dois(T, rel):
    for _ in range(10):
        pior = max(colar(l, T @ rel[l]) for l in (FR, TR))
        if pior <= 0.002: return pior
        mh = P['Hips'].matrix.copy(); mh.translation += Wi.to_3x3() @ (-UP * (pior + 0.002)); P['Hips'].matrix = mh; upd()
    return pior


def encostar_pes(nrm):
    for l in (FR, TR):
        for _ in range(5):
            g = folga_l(l, nrm)
            if g is None or abs(g - 0.001) < 0.0006: break
            pe_ao_alvo(l, PH(l + 'Foot') - nrm * (g - 0.001))
        limitar_inversao(l)
        for _ in range(3):
            g = folga_l(l, nrm)
            if g is None or abs(g - 0.001) < 0.0006: break
            pe_ao_alvo(l, PH(l + 'Foot') - nrm * (g - 0.001))
    for _ in range(40):
        xs = {k.split('_')[1] for k in corpo_x_obj(DECK) if k.startswith('perna')}
        for o in MS[1:]: xs |= {k.split('_')[1] for k in corpo_x_obj(o) if k.startswith('perna')}
        if not xs: break
        for l_ in xs: pe_ao_alvo(l_, PH(l_ + 'Foot') + nrm * 0.001)


def pop_T(f, nollie, hxy):
    """Shape do pop (q0–3) do ollie/nollie novo, levado para debaixo deste corpo (diferença do quadril no chão)."""
    b = bpy.data.actions['xl_nollie_v2_skate' if nollie else 'xl_ollie_v2_skate']; a = bpy.data.actions['xl_nollie_v2' if nollie else 'xl_ollie_v2']
    ga, sa = G.animation_data.action, SK.animation_data.action
    G.animation_data.action = a; SK.animation_data.action = b; sc.frame_set(f); upd(); h = PH('Hips'); M = SK.matrix_world.copy()
    G.animation_data.action = ga; SK.animation_data.action = sa; sc.frame_set(f); upd()
    return Matrix.Translation(Vector((hxy.x - h.x, hxy.y - h.y, 0))) @ M @ M0.inverted()


for nome in QUAIS:
    gx, gy, gz, gw = GIROS[nome]; gy = gy - gw; vira = (abs(gy) % 360) == 180; nollie = nome == 'nollie'; ROT = bool(gx or gy or gz)
    relp = {l: (R180 @ REL[l]) if vira else REL[l] for l in REL}               # pés no shape depois da pegada
    corpo_n = "xl_t_" + nome
    if ETAPA == "corpo":
        src = bpy.data.actions["sk_trick_" + nome]
        if bpy.data.actions.get(corpo_n): bpy.data.actions.remove(bpy.data.actions[corpo_n])
        a = src.copy(); a.name = corpo_n; a.use_fake_user = True
        for fc in fcs(a):                                                      # sem chaves velhas dos *Bind (o destorcer refaz)
            if 'Bind"]' in fc.data_path: tirar_fc(a, fc)
        N = int(a.frame_range[1]) + 1
        G.matrix_world = G0; G.animation_data.action = a; SK.animation_data.action = None
        # 1) emendas sem tremor: tronco/braços/cabeça/quadril suavizados (1-2-1, duas passadas)
        for fc in fcs(a):
            if not fc.data_path.startswith('pose.bones'): continue
            osso = fc.data_path.split('"')[1]
            if any(osso.startswith(s + p) for s in ('Left', 'Right') for p in PERNA): continue
            braco = any(k in osso for k in ('Shoulder', 'Arm', 'Hand'))
            for _ in range(5 if (braco and gw) else 2):                       # 180/bigspin: o braço do clipe chicoteia junto com o giro
                vs = [fc.evaluate(f) for f in range(N)]
                for f in range(1, N - 1): fc.keyframe_points.insert(f, (vs[f - 1] + 2 * vs[f] + vs[f + 1]) / 4, options={'FAST'})
            fc.update()
        # pouso: shape debaixo dos pés, mas SUAVE no tempo (σ 2 quadros) — nem pulando com o pé, nem travado com o corpo girando
        fit = {}
        for f in range(AR1, N):
            sc.frame_set(f); G.matrix_world = G0; upd(); fit[f] = encaixe(relp)
        T_pouso = {}
        qs_ = [fit[f].to_quaternion() for f in range(AR1, N)]
        for i in range(1, len(qs_)):
            if qs_[i].dot(qs_[i - 1]) < 0: qs_[i] = -qs_[i]
        for i, f in enumerate(range(AR1, N)):
            w = [math.exp(-0.5 * ((k - i) / 2.0) ** 2) for k in range(len(qs_))]; t_ = sum(w)
            q = Quaternion([sum(qs_[k][j] * w[k] for k in range(len(qs_))) / t_ for j in range(4)]); q.normalize()
            tr_ = sum((fit[AR1 + k].translation * (w[k] / t_) for k in range(len(qs_))), Vector((0, 0, 0)))
            Tm = q.to_matrix().to_4x4(); Tm.translation = tr_; T_pouso[f] = no_chao(Tm)
        info = []
        xs_ = bpy.data.actions.get(corpo_n + "_skate")
        if xs_: bpy.data.actions.remove(xs_)
        xs_ = bpy.data.actions.new(corpo_n + "_skate"); xs_.use_fake_user = True
        for f in range(N):
            sc.frame_set(f); G.matrix_world = G0; upd(); h = PH('Hips'); T = None
            if f <= 3:
                T = pop_T(f, nollie, h); SK.matrix_world = deck_M(T); upd(); falta = colar_dois(T, REL); encostar_pes(normal_shape())
            elif f >= AR1:                                                     # pousou: shape PARADO no chão (o do quadro do pouso), pés presos nele
                T = T_pouso[f]; SK.matrix_world = deck_M(T); upd(); falta = colar_dois(T, relp); encostar_pes(normal_shape())
            elif nome == 'impossible' and GIRO0 <= f <= 12:
                s_ = math.sin(math.pi * (f - GIRO0) / (12 - GIRO0)); fw = (PH(FR + 'Foot') - PH(TR + 'Foot')); fw.z = 0; fw.normalize()
                rp = (W @ P[FR + 'Foot'].matrix).to_3x3().normalized()
                ik2(FR + 'UpLeg', FR + 'Leg', FR + 'Foot', PH(FR + 'Foot') + UP * (0.16 * s_) + fw * (0.06 * s_), polo(FR)); manter_pe(FR, rp); falta = 0.0
            else: falta = 0.0
            if T is None: T = encaixe(REL); SK.matrix_world = deck_M(T); upd()
            SK.animation_data.action = xs_; SK.matrix_world = deck_M(T)       # shape de cada quadro guardado (o pop não pode ser recalculado depois)
            SK.keyframe_insert('location', frame=f); SK.keyframe_insert('rotation_quaternion', frame=f); SK.animation_data.action = None
            info.append(round(falta * 1000))
            for n in OSSOS:
                P[n].keyframe_insert('location', frame=f); P[n].keyframe_insert('rotation_quaternion', frame=f)
        # emendas sem tranco (pop→ar no q3/4 e ar→pouso no q13/14): quadril suavizado no tempo; pés das emendas em transição
        hl = []; hr = []; pes = {l: [] for l in (FR, TR)}
        for f in range(N):
            sc.frame_set(f); G.matrix_world = G0; upd()
            hl.append(P['Hips'].location.copy()); q = P['Hips'].rotation_quaternion.copy()
            if hr and q.dot(hr[-1]) < 0: q = -q
            hr.append(q)
            for l in pes: pes[l].append((PH(l + 'Foot'), (W @ P[l + 'Foot'].matrix).to_3x3().normalized()))
        def gss(f, sg=1.3):
            w = [math.exp(-0.5 * ((k - f) / sg) ** 2) for k in range(N)]; t = sum(w)
            lo = sum((hl[k] * (w[k] / t) for k in range(N)), Vector((0, 0, 0)))
            qq = Quaternion([sum(hr[k][i] * w[k] for k in range(N)) / t for i in range(4)]); qq.normalize(); return lo, qq
        alvo_p = {l: list(pes[l]) for l in pes}
        for l in pes:
            p2, p3 = pes[l][2][0], pes[l][3][0]; v = p3 - p2
            for f, w in ((4, 0.4), (5, 0.75)):
                alvo_p[l][f] = ((p3 + v * (f - 3)).lerp(pes[l][f][0], w), pes[l][3][1].to_quaternion().slerp(pes[l][f][1].to_quaternion(), w).to_matrix())
            pz = pes[l][AR1]
            for f, w in ((8, 0.08), (9, 0.2), (10, 0.35), (11, 0.52), (12, 0.7), (13, 0.86)):
                alvo_p[l][f] = (pes[l][f][0].lerp(pz[0], w), pes[l][f][1].to_quaternion().slerp(pz[1].to_quaternion(), w).to_matrix())
        for f in range(N):
            sc.frame_set(f); G.matrix_world = G0; upd()
            P['Hips'].location, P['Hips'].rotation_quaternion = gss(f); upd()
            for _ in range(2):
                for l in (FR, TR):
                    ik2(l + 'UpLeg', l + 'Leg', l + 'Foot', alvo_p[l][f][0], polo(l)); manter_pe(l, alvo_p[l][f][1])
            for l in ((FR, TR) if GIRO0 <= f < AR1 else ()):                   # (no ar) a transição nunca leva a junta além do limite
                limitar_inversao(l, 28.0)
                for _ in range(20):
                    t_ = torn_real(l)
                    if t_ <= 34.0: break
                    eixo_ = (PH(l + 'Leg') - PH(l + 'Foot')).cross(PH(l + 'ToeBase') - PH(l + 'Foot')).normalized(); fp_ = (W @ P[l + 'Foot'].matrix).to_3x3().normalized()
                    for sg in (1, -1):
                        manter_pe(l, Quaternion(eixo_, rad(sg * 1.5)).to_matrix() @ fp_)
                        if torn_real(l) < t_: break
                        manter_pe(l, fp_)
                tornozelo_final(l)
            for n in ['Hips'] + [l + o for l in (FR, TR) for o in ('UpLeg', 'Leg', 'Foot')]:
                P[n].keyframe_insert('location', frame=f); P[n].keyframe_insert('rotation_quaternion', frame=f)
        if ROT: a['livre'] = [GIRO0, GIRO1 - 1]
        print(f"CORPO {corpo_n}: {N} q | pé até o shape (mm) {info}")
    else:
        a = bpy.data.actions[corpo_n]; N = int(a.frame_range[1]) + 1
        nm = "vm_" + nome
        for x in (nm, nm + "_skate"):
            if bpy.data.actions.get(x): bpy.data.actions.remove(bpy.data.actions[x])
        va = a.copy(); va.name = nm; va.use_fake_user = True; vb = bpy.data.actions.new(nm + "_skate"); vb.use_fake_user = True
        G.matrix_world = G0; G.animation_data.action = va; SK.animation_data.action = None
        # caminho de referência do shape (sem giro): pop → pegada → chão
        Tref = {}
        for f in range(N):
            sc.frame_set(f); G.matrix_world = G0; upd()
            if f <= 3 or f >= AR1:                                             # pop e pouso: o shape gravado na etapa do corpo (os pés foram colados nele)
                SK.animation_data.action = bpy.data.actions[corpo_n + "_skate"]; sc.frame_set(f); upd(); Tref[f] = SK.matrix_world @ M0.inverted()
                SK.animation_data.action = None
            elif False: pass
            else: Tref[f] = encaixe(REL)                                    # no ar: a referência é o shape debaixo dos pés (gira logo abaixo deles)
        # giro do shape em relação ao corpo
        def giro(T, e, sg_imp=1):
            R3 = T.to_3x3().normalized(); c = T @ CEN
            Fb = (R3 @ Vector((0, -1, 0))).normalized(); Nb = (R3 @ Vector((0, 0, 1))).normalized(); Lb = (R3 @ Vector((1, 0, 0))).normalized()
            R = Matrix.Translation(c) @ Matrix.Rotation(math.radians(gy * e), 4, Nb) @ Matrix.Rotation(math.radians(gx * e), 4, Fb) @ Matrix.Translation(-c)
            if gz:
                sc.frame_set(f); G.matrix_world = G0; upd(); pa = (PH(TR + 'Foot') + PH(TR + 'ToeBase')) / 2
                R = Matrix.Translation(pa) @ Matrix.Rotation(math.radians(sg_imp * gz * e), 4, Lb) @ Matrix.Translation(-pa) @ R
            return R @ T
        sg_imp = 1
        if gz:                                                                 # impossible: o sentido em que o nose vai para BAIXO primeiro
            f = 6; Tq = giro(Tref[6], 0.1, 1); sg_imp = 1 if (Tq @ Vector((-0.079, -0.429, 0.05))).z < (Tref[6] @ Vector((-0.079, -0.429, 0.05))).z else -1
        offs = {}; prev = Vector((0, 0, 0)); sem = []
        for f in (range(GIRO0, GIRO1) if ROT else ()):
            sc.frame_set(f); G.matrix_world = G0; upd(); corpo = BVHTree.FromPolygons(_malha(), _POLYS)
            e = ss((f - GIRO0) / (GIRO1 - GIRO0)); T = giro(Tref[f], e, sg_imp); M = deck_M(T)
            Fh = T.to_3x3() @ Vector((0, -1, 0)); Fh.z = 0; Fh.normalize(); Lh = Fh.cross(UP)
            cand = []
            for ia in range(0, 31):
                for ib in range(-4, 5):
                    for ic in range(-4, 5):
                        o = Vector((0, 0, -0.015 * ia)) + Fh * (0.05 * ib) + Lh * (0.05 * ic)
                        cand.append((0.015 * ia + 1.5 * 0.05 * (abs(ib) + abs(ic)) + 2.0 * (o - prev).length, o))
            cand.sort(key=lambda x: x[0]); achou = None
            for _, o in cand:
                Mo = Matrix.Translation(o) @ M
                if zmin(Mo) < CHAO + 0.0005: continue
                mg = o + (o.normalized() * 0.012 if o.length > 1e-6 else Vector((0, 0, 0)))
                if cruza(Mo, corpo) or cruza(Matrix.Translation(mg) @ M, corpo): continue
                achou = mg if zmin(Matrix.Translation(mg) @ M) >= CHAO + 0.0005 else o; break
            if achou is None: sem.append(f); achou = prev
            offs[f] = achou; prev = achou
        # grava
        longe = []
        for f in range(N):
            sc.frame_set(f); G.matrix_world = G0; upd()
            if f < GIRO0: M = deck_M(Tref[f])
            elif f < GIRO1 and not ROT: M = deck_M(Tref[f])
            elif f < GIRO1: e = ss((f - GIRO0) / (GIRO1 - GIRO0)); M = Matrix.Translation(offs[f]) @ deck_M(giro(Tref[f], e, sg_imp))
            elif f < AR1: M = deck_M(giro(Tref[f], 1.0, sg_imp) if not vira else Tref[f] @ R180)
            else: M = deck_M(Tref[f] if not vira else Tref[f])
            if not ROT and GIRO0 <= f < AR1: M = deck_M(Tref[f])
            SK.matrix_world = M; upd()
            if GIRO1 <= f < AR1 or (not ROT and GIRO0 <= f < AR1):                                               # pegada no ar: shape encosta nos dois pés
                for _ in range(3):
                    nrm = normal_shape(); g = {l: folga_l(l, nrm) for l in (FR, TR)}
                    if any(v is None for v in g.values()): break
                    lo = min(g, key=g.get); SK.matrix_world = Matrix.Translation(nrm * (g[lo] - 0.001)) @ SK.matrix_world; upd()
                    hi = TR if lo == FR else FR; gh = folga_l(hi, normal_shape())
                    if gh is None or gh <= 0.0025: break
                    Lb = ((SK.matrix_world @ M0.inverted()).to_3x3().normalized() @ Vector((1, 0, 0))).normalized()
                    piv = PH(lo + 'Foot'); dist = max(0.05, (PH(hi + 'Foot') - piv).length); bse = SK.matrix_world.copy()
                    for sg in (1, -1):
                        SK.matrix_world = Matrix.Translation(piv) @ Matrix.Rotation(sg * (gh - 0.001) / dist, 4, Lb) @ Matrix.Translation(-piv) @ bse; upd()
                        g2 = folga_l(hi, normal_shape())
                        if g2 is not None and g2 < gh: break
                    else: SK.matrix_world = bse; upd()
                for _ in range(30):
                    if not [k for k in corpo_x_obj(DECK) if k.startswith('perna')] and not any(corpo_x_obj(o) for o in MS[1:]): break
                    SK.matrix_world = Matrix.Translation(-normal_shape() * 0.001) @ SK.matrix_world; upd()
            def defeito():
                nrm_ = normal_shape(); gs = [folga_l(l, nrm_) for l in (FR, TR)]; pp_ = pe_no_shape(DECK, nrm_, -10.0)
                cz = bool([k for k in corpo_x_obj(DECK) if k.startswith('perna')]) or any(corpo_x_obj(o) for o in MS[1:])
                return max([g for g in gs if g is not None] + [0.0]), cz or max(v[0] for v in pp_.values()) > 0.0012,                     len(bio.fora(bio.medir())) + sum(abs(inversao(l)) > 30 or not (-20 <= torn_real(l) <= 35) for l in (FR, TR))
            d0 = defeito() if not (ROT and GIRO0 <= f < GIRO1) else None
            if d0 and (d0[0] > 0.0025 or d0[1] or d0[2]):                      # só mexe em quadro com defeito
                nrm = normal_shape(); mexe = False
                antes_fix = {pb.name: pb.matrix.copy() for pb in P if not pb.name.endswith('Bind')}; nb_fix = len(bio.fora(bio.medir()))
                def baixar_quadril():
                    mexeu_ = False
                    for l in (FR, TR):                                             # a perna não alcança (pouso com a perna esticada): o quadril desce
                        g = folga_l(l, nrm)
                        if g is None or g <= 0.003: continue
                        outro = TR if l == FR else FR; fixo = (PH(outro + 'Foot'), (W @ P[outro + 'Foot'].matrix).to_3x3().normalized())
                        for _ in range(6):
                            rp = (W @ P[l + 'Foot'].matrix).to_3x3().normalized(); alvo_ = PH(l + 'Foot') - nrm * (g - 0.001)
                            falta_ = ik2(l + 'UpLeg', l + 'Leg', l + 'Foot', alvo_, polo(l)); manter_pe(l, rp); mexeu_ = True
                            if falta_ <= 0.0015: break
                            mh = P['Hips'].matrix.copy(); mh.translation += Wi.to_3x3() @ (-UP * (falta_ + 0.001)); P['Hips'].matrix = mh; upd()
                            ik2(outro + 'UpLeg', outro + 'Leg', outro + 'Foot', fixo[0], polo(outro)); manter_pe(outro, fixo[1]); mexeu_ = True
                            g = folga_l(l, nrm)
                            if g is None: break
                    return mexeu_
                if baixar_quadril(): mexe = True
                ruins_ = set()
                for l in (FR, TR):
                    g_ = folga_l(l, nrm)
                    if g_ is None or g_ > 0.0025: ruins_.add(l)
                ruins_ |= {k.split('_')[1] for k in corpo_x_obj(DECK) if k.startswith('perna')}
                ruins_ |= {l for l, v in pe_no_shape(DECK, nrm, -10.0).items() if v[0] > 0.0012}
                for l in (FR, TR):                                             # sola paralela à superfície DEBAIXO do pé (só no pé com defeito)
                    if l not in ruins_: continue
                    vs_ = _malha(); arv = _bvh_obj(DECK); ns = Vector((0, 0, 0)); k_ = 0
                    for i in _PE[l][::3]:
                        h = arv.ray_cast(vs_[i] + nrm * 0.002, -nrm, 0.06)
                        if h[0] is not None: ns += h[1] if h[1].dot(nrm) > 0 else -h[1]; k_ += 1
                    if k_ >= 8:
                        ns.normalize(); Ra = P[l + 'Foot'].matrix.to_3x3().normalized(); sola = (Ra @ RF[l].inverted() @ (Wi.to_3x3() @ UP)).normalized()
                        q = sola.rotation_difference((Wi.to_3x3() @ ns).normalized())
                        if rad(1.0) < q.angle <= rad(20.0):                    # só ajuste fino; desfaz se alguma junta sair do limite
                            m_ = P[l + 'Foot'].matrix.copy(); nb_ = len(bio.fora(bio.medir()))
                            r_ = (q.to_matrix() @ Ra).to_4x4(); r_.translation = m_.translation; P[l + 'Foot'].matrix = r_; upd()
                            if len(bio.fora(bio.medir())) > nb_ or abs(inversao(l)) > 28 or not (-19 <= torn_real(l) <= 34): P[l + 'Foot'].matrix = m_; upd()
                            else: mexe = True
                    if abs(inversao(l)) > 28: limitar_inversao(l); mexe = True
                    if torn_real(l) < -19.5: tornozelo_final(l); mexe = True
                    for _ in range(4):
                        g = folga_l(l, nrm)
                        if g is None or g <= 0.0018 or g > 0.06: break
                        pe_ao_alvo(l, PH(l + 'Foot') - nrm * (g - 0.001)); mexe = True
                def cruzando():
                    xs = {k.split('_')[1] for k in corpo_x_obj(DECK) if k.startswith('perna')}
                    for o in MS[1:]: xs |= {k.split('_')[1] for k in corpo_x_obj(o) if k.startswith('perna')}
                    pp = pe_no_shape(DECK, nrm, -10.0); xs |= {l for l in pp if pp[l][0] > 0.0012}
                    return xs
                Tn_ = SK.matrix_world @ M0.inverted(); cen_ = Tn_ @ CEN; Fd_ = (Tn_.to_3x3().normalized() @ Vector((0, -1, 0))).normalized()
                Ld_ = Fd_.cross(nrm).normalized()
                for l_ in cruzando():                                          # dedos dobrados para baixo entrando no shape: os dedos sobem (até 30°)
                    tb = P[l_ + 'ToeBase']; m0 = tb.matrix.copy(); dirt = (PT(l_ + 'ToeBase') - PH(l_ + 'ToeBase')).normalized()
                    eixo_t = nrm.cross(dirt).normalized(); feito_t = False
                    def n_toe():
                        from mathutils.bvhtree import BVHTree as _B
                        vs_t = _malha(); return sum(1 for ia, ib in _B.FromPolygons(vs_t, _POLYS).overlap(_bvh_obj(DECK)) if _DONO[_POLYS[ia][0]].startswith(l_ + 'ToeBase'))
                    n0 = n_toe(); melhor_t = (n0, 0)
                    for k in range(1, 16):
                        for sg in (1, -1):
                            tb.matrix = m0; upd(); girar_em(tb, Wi.to_3x3() @ eixo_t, rad(sg * 2 * k)); nk = n_toe()
                            if nk < melhor_t[0]: melhor_t = (nk, sg * 2 * k)
                            if nk == 0: break
                        if melhor_t[0] == 0: break
                    tb.matrix = m0; upd()
                    if melhor_t[1]:
                        girar_em(tb, Wi.to_3x3() @ eixo_t, rad(melhor_t[1])); feito_t = True
                    if feito_t:
                        mexe = True; tb.keyframe_insert('location', frame=f); tb.keyframe_insert('rotation_quaternion', frame=f)
                    else: tb.matrix = m0; upd()
                for l_ in cruzando():                                          # pé na curva do tail/nose ou na borda: DESLIZA no shape até sair
                    p0 = PH(l_ + 'Foot'); r0 = (W @ P[l_ + 'Foot'].matrix).to_3x3().normalized(); sg_ = 1 if (cen_ - p0).dot(Fd_) > 0 else -1
                    achou_ = False
                    for k in range(1, 11):
                        for dv in (Fd_ * sg_, Ld_, -Ld_):
                            pe_ao_alvo(l_, p0 + dv * (0.004 * k)); mexe = True
                            for _ in range(3):
                                g = folga_l(l_, nrm)
                                if g is None or g <= 0.0015: break
                                pe_ao_alvo(l_, PH(l_ + 'Foot') - nrm * (g - 0.001))
                            g = folga_l(l_, nrm)
                            if l_ not in cruzando() and g is not None and g <= 0.0025: achou_ = True; break
                        if achou_: break
                    if not achou_: pe_ao_alvo(l_, p0); manter_pe(l_, r0)
                for _ in range(40):
                    xs = cruzando()
                    if not xs: break
                    for l_ in xs: pe_ao_alvo(l_, PH(l_ + 'Foot') + nrm * 0.001); mexe = True
                if baixar_quadril(): mexe = True                                # no fim também: o deslize pode ter esticado a perna
                d1 = defeito()
                if mexe and (d1[2] > d0[2] or (d1[1] and not d0[1]) or (d1[0] > d0[0] + 0.0005 and not d0[1])):   # ficou pior: desfaz
                    for pb in P:
                        if pb.name in antes_fix: pb.matrix = antes_fix[pb.name]; upd()
                    mexe = False
                if globals().get("DEPURAR"): print("   FIX", nome, f, "antes", (round(d0[0] * 1000, 1),) + d0[1:], "depois", (round(d1[0] * 1000, 1),) + d1[1:], "fica" if mexe else "desfeito")
                if mexe:
                    P['Hips'].keyframe_insert('location', frame=f); P['Hips'].keyframe_insert('rotation_quaternion', frame=f)
                    for l in (FR, TR):
                        for o in (l + 'UpLeg', l + 'Leg', l + 'Foot'):
                            P[o].keyframe_insert('location', frame=f); P[o].keyframe_insert('rotation_quaternion', frame=f)
            if ROT and GIRO0 <= f < GIRO1:
                vs = _malha(); arv = _bvh_obj(DECK); dmin = 9.0
                for l in (FR, TR):
                    for i in _PE[l][::4]:
                        r_ = arv.find_nearest(vs[i])
                        if r_[0] is not None: dmin = min(dmin, r_[3])
                longe.append(round(dmin * 100, 1))
            Msk = SK.matrix_world.copy(); c = (Msk @ M0.inverted()) @ CEN; c.z = 0
            Rz = Matrix.Translation(c) @ Matrix.Rotation(math.radians(gw * ss((f - AR0) / (AR1 - AR0))), 4, 'Z') @ Matrix.Translation(-c)
            G.matrix_world = Rz @ G0; SK.animation_data.action = vb; SK.matrix_world = Rz @ Msk
            G.keyframe_insert('location', frame=f); G.keyframe_insert('rotation_euler', frame=f)
            SK.keyframe_insert('location', frame=f); SK.keyframe_insert('rotation_quaternion', frame=f)
            SK.animation_data.action = None
        if ROT: va['livre'] = [GIRO0, GIRO1 - 1]
        va['manobra'] = nome
        print(f"SHAPE {nome}: deslocamento no giro (cm) {[tuple(round(x * 100) for x in offs[f]) for f in sorted(offs)]} | pé–shape no giro (cm) {longe} | sem saída {sem}")
G.animation_data.action = None; SK.animation_data.action = None; G.matrix_world = G0
bpy.ops.wm.save_mainfile(filepath=bpy.data.filepath)
