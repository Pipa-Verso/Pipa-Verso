# 29/10/2026 — poses de teste das fardas (esqueleto Genies sem hierarquia: cada cadeia gira em volta da própria junta)
# e conferência: corpo × roupa, calça × camisa, cabeça × boné e esticamento do tecido.
import bpy, math, numpy as np
from mathutils import Matrix, Vector
from mathutils.bvhtree import BVHTree

L, R = 'Left', 'Right'
def braco(s): return [f'{s}ArmTwist1Bind', f'{s}ArmTwist2Bind', f'{s}ArmTwist3Bind'] + antebraco(s)
def antebraco(s): return [f'{s}ForeArmTwist1Bind', f'{s}ForeArmTwist2Bind', f'{s}ForeArmTwist3Bind', f'{s}HandBind']
def perna(s): return [f'{s}UpLegTwist1Bind', f'{s}UpLegTwist2Bind', f'{s}UpLegTwist3Bind'] + canela(s)
def canela(s): return [f'{s}LegTwist1Bind', f'{s}LegTwist2Bind', f'{s}LegTwist3Bind', f'{s}FootBind']
def ombro(s): return [f'{s}ShoulderBind'] + braco(s)
CIMA = ['Spine1Bind', 'Spine2Bind', 'NeckBind', 'HeadBind', 'FaceBind', 'JawBind', 'MouthBind', 'MouthInnerBind', 'NoseBind',
        'LeftEyeSocketBind', 'RightEyeSocketBind', 'LeftBrowBind', 'RightBrowBind', 'RightEarBind'] + ombro(L) + ombro(R)
X, Y, Z = Vector((1, 0, 0)), Vector((0, 1, 0)), Vector((0, 0, 1))

# (junta, ossos, eixo, graus) aplicados em ordem; a junta é a cabeça do osso no momento (já girado pelos anteriores)
POSES = {
    'bracos_cima': [(f'{L}ArmTwist1Bind', braco(L), Y, -95), (f'{R}ArmTwist1Bind', braco(R), Y, 95)],
    'bracos_frente': [(f'{L}ArmTwist1Bind', braco(L), Z, 75), (f'{R}ArmTwist1Bind', braco(R), Z, -75),
                      (f'{L}ArmTwist1Bind', braco(L), Y, -25), (f'{R}ArmTwist1Bind', braco(R), Y, 25),
                      (f'{L}ForeArmTwist1Bind', antebraco(L), Z, 80), (f'{R}ForeArmTwist1Bind', antebraco(R), Z, -80)],
    'passo': [(f'{L}UpLegTwist1Bind', perna(L), X, -45), (f'{L}LegTwist1Bind', canela(L), X, 55),
              (f'{R}UpLegTwist1Bind', perna(R), X, 25), (f'{R}LegTwist1Bind', canela(R), X, 20)],
    'agachar': [(f'{L}UpLegTwist1Bind', perna(L), X, -95), (f'{R}UpLegTwist1Bind', perna(R), X, -95),
                (f'{L}LegTwist1Bind', canela(L), X, 115), (f'{R}LegTwist1Bind', canela(R), X, 115),
                ('Spine1Bind', CIMA, X, 30)],
    'sentar': [(f'{L}UpLegTwist1Bind', perna(L), X, -88), (f'{R}UpLegTwist1Bind', perna(R), X, -88),
               (f'{L}LegTwist1Bind', canela(L), X, 88), (f'{R}LegTwist1Bind', canela(R), X, 88)],
    'torcer': [('Spine1Bind', CIMA, Z, 35), (f'{L}ArmTwist1Bind', braco(L), Y, -30), (f'{R}ArmTwist1Bind', braco(R), Y, 30)],
}


def zerar(esq):
    for pb in esq.pose.bones: pb.matrix_basis = Matrix.Identity(4)
    bpy.context.view_layer.update()


def aplicar(esq, nome):
    zerar(esq)
    for junta, ossos, eixo, g in POSES[nome]:
        piv = esq.pose.bones[junta].matrix.translation.copy()
        M = Matrix.Translation(piv) @ Matrix.Rotation(math.radians(g), 4, eixo) @ Matrix.Translation(-piv)
        mats = {n: M @ esq.pose.bones[n].matrix for n in ossos}
        for n in ossos: esq.pose.bones[n].matrix = mats[n]; bpy.context.view_layer.update()


def malha(o):
    """Vértices e triângulos avaliados (deformados) em coordenadas do mundo."""
    dg = bpy.context.evaluated_depsgraph_get(); oe = o.evaluated_get(dg); me = oe.to_mesh(); me.calc_loop_triangles()
    mw = o.matrix_world
    vs = [mw @ v.co for v in me.vertices]; ts = [tuple(t.vertices) for t in me.loop_triangles]
    ed = [tuple(e.vertices) for e in me.edges]; oe.to_mesh_clear()
    return vs, ts, ed


def juntar(objs):
    vs, ts = [], []
    for o in objs:
        v, t, _ = malha(o); b = len(vs); vs += v; ts += [(a + b, c + b, d + b) for a, c, d in t]
    return vs, ts


def borda_tris(ts):
    from collections import Counter
    c = Counter()
    for a, b, d in ts:
        for e in ((a, b), (b, d), (d, a)): c[tuple(sorted(e))] += 1
    bv = {v for e, n in c.items() if n == 1 for v in e}
    return {i for i, t in enumerate(ts) if bv & set(t)}


