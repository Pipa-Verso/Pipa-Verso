# 14/10/2026 — LEI: nenhum membro entra no corpo NEM no outro membro. Conferência de colisão da MALHA, separada por alvo:
# braço × tronco, braço × outro braço, perna × tronco, perna × outra perna. Usar em TODO gerador/importador, em todo quadro.
# Precisa no escopo: bpy, CORPO (malha Default), P (pose bones), W, PH.
from mathutils.bvhtree import BVHTree
from mathutils import Vector

_GRP = {g.index: g.name for g in CORPO.vertex_groups}
_DONO = [(_GRP[max(v.groups, key=lambda x: x.weight).group] if v.groups else '') for v in CORPO.data.vertices]
_POLYS = [tuple(p.vertices) for p in CORPO.data.polygons]
_DIRS = [Vector(v) for v in ((1, 0, 0), (-1, 0, 0), (0, 1, 0), (0, -1, 0), (0, 0, 1), (0, 0, -1))]


def _parte(nome):
    n = nome.replace('Bind', '')
    for l in ('Left', 'Right'):
        if n.startswith(l + 'Arm') or n.startswith(l + 'ForeArm') or n.startswith(l + 'Hand'): return 'braco_' + l
        if n.startswith(l + 'UpLeg') or n.startswith(l + 'Leg') or n.startswith(l + 'Foot') or n.startswith(l + 'ToeBase'): return 'perna_' + l
        if n.startswith(l + 'Shoulder'): return 'ombro_' + l
    return 'tronco'


_PARTE = [_parte(dn) for dn in _DONO]
_RAIZ = {'braco_Left': 'LeftArm', 'braco_Right': 'RightArm', 'perna_Left': 'LeftUpLeg', 'perna_Right': 'RightUpLeg'}
_OUTRO = {'braco_Left': 'braco_Right', 'braco_Right': 'braco_Left', 'perna_Left': 'perna_Right', 'perna_Right': 'perna_Left'}
_ALVOS = {}
for _mb in _RAIZ:
    _lado = _mb.split('_')[1]
    _ALVOS[_mb] = {
        'corpo': [p for p in _POLYS if all(_PARTE[i] in ('tronco', 'ombro_Left', 'ombro_Right') and not (_PARTE[i] == 'ombro_' + _lado and _mb.startswith('braco')) for i in p)],
        'membro': [p for p in _POLYS if all(_PARTE[i] == _OUTRO[_mb] for i in p)],
    }


def _malha():
    dg = bpy.context.evaluated_depsgraph_get(); ev = CORPO.evaluated_get(dg); me = ev.to_mesh(); M = CORPO.matrix_world
    vs = [M @ v.co for v in me.vertices]; ev.to_mesh_clear(); return vs


def medir_membro(mb, vs=None, folga_raiz=0.10):
    """{'corpo': (pen_max, normal_media_para_fora, n_vertices, ponto_mais_fundo), 'membro': (...)} — penetração em metros."""
    vs = vs or _malha(); raiz = PH(_RAIZ[mb]); out = {}
    for alvo, polys in _ALVOS[mb].items():
        polys = [p for p in polys if not any((vs[i] - raiz).length < folga_raiz for i in p)] if alvo == 'corpo' else polys
        if not polys: out[alvo] = (0.0, Vector((0, 0, 0)), 0, None); continue
        arv = BVHTree.FromPolygons(vs, polys)
        pior = 0.0; nsum = Vector((0, 0, 0)); cont = 0; fundo = None
        for i, pt in enumerate(_PARTE):
            if pt != mb or (vs[i] - raiz).length < folga_raiz + 0.02: continue
            loc, nrm, idx, dist = arv.find_nearest(vs[i], 0.10)
            if loc is None or (vs[i] - loc).dot(nrm) >= 0: continue
            n = sum(1 for dd in _DIRS if (h := arv.ray_cast(vs[i] + dd * 0.0005, dd, 0.6))[0] is not None and h[1].dot(dd) > 0)
            if n >= 5:
                cont += 1; nsum += nrm
                if dist > pior: pior = dist; fundo = vs[i].copy()
        out[alvo] = (pior, nsum.normalized() if cont else Vector((0, 0, 0)), cont, fundo)
    return out


def medir_todos():
    vs = _malha(); return {mb: medir_membro(mb, vs) for mb in _RAIZ}


def colisoes(membros=('braco_Left', 'braco_Right', 'perna_Left', 'perna_Right'), folga_raiz=0.10):
    """Compatível com a versão anterior: {membro: (pior penetração, normal, n)} somando corpo e outro membro."""
    vs = _malha(); res = {}
    for mb in membros:
        m = medir_membro(mb, vs, folga_raiz); a, b = m['corpo'], m['membro']
        res[mb] = (max(a[0], b[0]), (a[1] + b[1]).normalized() if (a[2] + b[2]) else Vector((0, 0, 0)), a[2] + b[2])
    return res


# ---- 15/10/2026: pé × shape e pé × chão (objetos sólidos: nada entra em nada)
_PE = {l: [i for i, dn in enumerate(_DONO) if dn in (l + 'FootBind', l + 'ToeBaseBind', l + 'Foot', l + 'ToeBase')] for l in ('Left', 'Right')}


def _bvh_obj(o):
    dg = bpy.context.evaluated_depsgraph_get(); ev = o.evaluated_get(dg); me = ev.to_mesh(); M = o.matrix_world
    vs = [M @ v.co for v in me.vertices]; ps = [tuple(p.vertices) for p in me.polygons]; ev.to_mesh_clear()
    return BVHTree.FromPolygons(vs, ps)


def pe_no_shape(deck, nrm, chao_z):
    """{'Left'/'Right': (penetração no shape (m, ao longo da normal do shape), penetração no chão (m))} pela MALHA do pé:
    vértice do pé abaixo do topo do shape (raio de cima para baixo na normal do shape) ou abaixo do chão."""
    vs = _malha(); arv = _bvh_obj(deck); out = {}
    for l, idx in _PE.items():
        ps = pc = 0.0
        for i in idx:
            v = vs[i]; h = arv.ray_cast(v + nrm * 0.30, -nrm, 0.30)
            if h[0] is not None:
                dd = (h[0] - v).dot(nrm)
                if 0.0 < dd < 0.12: ps = max(ps, dd)
            if v.z < chao_z: pc = max(pc, chao_z - v.z)
        out[l] = (ps, pc)
    return out


def corpo_x_obj(obj):
    """Interseção EXATA da malha inteira do corpo com a malha de um objeto (triângulos que se cruzam).
    Devolve {parte: nº de pares} (vazio = nada entra em nada)."""
    vs = _malha(); a = BVHTree.FromPolygons(vs, _POLYS); b = _bvh_obj(obj); out = {}
    for ia, ib in a.overlap(b):
        pt = _PARTE[_POLYS[ia][0]]; out[pt] = out.get(pt, 0) + 1
    return out
