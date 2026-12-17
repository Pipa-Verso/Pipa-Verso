# 29/10/2026 — formas corretivas da barra da camisa por fora (pose-space), uma por coxa e uma para as duas juntas.
# Com a coxa dobrada a 90° a barra é RELAXADA como pano (tamanho das arestas preservado, peso para baixo, colisão
# com a calça a 4 mm) até deitar sobre a coxa; a diferença vira shape key no espaço de repouso. No jogo cada forma
# entra pelo ângulo do quadril (0 até 20°, 1 a 90°); 'coxas' corrige a soma quando as duas dobram (sentar).
import bpy, math, numpy as np
from mathutils import Matrix, Vector
from mathutils.bvhtree import BVHTree
import poses as P

FOLGA = 0.004
Z_PRESO = 0.80          # acima disso a camisa fica como o esqueleto manda (cintura para cima)
Z_SOLTO = 0.74          # abaixo disso o pano fica livre; entre os dois, transição


def pose_coxas(esq, esq_g, dir_g):
    P.zerar(esq)
    for s, g in (('Left', esq_g), ('Right', dir_g)):
        if not g: continue
        j = esq.pose.bones[f'{s}UpLegTwist1Bind'].matrix.translation.copy()
        M = Matrix.Translation(j) @ Matrix.Rotation(math.radians(-g), 4, Vector((1, 0, 0))) @ Matrix.Translation(-j)
        ossos = P.perna(s); mats = {n: M @ esq.pose.bones[n].matrix for n in ossos}
        for n in ossos: esq.pose.bones[n].matrix = mats[n]; bpy.context.view_layer.update()


def matrizes_pele(o, esq):
    nomes = {g.index: g.name for g in o.vertex_groups}
    B = {pb.name: (esq.matrix_world @ pb.matrix @ pb.bone.matrix_local.inverted() @ esq.matrix_world.inverted()).to_3x3() for pb in esq.pose.bones}
    out = []
    for v in o.data.vertices:
        M = Matrix(((0, 0, 0), (0, 0, 0), (0, 0, 0))); tot = 0
        for g in v.groups:
            n = nomes[g.group]
            if n in B and g.weight > 0: M += B[n] * g.weight; tot += g.weight
        out.append(M if tot > 0 else Matrix.Identity(3))
    return out


def relaxar(cam, cal, voltas=60):
    """Mini-simulação de pano na pose atual: devolve as posições novas dos vértices da camisa (mundo)."""
    cv, ct, ce = P.malha(cam); kv, kt, _ = P.malha(cal)
    bvh = BVHTree.FromPolygons(kv, kt)
    zr = np.array([v.co.z for v in cam.data.vertices])
    livre = np.clip((Z_PRESO - zr) / (Z_PRESO - Z_SOLTO), 0, 1)          # 0 preso, 1 livre
    x0 = np.array([tuple(v) for v in cv]); x = x0.copy()
    E = np.array(ce); L0 = np.linalg.norm(x0[E[:, 0]] - x0[E[:, 1]], axis=1)
    g = np.array([0, 0, -0.0006])
    perto = [i for i in range(len(x)) if livre[i] > 0]
    for it in range(voltas):
        x[perto] += g * livre[perto, None]                                  # peso
        for _ in range(3):                                                  # tecido não estica nem encolhe
            d = x[E[:, 1]] - x[E[:, 0]]; l = np.linalg.norm(d, axis=1) + 1e-9
            c = ((l - L0) / l)[:, None] * d * 0.5
            wa = livre[E[:, 0]][:, None]; wb = livre[E[:, 1]][:, None]; s = wa + wb + 1e-9
            dx = np.zeros_like(x)
            np.add.at(dx, E[:, 0], c * (wa / s) * 2 * 0.5); np.add.at(dx, E[:, 1], -c * (wb / s) * 2 * 0.5)
            x += dx
        for i in perto:                                                     # colisão com a calça
            p = Vector(x[i]); loc, n, ti, dd = bvh.find_nearest(p)
            if loc is None or dd > 0.08: continue
            sd = (p - loc).dot(n)
            if sd < FOLGA: x[i] = tuple(loc + n * FOLGA)
        x[livre == 0] = x0[livre == 0]                                      # presos não saem do lugar
    return x0, x


