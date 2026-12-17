# t02 rodada5-selim (13/11/2026) — bunda/coxa × selim NA MALHA (corpo Default × Seat da BMX_Azul), nos dois sentidos:
# vértice do corpo dentro do selim e vértice do selim dentro do corpo (paridade de raios em 6 direções, ≥ 5 = dentro).
# Devolve dentro_mm (profundidade), sobe_mm (quanto subir para sair), folga_mm (menor distância corpo→selim, de fora).
import bpy
from mathutils import Vector
from mathutils.bvhtree import BVHTree
_BS_CORPO = bpy.data.objects['Default']
_BS_GR = {g.index: g.name for g in _BS_CORPO.vertex_groups}
_BS_DONO = [(_BS_GR[max(v.groups, key=lambda x: x.weight).group] if v.groups else '') for v in _BS_CORPO.data.vertices]
_BS_PARTES = ('Hips', 'LeftUpLeg', 'RightUpLeg', 'Spine', 'LeftLeg', 'RightLeg')
_BS_IDS = [i for i, n in enumerate(_BS_DONO) if n.startswith(_BS_PARTES)]
_BS_DIRS = [Vector(v) for v in ((1, 0, 0), (-1, 0, 0), (0, 1, 0), (0, -1, 0), (0, 0, 1), (0, 0, -1))]
_BS_POL = [tuple(p.vertices) for p in _BS_CORPO.data.polygons]

def _bs_vs(o):
    dg = bpy.context.evaluated_depsgraph_get(); ev = o.evaluated_get(dg); me = ev.to_mesh(); M = o.matrix_world
    vs = [M @ v.co for v in me.vertices]; ps = [tuple(p.vertices) for p in me.polygons]; ev.to_mesh_clear(); return vs, ps

def _bs_dentro(arv, p, alcance=0.6):
    return sum(1 for dd in _BS_DIRS if (h := arv.ray_cast(p + dd * 0.0003, dd, alcance))[0] is not None and h[1].dot(dd) > 0) >= 5

def _bs_regiao(n):
    if n.startswith(('Hips', 'Spine')): return 'bunda'
    return 'coxa_Left' if n.startswith('Left') else 'coxa_Right'

def bunda_selim(seat_nome='Seat', raio=0.06):
    """Por região ('bunda' = quadril, 'coxa_Left', 'coxa_Right'): dentro_mm, sobe_mm, folga_mm. + 'geral' (pior de todas)."""
    seat = bpy.data.objects[seat_nome]
    sv, sp = _bs_vs(seat); a_s = BVHTree.FromPolygons(sv, sp)
    vc, _ = _bs_vs(_BS_CORPO); up = Vector((0, 0, 1))
    R_ = {k: {'dentro_mm': 0.0, 'sobe_mm': 0.0, 'folga_mm': 9900.0} for k in ('bunda', 'coxa_Left', 'coxa_Right')}
    def marca(k, d, s_):
        r = R_[k]; r['dentro_mm'] = max(r['dentro_mm'], d * 1000); r['sobe_mm'] = max(r['sobe_mm'], s_ * 1000)
    for i in _BS_IDS:
        p = vc[i]; loc, nrm, idx, d = a_s.find_nearest(p, raio)
        if loc is None: continue
        k = _bs_regiao(_BS_DONO[i])
        if _bs_dentro(a_s, p):
            h = a_s.ray_cast(p + up * 0.0002, up, 0.3); marca(k, d, h[3] if h[0] is not None else d)
        else: R_[k]['folga_mm'] = min(R_[k]['folga_mm'], d * 1000)
    a_c = BVHTree.FromPolygons(vc, _BS_POL)
    for p in sv:
        loc, nrm, idx, d = a_c.find_nearest(p, raio)
        if loc is None or not _BS_DONO[_BS_POL[idx][0]].startswith(_BS_PARTES): continue
        if _bs_dentro(a_c, p):
            h = a_c.ray_cast(p - up * 0.0002, -up, 0.3); marca(_bs_regiao(_BS_DONO[_BS_POL[idx][0]]), d, h[3] if h[0] is not None else d)
    for k, r in R_.items():
        if r['dentro_mm'] > 0: r['folga_mm'] = 0.0
        for c in r: r[c] = round(r[c], 2)
    R_['geral'] = {'dentro_mm': max(r['dentro_mm'] for r in R_.values()), 'folga_mm': min(r['folga_mm'] for r in R_.values())}
    return R_
