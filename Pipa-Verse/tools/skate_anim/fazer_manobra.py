# 17/10/2026 — Manobras de skate no AR do catálogo da Reelo Skate, montadas IGUAIS ao ollie aprovado (fazer_ollie.py/demo_xl.py):
# corpo = clipes do Skater XL convertidos no Genies (mn_<x>_pop / _loop / _release / _extend, retarget_skaterxl.py com todas as
# conferências); q0–3 pop no tempo real com o shape no chão; voo na física do jogo (g = 22, 0,35 m → 11 quadros) com as fases
# do jogo esticadas no tempo do voo; pouso = andar aprovado com transição de 6 quadros (0,2 s). Mesma estrutura de quadros do
# ollie (pop até o q3, pouso no q14) → o Skate.cs toca qualquer manobra pelo mesmo caminho.
# A prancha no Skater XL gira por física (o "Bone" dos clipes não gira no flip): aqui o giro é CALCULADO em volta do centro do
# shape — flip = eixo do comprimento (kickflip: borda dos dedos desce primeiro; heelflip: ao contrário), shove-it = eixo da
# normal (backside: tail passa por trás do corpo), impossible = volta em pé em volta do pé de trás — e o shape desce (normal do
# chão, passos de 5 mm) até nada da malha do corpo encostar nele (lei dos objetos sólidos).
# Uso: NOME = "kickflip"; FASES = ["mn_kickflip_pop", "mn_kickflip_loop", "mn_kickflip_release", "mn_kickflip_extend"];
#      GIRO = {"flip": -360, "shuv": 0, "impossible": 0}  → exec
import bpy, math
from mathutils import Matrix, Vector, Quaternion
exec(open("D:/Pipa Verse/Pipa-Verse/tools/skate_anim/skate_base.py", encoding="utf-8").read())
from mathutils.bvhtree import BVHTree
exec(open('D:/Pipa Verse/Pipa-Verse/tools/animacao/colisao.py', encoding='utf-8').read())
G = bpy.data.objects['Genies']; SK = bpy.data.objects['Skate']; DECK = bpy.data.objects['Skating_Board']
M0 = Matrix(SK['SK_M0']); SK_C = Vector((-0.079, -0.023, 0.0)); TOPO = 0.059
OSSOS = [pb.name for pb in P if not pb.name.endswith('Bind')]
G_JOGO = 22.0; ALT = globals().get("ALT", 0.35); V0 = math.sqrt(2 * G_JOGO * ALT); T_VOO = 2 * V0 / G_JOGO; Q_POP = 3
GIRO = globals().get("GIRO", {}); FLIP = GIRO.get("flip", 0.0); SHUV = GIRO.get("shuv", 0.0); IMPOS = GIRO.get("impossible", 0.0)
ANDAR = 'xl_andar_APROVADA'
n_ = lambda a: int(bpy.data.actions[a].frame_range[1])

# ---- sequência: pop (q0–3 no chão) → voo (resto do pop + fases do ar esticadas no tempo da física) → andar (pouso)
# flips e shove-its: o "Pop" do Skater XL (7 q) é o chute DEPOIS do estalo do tail → no chão vai o pop do ollie aprovado
# (POP_CHAO) e o Pop do jogo entra inteiro no voo; nollie e 180 têm o pop completo (15 q) e usam o próprio.
POP_CHAO = globals().get("POP_CHAO")
pop = POP_CHAO or FASES[0]
seg = [(pop, float(i), None) for i in range(Q_POP + 1)]
partes = [(a, 0, n_(a)) for a in FASES] if POP_CHAO else [(pop, Q_POP, n_(pop))] + [(a, 0, n_(a)) for a in FASES[1:]]
tot = sum(b - a for _, a, b in partes); nvoo = max(2, round(T_VOO * 30))
for i in range(1, nvoo + 1):
    t = i / 30.0; s = min(1.0, t / T_VOO) * tot; h = max(0.0, V0 * t - 0.5 * G_JOGO * t * t)
    for a, q0, q1 in partes:
        if s <= (q1 - q0) + 1e-6 or a == partes[-1][0]: seg.append((a, q0 + min(s, q1 - q0), ('voo', h))); break
        s -= (q1 - q0)
N_POUSO = 7
for i in range(N_POUSO): seg.append((ANDAR, float(i), 0.0))
Q_POUSO = Q_POP + nvoo
# giro do shape: começa no 1º quadro do voo e termina quando o pé volta (60% da fase de "release"; sem ela, 70% do voo)
i_rel = [k for k, x in enumerate(seg) if x[0].endswith('_release')]
k_fim = (i_rel[0] + int(0.6 * len(i_rel))) if i_rel else Q_POP + int(0.7 * nvoo)
k_ini = Q_POP + 1