def chave(cam, esq, nome, x0, x):
    Ms = matrizes_pele(cam, esq); D = x - x0
    if not cam.data.shape_keys: cam.shape_key_add(name='Basis', from_mix=False)
    kb = cam.data.shape_keys.key_blocks
    if nome in kb: cam.shape_key_remove(kb[nome])
    sk = cam.shape_key_add(name=nome, from_mix=False); inv = cam.matrix_world.to_3x3().inverted(); mx = 0
    for i, v in enumerate(cam.data.vertices):
        d = Vector(D[i])
        if d.length < 1e-6: continue
        try: dr = Ms[i].inverted() @ d
        except ValueError: dr = d
        sk.data[i].co = v.co + inv @ dr; mx = max(mx, dr.length)
    sk.value = 0
    return round(mx * 1000, 1)


def fazer(nome_camisa, nome_calca, nome_esq, graus=90):
    cam = bpy.data.objects[nome_camisa]; cal = bpy.data.objects[nome_calca]; esq = bpy.data.objects[nome_esq]
    if cam.data.shape_keys:
        for k in list(cam.data.shape_keys.key_blocks)[::-1]: cam.shape_key_remove(k)
    out = {}
    for nome, a, b in (('coxa_esq', graus, 0), ('coxa_dir', 0, graus)):
        pose_coxas(esq, a, b); x0, x = relaxar(cam, cal); out[nome] = chave(cam, esq, nome, x0, x)
    # as duas juntas: forma completa menos a soma das duas (combinação)
    pose_coxas(esq, graus, graus); x0, x = relaxar(cam, cal)
    kb = cam.data.shape_keys.key_blocks
    tmp = chave(cam, esq, '_ambas', x0, x)
    base = np.array([tuple(v.co) for v in kb['Basis'].data])
    A = np.array([tuple(v.co) for v in kb['_ambas'].data]); Le = np.array([tuple(v.co) for v in kb['coxa_esq'].data]); Ri = np.array([tuple(v.co) for v in kb['coxa_dir'].data])
    comb = A - (Le - base) - (Ri - base)
    sk = cam.shape_key_add(name='coxas', from_mix=False)
    for i, v in enumerate(sk.data): v.co = Vector(comb[i])
    cam.shape_key_remove(kb['_ambas']); out['coxas'] = round(float(np.linalg.norm(comb - base, axis=1).max()) * 1000, 1)
    P.zerar(esq)
    return out


def pesos_corretivos(esq):
    """Peso de cada forma pelo ângulo de dobra de cada coxa (0 até 20°, 1 a 90°) — o mesmo cálculo vai para o jogo."""
    def ang(s):
        b = esq.pose.bones[f'{s}UpLegTwist1Bind']; r = b.matrix.to_3x3() @ b.bone.matrix_local.to_3x3().inverted()
        baixo = Vector((0, 0, -1)); d = r @ baixo
        return math.degrees(math.atan2(-d.y, -d.z))      # dobra para a frente (coxa sobe na frente)
    w = {}
    for s, k in (('Left', 'coxa_esq'), ('Right', 'coxa_dir')):
        w[k] = min(1.0, max(0.0, (ang(s) - 20) / 70))
    w['coxas'] = min(w['coxa_esq'], w['coxa_dir'])
    return w


def aplicar_pesos(cam, esq):
    w = pesos_corretivos(esq); kb = cam.data.shape_keys.key_blocks
    for k, v in w.items():
        if k in kb: kb[k].value = v
    return w


def dentro(cam_vs, kal_vs, kal_ts, regiao, tol=0.001):
    """Vértices da camisa (só a região da barra) que estão DENTRO da calça — o que se vê como coxa furando o pano."""
    bvh = BVHTree.FromPolygons(kal_vs, kal_ts); r = []
    for i in regiao:
        p = cam_vs[i]; loc, n, ti, d = bvh.find_nearest(p)
        if loc is None or d > 0.05: continue
        s = (p - loc).dot(n)
        if s < -tol: r.append((-s, i))
    r.sort(reverse=True); return r
