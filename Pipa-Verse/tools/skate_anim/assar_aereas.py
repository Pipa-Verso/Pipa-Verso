# 18/10/2026 — MANOBRAS AÉREAS ASSADAS sobre o ollie novo (xl_ollie_v2 / xl_nollie_v2). Antes o player girava o shape na hora e o
# baixava 10–22 cm "no olho" (pés longe do shape, shape entrando no corpo/chão sem ninguém medir). Agora, por quadro:
#  • o corpo inteiro gira na vertical (180/bigspin) de 3 a 14 (suave), junto com o shape;
#  • o shape gira (flip em volta do comprimento, shove-it em volta da normal, impossible em volta do eixo lateral no truck de
#    trás) de GIRO0 a GIRO1, e desce SÓ o mínimo para a malha dele (tábua + rodas) não cruzar a malha do corpo, + 1,2 cm; nunca
#    abaixo do chão; a descida é suavizada sem nunca ficar menor que a necessária;
#  • depois do giro (pegada): shape de novo debaixo dos pés; nos 180 o shape está virado — no ar ele encosta nos pés (anda na
#    normal e inclina), no chão ele fica no chão e os pés descem até a sola encostar.
# Grava vm_<manobra> (+ _skate) e 'livre' = quadros em que o pé está fora do shape de propósito (flip).
import bpy, math
exec(open("D:/Pipa Verse/Pipa-Verse/tools/skate_anim/colar_pes.py", encoding="utf-8").read().split("\nfor nome in ACOES_PES:")[0])
from mathutils import Matrix, Vector, Quaternion
from mathutils.bvhtree import BVHTree
G.location = Vector((4.0, 48.09960174560547, 0.0)); G.rotation_quaternion = (1, 0, 0, 0); G.rotation_euler = (0, 0, 0); upd(); G0 = G.matrix_world.copy()
MS = [o for o in SK.children_recursive if o.type == 'MESH']
GIROS = {"kickflip": (-360, 0, 0, 0), "heelflip": (360, 0, 0, 0), "pop_shove_it": (0, 180, 0, 0), "shove_360": (0, 360, 0, 0),
         "varial_kickflip": (-360, 180, 0, 0), "varial_heelflip": (360, -180, 0, 0), "hardflip": (-360, -180, 0, 0),
         "inward_heelflip": (360, 180, 0, 0), "tre_flip": (-360, 360, 0, 0), "laser_flip": (360, -360, 0, 0),
         "double_kickflip": (-720, 0, 0, 0), "impossible": (0, 0, 360, 0), "nollie": (0, 0, 0, 0),
         "fs_180": (0, -180, 0, -180), "bs_180": (0, 180, 0, 180), "bigspin": (0, 360, 0, 180)}
QUAIS = globals().get("AEREAS") or [n for n in GIROS if n != "impossible"]   # impossible: precisa de corpo próprio (o shape enrola no pé de trás)
GIRO0, GIRO1, AR0, AR1 = 4, 11, 3, 14
MARGEM = 0.012
CEN = Vector((-0.079, -0.008, 0.03))                                         # meio entre os trucks, meio da tábua (espaço do shape)


def ss(x): x = max(0.0, min(1.0, x)); return x * x * (3 - 2 * x)


dg = bpy.context.evaluated_depsgraph_get(); VLOC = []; DPOL = []
SK.animation_data.action = bpy.data.actions['xl_ollie_v2_skate']; sc.frame_set(0); upd(); Ski = SK.matrix_world.inverted()
for o in MS:
    ev = o.evaluated_get(dg); me = ev.to_mesh(); k = len(VLOC)
    VLOC += [Ski @ (o.matrix_world @ v.co) for v in me.vertices]; DPOL += [tuple(k + i for i in p.vertices) for p in me.polygons]; ev.to_mesh_clear()


def cruza(M, bvh_corpo):
    t = BVHTree.FromPolygons([M @ v for v in VLOC], DPOL)
    return bool(t.overlap(bvh_corpo))


def zmin(M): return min((M @ v).z for v in VLOC)


def folga_l(l, nrm):
    vs = _malha(); arv = _bvh_obj(DECK); menor = None; sobre = 0
    for i in _PE[l]:
        v = vs[i]; h = arv.ray_cast(v + nrm * 0.002, -nrm, 0.25)
        if h[0] is None: continue
        sobre += 1; d = (v - h[0]).dot(nrm); menor = d if menor is None or d < menor else menor
    return menor if sobre >= 10 else None