def amostra(a, q):
    G.animation_data.action = bpy.data.actions[a]; SK.animation_data.action = bpy.data.actions[a + '_skate']
    sc.frame_set(int(q), subframe=q - int(q)); upd()
    T = SK.matrix_world @ M0.inverted()
    return {n: (P[n].location.copy(), P[n].rotation_quaternion.copy()) for n in OSSOS}, P['Hips'].matrix.copy(), SK.matrix_world.copy(), T @ SK_C


BASE = None; quadros = []; base_pop = None; dz_pop = 0.0
for k, (a, q, extra) in enumerate(seg):
    poses, hips, skm, c = amostra(a, q)
    if BASE is None: BASE = c.copy()
    if extra is None:
        if base_pop is None: base_pop = c.copy()
        d = Vector((BASE.x - c.x, BASE.y - c.y, BASE.z - c.z)); dz_pop = d.z
    elif isinstance(extra, tuple):
        d = Vector((BASE.x - base_pop.x, BASE.y - base_pop.y, dz_pop + extra[1]))
    else:
        d = Vector((BASE.x - c.x, BASE.y - c.y, BASE.z - c.z))
    quadros.append([a, poses, Matrix.Translation(d) @ hips, Matrix.Translation(d) @ skm])

# 180 / bigspin: o corpo termina virado meia volta → o andar do pouso (corpo e shape) gira 180° no centro do shape; a transição
# do pouso completa o giro que o clipe do jogo começou (o Skate.cs vira o yaw e segue de fakie)
CORPO_G = GIRO.get("corpo", 0)
if CORPO_G:
    T0 = quadros[Q_POUSO + 1][3] @ M0.inverted(); c0 = T0 @ SK_C; Rz = Matrix.Translation(c0) @ Matrix.Rotation(math.pi, 4, 'Z') @ Matrix.Translation(-c0)
    Wm = G.matrix_world
    for k in range(Q_POUSO + 1, len(quadros)):
        quadros[k][2] = Wm.inverted() @ Rz @ Wm @ quadros[k][2]; quadros[k][3] = Rz @ quadros[k][3]

# transições: 2 quadros entre as fases do jogo (já se encadeiam no Skater XL) e 6 quadros (0,2 s) no pouso, como no ollie
for k in range(1, len(quadros)):
    if quadros[k][0] == quadros[k - 1][0]: continue
    nt = 6 if quadros[k][0] == ANDAR else 2
    fim = quadros[k - 1]
    for i in range(nt):
        if k + i >= len(quadros): break
        w = 1.0 - (i + 1) / (nt + 1.0); cur = quadros[k + i]
        for n in OSSOS:
            qa = fim[1][n][1]; qb = cur[1][n][1]
            cur[1][n] = (cur[1][n][0], qb.slerp(qa if qa.dot(qb) >= 0 else -qa, w))
        _ra = fim[2].to_quaternion(); _rb = cur[2].to_quaternion()
        cur[2] = Matrix.Translation(cur[2].translation.lerp(fim[2].translation, w)) @ _rb.slerp(_ra if _ra.dot(_rb) >= 0 else -_ra, w).to_matrix().to_4x4()
        if nt == 6:   # no pouso o shape também sai do lugar do voo para o do andar
            la, ra_, sa = fim[3].decompose(); lb, rb_, sb = cur[3].decompose()
            cur[3] = Matrix.LocRotScale(lb.lerp(la, w), rb_.slerp(ra_, w), sb)


def por_pose(k):
    a, poses, hips, skm = quadros[k]
    for n in OSSOS: P[n].location, P[n].rotation_quaternion = poses[n]
    upd(); P['Hips'].matrix = hips; upd()


def sola_meio():
    return ((PH('LeftFoot') - UP * ANK0['Left']) + (PH('RightFoot') - UP * ANK0['Right'])) / 2


# SUAVIZAÇÃO DO VOO: as fases do jogo (≈30 quadros) cabem em 11 quadros de voo → o corpo tremia. Média ponderada (1-2-3-2-1)
# das rotações de todos os ossos e da posição do quadril, só nos quadros do voo; o shape (que no voo segue os pés) anda junto
# com o meio das solas.
meio_antes = []
for k in range(len(quadros)): por_pose(k); meio_antes.append(sola_meio())
for _ in range(2):
    novo = [list(x) for x in quadros]
    for k in range(Q_POP + 1, Q_POUSO + 1):
        soma_t = Vector((0, 0, 0)); pes = 0.0; rots = {}
        for dk, w in ((-2, 1.0), (-1, 2.0), (0, 3.0), (1, 2.0), (2, 1.0)):
            g = min(max(k + dk, 0), len(quadros) - 1); soma_t += quadros[g][2].translation * w; pes += w
        for n in OSSOS:
            ref = quadros[k][1][n][1]; s4 = Quaternion((0, 0, 0, 0))
            for dk, w in ((-2, 1.0), (-1, 2.0), (0, 3.0), (1, 2.0), (2, 1.0)):
                qq = quadros[min(max(k + dk, 0), len(quadros) - 1)][1][n][1].copy()
                if qq.dot(ref) < 0: qq.negate()
                s4 = Quaternion((s4.w + qq.w * w, s4.x + qq.x * w, s4.y + qq.y * w, s4.z + qq.z * w))
            s4.normalize(); rots[n] = (quadros[k][1][n][0], s4)
        novo[k][1] = rots; novo[k][2] = Matrix.Translation(soma_t / pes) @ quadros[k][2].to_3x3().to_4x4()
    quadros = novo
