# t02 rodada17-pose (16/11/2026) — medição em MEIO-QUADRO como o Unity toca a pose (slerp das rotações de cada osso entre q e q+1,
# quadril em lerp; a bike pela própria ação no subquadro), e folga/penetração NA MALHA de cada parte (perna/tênis/calça) contra
# cada peça da BMX. Precisa no escopo: o que rodada6_parado/corrigir_bio_montar.py + conferir_tudo.py definem (G, R, CORPO, TENIS,
# _vs, upd, ...). Uso: exec(...); pose_sub(acao, acao_bike, 18.4); medir_partes(...)
import bpy, math
from mathutils import Vector, Matrix, Quaternion
from mathutils.bvhtree import BVHTree

_ORD = sorted(G.pose.bones, key=lambda pb: len(pb.parent_recursive))
_ORD = [pb.name for pb in _ORD]
_REST = {b.name: b.matrix_local.copy() for b in G.data.bones}
_D6 = [Vector(v) for v in ((1, 0, 0), (-1, 0, 0), (0, 1, 0), (0, -1, 0), (0, 0, 1), (0, 0, -1))]

def _mats():
    return {n: G.pose.bones[n].matrix.copy() for n in _ORD}

def pose_sub(acao, acao_bike, fq):
    """Põe o esqueleto na pose do Unity no quadro fracionário fq (ação desligada; chame fim_sub() depois)."""
    sc = bpy.context.scene; ligar(acao, acao_bike)
    a = int(math.floor(fq)); t = fq - a
    sc.frame_set(a); upd(); Ma = _mats()
    if t < 1e-6:
        return
    sc.frame_set(a + 1); upd(); Mb = _mats()
    sc.frame_set(a, subframe=t); upd()
    G.animation_data.action = None
    des = {}
    for n in _ORD:
        pb = G.pose.bones[n]; q = Ma[n].to_quaternion().slerp(Mb[n].to_quaternion(), t)
        if pb.parent is None:
            head = Ma[n].translation.lerp(Mb[n].translation, t); base = _REST[n]
        else:
            p = pb.parent.name; base = des[p] @ _REST[p].inverted() @ _REST[n]; head = base.translation
            livre = (Ma[p] @ _REST[p].inverted() @ _REST[n]).translation - Ma[n].translation   # osso com location animada (Hips)
            if livre.length > 1e-5: head = Ma[n].translation.lerp(Mb[n].translation, t)
        des[n] = Matrix.Translation(head) @ q.to_matrix().to_4x4()
        pb.matrix_basis = base.inverted() @ des[n] if pb.parent is not None else _REST[n].inverted() @ des[n]
    upd()

def fim_sub(acao, acao_bike):
    for pb in G.pose.bones: pb.matrix_basis.identity()
    ligar(acao, acao_bike)

def _dono(o):
    grp = {g.index: g.name for g in o.vertex_groups}
    return [(grp[max(v.groups, key=lambda x: x.weight).group] if v.groups else '') for v in o.data.vertices]

def _idx_lado(o, lado, partes=('UpLeg', 'Leg', 'Foot', 'ToeBase')):
    d = _dono(o); return [i for i, n in enumerate(d) if n.startswith(lado) and any(n[len(lado):].startswith(p) for p in partes)]

_PECAS = [o for o in R.children if o.type == 'MESH' and not o.name.startswith('Grip')]

def _bvh(o):
    vs, ps = _vs(o); return BVHTree.FromPolygons(vs, ps)

def folga_partes(partes, pecas=None, raio=0.06):
    """partes: {nome: (objeto, [índices])}. Devolve {nome: {peça: (folga_mm, dentro_mm, n_dentro)}} — dentro = vértice com
    ≥ 5 dos 6 raios batendo no lado de dentro da peça (o mesmo critério do colisao.py)."""
    pecas = pecas or _PECAS; arvs = {o.name: _bvh(o) for o in pecas}; cache = {}; out = {}
    for nome, (obj, idx) in partes.items():
        if obj.name not in cache: cache[obj.name] = _vs(obj)[0]
        vs = cache[obj.name]; r = {}
        for pn, arv in arvs.items():
            folga = 9.9; dentro = 0.0; nd = 0
            for i in idx:
                p = vs[i]; loc, nrm, _, d = arv.find_nearest(p, raio)
                if loc is None: continue
                n = sum(1 for dd in _D6 if (h := arv.ray_cast(p + dd * 0.0002, dd, 0.6))[0] is not None and h[1].dot(dd) > 0)
                if n >= 5: dentro = max(dentro, d); nd += 1
                else: folga = min(folga, d)
            if folga < 9.9 or nd: r[pn] = (round(folga * 1000, 1), round(dentro * 1000, 1), nd)
        out[nome] = r
    return out

def resumo_folga(f):
    """menor folga (− = dentro) por parte, com a peça."""
    out = {}
    for nome, r in f.items():
        best = None
        for pn, (fo, de, nd) in r.items():
            v = -de if nd else fo
            if best is None or v < best[0]: best = (v, pn)
        out[nome] = best
    return out