def encostar_shape_no_ar():
    """Shape (virado no 180) encosta nos dois pés: anda na normal até o pé mais perto ficar a 1 mm; inclina no eixo lateral,
    com pivô nesse pé, até o outro encostar; nunca cruzando."""
    for _ in range(3):
        nrm = normal_shape(); g = {l: folga_l(l, nrm) for l in ('Left', 'Right')}
        if any(v is None for v in g.values()): return
        lo = min(g, key=g.get); SK.matrix_world = Matrix.Translation(nrm * (g[lo] - 0.001)) @ SK.matrix_world; upd()
        hi = 'Left' if lo == 'Right' else 'Right'; gh = folga_l(hi, normal_shape())
        if gh is None or gh <= 0.0025: return
        T = SK.matrix_world @ M0.inverted(); Lb = (T.to_3x3().normalized() @ Vector((1, 0, 0))).normalized()
        piv = PH(lo + 'Foot'); dist = max(0.05, (PH(hi + 'Foot') - piv).length); base = SK.matrix_world.copy()
        for sg in (1, -1):
            SK.matrix_world = Matrix.Translation(piv) @ Matrix.Rotation(sg * (gh - 0.001) / dist, 4, Lb) @ Matrix.Translation(-piv) @ base; upd()
            g2 = folga_l(hi, normal_shape())
            if g2 is not None and g2 < gh: break
        else: SK.matrix_world = base; upd()