for k in range(Q_POP + 1, Q_POUSO + 1):
    por_pose(k); quadros[k][3] = Matrix.Translation(sola_meio() - meio_antes[k]) @ quadros[k][3]


def manter_pe(l, rot_pe):
    m_ = P[l + 'Foot'].matrix.copy(); r_ = (W.inverted().to_3x3() @ rot_pe).to_4x4(); r_.translation = m_.translation; P[l + 'Foot'].matrix = r_; upd()


def corrigir_joelho():
    """Mesma correção do retarget (17/10): pé fora do plano da perna além de ±44° → a perna gira no eixo quadril–tornozelo."""
    for l in ('Left', 'Right'):
        for _ in range(20):
            v_ = bio.medir()[l + '_joelho_rot']
            if abs(v_) <= 44.0: break
            ax = (PH(l + 'Foot') - PH(l + 'UpLeg')).normalized(); rot_pe = (W @ P[l + 'Foot'].matrix).to_3x3().normalized()
            ok = False
            for sgn in (1, -1):
                antes_ = {o: P[o].matrix.copy() for o in (l + 'UpLeg', l + 'Leg', l + 'Foot')}
                k_ = PH(l + 'Leg') - PH(l + 'UpLeg'); nk = PH(l + 'UpLeg') + Quaternion(ax, rad(3.0 * sgn)) @ k_
                ik2(l + 'UpLeg', l + 'Leg', l + 'Foot', PH(l + 'Foot'), nk + (nk - (PH(l + 'UpLeg') + PH(l + 'Foot')) / 2) * 4); manter_pe(l, rot_pe)
                m2 = bio.medir()
                if abs(m2[l + '_joelho_rot']) < abs(v_) and abs(m2[l + '_quadril_rot']) <= 59.0: ok = True; break
                for o in (l + 'UpLeg', l + 'Leg', l + 'Foot'): P[o].matrix = antes_[o]; upd()
            if not ok: break


for k in range(len(quadros)):
    por_pose(k)
    if max(abs(bio.medir()[l + '_joelho_rot']) for l in ('Left', 'Right')) > 44.0:
        corrigir_joelho(); quadros[k][1] = {n: (P[n].location.copy(), P[n].rotation_quaternion.copy()) for n in OSSOS}; quadros[k][2] = P['Hips'].matrix.copy()


# ---- giro do shape no ar
def giro(skm, u):
    T = skm @ M0.inverted(); R3 = T.to_3x3().normalized()
    F = (R3 @ Vector((0, -1, 0))).normalized(); N = (R3 @ Vector((0, 0, 1))).normalized(); L = F.cross(N).normalized()
    lado_dedos = (PH('RightFoot') - PH('LeftFoot')).cross(UP).normalized()      # o peito/dedos (base regular) olham para cá
    if L.dot(lado_dedos) < 0: L = -L
    sF = 1.0 if F.cross(L).dot(N) > 0 else -1.0
    c = T @ (SK_C + Vector((0, 0, TOPO * 0.5)))
    e = ss(u)
    R = Matrix.Identity(4)
    if FLIP: R = Matrix.Rotation(rad(-sF * FLIP * e), 4, F) @ R          # FLIP < 0 = kickflip (dedos descem), > 0 = heelflip
    if SHUV: R = Matrix.Rotation(rad(sF * SHUV * e), 4, N) @ R           # SHUV > 0 = backside (tail por trás do corpo)
    pivo = c
    if IMPOS:                                                          # em volta do pé de trás: eixo lateral no truck de trás
        pivo = c - F * 0.20; R = Matrix.Rotation(rad(-sF * IMPOS * e), 4, L) @ R
    return Matrix.Translation(pivo) @ R @ Matrix.Translation(-pivo) @ skm