def cobertos(dentro_vs, fora_vs, fora_ts, raio=0.03):
    """Vértices de 'dentro' que, em repouso, estão por baixo de 'fora' (longe da boca/barra), com a face e as
    coordenadas baricêntricas do ponto mais perto — a pose mede sempre contra a MESMA face (casca fechada não engana)."""
    from mathutils.geometry import barycentric_transform
    bvh = BVHTree.FromPolygons(fora_vs, fora_ts); bt = borda_tris(fora_ts); S = []
    U = (Vector((1, 0, 0)), Vector((0, 1, 0)), Vector((0, 0, 1)))
    for i, v in enumerate(dentro_vs):
        loc, n, ti, d = bvh.find_nearest(v)
        if loc is None or d > raio or ti in bt: continue
        if (v - loc).dot(n) < 0:
            a, b, c = (fora_vs[k] for k in fora_ts[ti])
            S.append((i, ti, barycentric_transform(loc, a, b, c, *U), (v - loc).dot(n)))
    return S


def furos(dentro_vs, S, fora_vs, fora_ts, tol=0.0005):
    """Profundidade com que cada vértice vigiado saiu por fora da sua face (positivo = atravessou)."""
    from mathutils.geometry import normal
    prof = []
    for i, ti, w, d0 in S:
        a, b, c = (fora_vs[k] for k in fora_ts[ti])
        p = a * w.x + b * w.y + c * w.z; n = normal(a, b, c)
        s = (dentro_vs[i] - p).dot(n)
        if s > tol: prof.append((s, i))
    prof.sort(reverse=True)
    return prof


def esticar(vs0, vs1, ed, minimo=0.001):
    r = np.array([(vs1[a] - vs1[b]).length / (vs0[a] - vs0[b]).length for a, b in ed if (vs0[a] - vs0[b]).length > minimo])
    return r


def preparar_genies(esq, gen):
    """Encaixa o esqueleto Genies da biblioteca de animações no nosso (semelhança: giro + escala + posição, pelos
    ossos Bind em repouso). O boneco do .blend de animações tem outro tamanho/orientação."""
    gen.animation_data_create(); gen.animation_data.action = None
    for pb in gen.pose.bones: pb.matrix_basis = Matrix.Identity(4)
    bpy.context.view_layer.update()
    nomes = [b.name for b in esq.data.bones if b.name in gen.data.bones and not b.parent]
    A = np.array([tuple(gen.matrix_world @ gen.data.bones[n].head_local) for n in nomes])
    B = np.array([tuple(esq.matrix_world @ esq.data.bones[n].head_local) for n in nomes])
    ca, cb = A.mean(0), B.mean(0); A0, B0 = A - ca, B - cb
    U, S, Vt = np.linalg.svd(A0.T @ B0); d = np.sign(np.linalg.det(U @ Vt))
    Dg = np.diag([1, 1, d]); R = (U @ Dg @ Vt).T; s = (S * np.diag(Dg)).sum() / (A0 ** 2).sum()
    T = Matrix.Identity(4)
    for r in range(3):
        for c in range(3): T[r][c] = s * R[r, c]
    t_ = cb - s * R @ ca
    for r in range(3): T[r][3] = t_[r]
    gen.matrix_world = T @ gen.matrix_world; bpy.context.view_layer.update()
    err = max((esq.matrix_world @ esq.data.bones[n].head_local - gen.matrix_world @ gen.data.bones[n].head_local).length for n in nomes)
    return round(s, 4), round(err * 1000, 1)


def seguir(esq, gen, acao, quadro, sem_raiz=True):
    """Retarget: giro (no mundo) de cada osso do Genies + posições refeitas pela hierarquia do Genies com os
    comprimentos do NOSSO esqueleto (o boneco das animações tem outras proporções)."""
    gen.animation_data.action = bpy.data.actions[acao]
    if hasattr(gen.animation_data, 'action_slot') and gen.animation_data.action_slot is None and bpy.data.actions[acao].slots:
        gen.animation_data.action_slot = bpy.data.actions[acao].slots[0]
    bpy.context.scene.frame_set(int(quadro)); bpy.context.view_layer.update()
    Gw = gen.matrix_world; Ew = esq.matrix_world
    nossos = {b.name for b in esq.data.bones}
    # cabeça de repouso de cada osso do Genies no NOSSO corpo (usa o nosso Bind no mesmo lugar, se houver)
    if not hasattr(seguir, 'cache') or seguir.cache[0] != (esq.name, gen.name):
        rest = {}
        for b in gen.data.bones:
            hg = Gw @ b.head_local
            if b.name in nossos: rest[b.name] = Ew @ esq.data.bones[b.name].head_local; continue
            perto = [n for n in nossos if (Gw @ gen.data.bones[n].head_local - hg).length < 0.003] if True else []
            rest[b.name] = (Ew @ esq.data.bones[perto[0]].head_local) if perto else hg
        seguir.cache = ((esq.name, gen.name), rest)
    rest = seguir.cache[1]
    Q = {}; H = {}
    for b in gen.data.bones:          # data.bones já vem em ordem de hierarquia (pai antes do filho)
        pb = gen.pose.bones[b.name]
        q = (Gw @ pb.matrix @ b.matrix_local.inverted() @ Gw.inverted()).to_quaternion(); Q[b.name] = q
        if b.parent is None: H[b.name] = Gw @ pb.head
        else: H[b.name] = H[b.parent.name] + Q[b.parent.name] @ (rest[b.name] - rest[b.parent.name])
    off = Vector((0, 0, 0))
    if sem_raiz:
        d = H['HipsBind'] - rest['HipsBind']; off = Vector((-d.x, -d.y, 0))
    for pb in esq.pose.bones:
        if pb.name not in Q or pb.parent: continue
        D = Matrix.Translation(H[pb.name] + off) @ Q[pb.name].to_matrix().to_4x4() @ Matrix.Translation(-rest[pb.name])
        pb.matrix = Ew.inverted() @ D @ Ew @ pb.bone.matrix_local
    bpy.context.view_layer.update()