for nome in QUAIS:
    gx, gy, gz, gw = GIROS[nome]; gy = gy - gw                              # giro do shape EM RELAÇÃO ao corpo (no fs/bs 180 giram juntos)
    base = 'xl_nollie_v2' if nome == 'nollie' else 'xl_ollie_v2'
    a = bpy.data.actions[base]; b = bpy.data.actions[base + "_skate"]; N = int(a.frame_range[1]) + 1
    nm = "vm_" + nome
    for x in (nm, nm + "_skate"):
        if bpy.data.actions.get(x): bpy.data.actions.remove(bpy.data.actions[x])
    va = a.copy(); va.name = nm; va.use_fake_user = True; vb = bpy.data.actions.new(nm + "_skate"); vb.use_fake_user = True
    G.matrix_world = G0; G.animation_data.action = va; SK.animation_data.action = b
    # 1) giro e descida mínima, quadro a quadro (sem o giro do corpo: ele é rígido, não muda o contato)
    Ms = []; precisa = []; sem_chao = []
    for f in range(N):
        sc.frame_set(f); upd(); Mb = SK.matrix_world.copy(); T = Mb @ M0.inverted(); R3 = T.to_3x3().normalized()
        e = ss((f - GIRO0) / (GIRO1 - GIRO0)); c = T @ CEN
        Fb = (R3 @ Vector((0, -1, 0))).normalized(); Nb = (R3 @ Vector((0, 0, 1))).normalized(); Lb = (R3 @ Vector((1, 0, 0))).normalized()
        R = Matrix.Translation(c) @ Matrix.Rotation(math.radians(gy * e), 4, Nb) @ Matrix.Rotation(math.radians(gx * e), 4, Fb) @ Matrix.Translation(-c)
        if gz:
            pb = T @ Vector((-0.079, 0.214, 0.03)); R = Matrix.Translation(pb) @ Matrix.Rotation(math.radians(-gz * e), 4, Lb) @ Matrix.Translation(-pb) @ R
        M = R @ Mb; d_ = 0.0
        if GIRO0 < f < GIRO1 and (gx or gy or gz):
            corpo = BVHTree.FromPolygons(_malha(), _POLYS)
            if cruza(M, corpo):
                lo, hi = 0.0, None
                for k in range(1, 61):
                    if not cruza(Matrix.Translation(Vector((0, 0, -0.01 * k))) @ M, corpo): hi = 0.01 * k; break
                    lo = 0.01 * k
                if hi is None: hi = 0.6; sem_chao.append((f, 'sem saída'))
                for _ in range(6):
                    mid = (lo + hi) / 2
                    if cruza(Matrix.Translation(Vector((0, 0, -mid))) @ M, corpo): lo = mid
                    else: hi = mid
                d_ = hi + MARGEM
        Ms.append(M); precisa.append(d_)
    # 2) descida suave, nunca menor que a necessária
    env = [max(precisa[max(0, f - 1):f + 2]) for f in range(N)]
    sua = [max(precisa[f], sum(env[max(0, f - 1):f + 2]) / len(env[max(0, f - 1):f + 2])) if GIRO0 < f < GIRO1 else 0.0 for f in range(N)]
    for f in range(N):
        if sua[f] > 0 and zmin(Matrix.Translation(Vector((0, 0, -sua[f]))) @ Ms[f]) < CHAO - 0.0005:
            sem_chao.append((f, round((zmin(Matrix.Translation(Vector((0, 0, -sua[f]))) @ Ms[f]) - CHAO) * 1000)))
    # 3) grava (com o giro do corpo) e acerta o contato depois da pegada nos 180
    vira = (abs(gy) % 360) == 180
    longe = []
    for f in range(N):
        sc.frame_set(f); G.matrix_world = G0; upd()                         # as chaves do boneco já gravadas não podem valer aqui
        M = Matrix.Translation(Vector((0, 0, -sua[f]))) @ Ms[f]
        SK.animation_data.action = None; SK.matrix_world = M; upd()
        if vira and f >= GIRO1:
            if f < AR1:
                encostar_shape_no_ar()
                for _ in range(30):                                        # nada da perna cruzando: o shape se afasta 1 mm
                    if not [k for k in corpo_x_obj(DECK) if k.startswith('perna')] and not any(corpo_x_obj(o) for o in MS[1:]): break
                    SK.matrix_world = Matrix.Translation(-normal_shape() * 0.001) @ SK.matrix_world; upd()
            else:
                SK.matrix_world = Matrix.Translation(Vector((0, 0, CHAO + 0.0003 - zmin(SK.matrix_world)))) @ SK.matrix_world; upd()
                nrm = normal_shape()
                for l in ('Left', 'Right'):
                    for _ in range(5):
                        g = folga_l(l, nrm)
                        if g is None or abs(g - 0.001) < 0.0006: break
                        pe_ao_alvo(l, PH(l + 'Foot') - nrm * (g - 0.001))
                    limitar_inversao(l)
                for _ in range(40):                                        # perna cruzando a borda/kick: o pé sobe 1 mm
                    xs = [k for k in corpo_x_obj(DECK) if k.startswith('perna')]
                    if not xs: break
                    for k in xs: l_ = k.split('_')[1]; pe_ao_alvo(l_, PH(l_ + 'Foot') + nrm * 0.001)
                for l in ('Left', 'Right'):
                    for o in (l + 'UpLeg', l + 'Leg', l + 'Foot'):
                        P[o].keyframe_insert('location', frame=f); P[o].keyframe_insert('rotation_quaternion', frame=f)
        if GIRO0 < f < GIRO1:
            vs = _malha(); arv = _bvh_obj(DECK); dmin = 9.0
            for l in ('Left', 'Right'):
                for i in _PE[l][::4]:
                    r_ = arv.find_nearest(vs[i])
                    if r_[0] is not None: dmin = min(dmin, r_[3])
            longe.append(round(dmin * 100, 1))
        Msk = SK.matrix_world.copy()
        c = (M @ M0.inverted()) @ CEN; c.z = 0
        Rz = Matrix.Translation(c) @ Matrix.Rotation(math.radians(gw * ss((f - AR0) / (AR1 - AR0))), 4, 'Z') @ Matrix.Translation(-c)
        G.matrix_world = Rz @ G0; SK.animation_data.action = vb; SK.matrix_world = Rz @ Msk
        G.keyframe_insert('location', frame=f); G.keyframe_insert('rotation_euler', frame=f)
        SK.keyframe_insert('location', frame=f); SK.keyframe_insert('rotation_quaternion', frame=f)
        SK.animation_data.action = b
    if gx or gy or gz: va['livre'] = [GIRO0 + 1, GIRO1 - 1]
    va['manobra'] = nome
    SK.animation_data.action = vb
    print(f"ASSAR {nome}: desce (cm) {[round(x * 100, 1) for x in sua[GIRO0:GIRO1 + 1]]} | pé–shape no giro (cm) {longe} | chão {sem_chao}")
G.animation_data.action = None; SK.animation_data.action = None; G.matrix_world = G0
bpy.ops.wm.save_mainfile(filepath=bpy.data.filepath)