desceu = []
for k in range(Q_POP + 1, Q_POUSO + 1):                 # todo o voo: o shape nunca encosta no corpo (no giro e fora dele)
    por_pose(k)
    girando = (FLIP or SHUV or IMPOS) and k_ini <= k <= k_fim + (2 if IMPOS else 0)
    u = (k - k_ini + 1) / max(1, (k_fim - k_ini + 1))
    Msk = giro(quadros[k][3], min(1.0, u)) if girando else quadros[k][3]; SK.matrix_world = Msk; upd(); dz = 0.0
    for _ in range(60):
        if not corpo_x_obj(DECK) and max(max(v) for v in pe_no_shape(DECK, ((Msk @ M0.inverted()).to_3x3() @ UP).normalized(), -10.0).values()) <= 0.0008: break
        Msk = Matrix.Translation(-UP * 0.005) @ Msk; SK.matrix_world = Msk; upd(); dz += 0.005
    quadros[k][3] = Msk; desceu.append((k, round(dz * 1000)))
# shove-it de 180: o shape termina virado (nose atrás). O andar do pouso usa o shape do andar girado 180° na normal.
VIRADO = (abs(SHUV) % 360) == 180
if VIRADO:
    for k in range(k_fim + 1, len(quadros)):
        skm = quadros[k][3]; T = skm @ M0.inverted(); c = T @ SK_C; N = (T.to_3x3().normalized() @ Vector((0, 0, 1))).normalized()
        quadros[k][3] = Matrix.Translation(c) @ Matrix.Rotation(math.pi, 4, N) @ Matrix.Translation(-c) @ skm

# ---- grava e confere TODOS os quadros (biomecânica, pé×shape/chão, corpo×shape, tremor)
acao = f"sk_trick_{NOME}"
for nm in (acao, acao + '_skate'):
    if bpy.data.actions.get(nm): bpy.data.actions.remove(bpy.data.actions[nm])
act = bpy.data.actions.new(acao); act.use_fake_user = True; G.animation_data.action = act
ask = bpy.data.actions.new(acao + '_skate'); ask.use_fake_user = True; SK.animation_data.action = ask
act['q_pop'] = Q_POP; act['q_pouso'] = Q_POUSO; act['virado'] = 1 if VIRADO else 0; act['corpo'] = 1 if CORPO_G else 0
act['giro_ini'] = k_ini if (FLIP or SHUV or IMPOS) else -1; act['giro_fim'] = (k_fim + (2 if IMPOS else 0)) if (FLIP or SHUV or IMPOS) else -2
fora_t = []; pe_sh = []; xsh = []; trem_pos = []
for f in range(len(quadros)):
    por_pose(f)
    for n in OSSOS:
        P[n].keyframe_insert('location', frame=f); P[n].keyframe_insert('rotation_quaternion', frame=f)
    SK.matrix_world = quadros[f][3]; upd()
    SK.keyframe_insert('location', frame=f); SK.keyframe_insert('rotation_quaternion', frame=f)
    m = bio.medir(); fo = bio.fora(m)
    for l in ('Right', 'Left'):
        tr = torn_real(l)
        if tr < -20 or tr > 35: fo.append((l + '_tornozelo', round(tr, 1), (-20, 35)))
    fora_t += [(f,) + x for x in fo]
    no_ar = Q_POP < f <= Q_POUSO
    nrm = ((quadros[f][3] @ M0.inverted()).to_3x3() @ UP).normalized()
    pe_sh.append(round(max(max(v) for v in pe_no_shape(DECK, nrm, -10.0 if no_ar else 0.0).values()) * 1000))
    xs = corpo_x_obj(DECK)
    if xs: xsh.append((f, xs))
    trem_pos.append({b: PH(b) for b in ('Hips', 'Head', 'LeftHand', 'RightHand', 'LeftFoot', 'RightFoot')})
sc.frame_start, sc.frame_end = 0, len(quadros) - 1; sc.frame_set(0)
trem = []
Nq = len(trem_pos)
for b in trem_pos[0]:
    acc = [((trem_pos[min(k + 1, Nq - 1)][b] - trem_pos[k][b]) - (trem_pos[k][b] - trem_pos[max(k - 1, 0)][b])) for k in range(Nq)]
    for k in range(1, Nq - 1):
        if min(acc[k].length, acc[k - 1].length, acc[k + 1].length) > 0.004 and acc[k].dot(acc[k - 1]) < 0 and acc[k].dot(acc[k + 1]) < 0: trem.append((b, k))
bpy.ops.wm.save_mainfile(filepath=bpy.data.filepath)
print(f"{acao}: {len(quadros)} q (pop q0–{Q_POP}, voo até q{Q_POUSO}, giro q{k_ini}–q{k_fim}) | fases {' '.join(FASES)} | giro {GIRO}")
print("BIOMECÂNICA", "OK" if not fora_t else f"FORA {fora_t[:8]}")
print("PÉ×SHAPE/CHÃO (mm) pior", max(pe_sh), "quadros >1:", [f for f, v in enumerate(pe_sh) if v > 1][:10])
print("CORPO×SHAPE", len(xsh), "quadros", xsh[:4])
print("shape desceu no giro (mm):", desceu)
print("tremor", len(trem), trem[:6])
