# t17 rodada17 — medidas no Blender: tênis do JOGO (Tenis_T2_M_unity) e corpo Default × chão z = 0
import bpy, math
from mathutils import Vector
sc = bpy.context.scene
G = bpy.data.objects['Genies']; TEN = bpy.data.objects['Tenis_T2_M_unity']; CORPO = bpy.data.objects['Default']
CONTATO = 0.008
def _dono(o):
    gi = {g.index: g.name for g in o.vertex_groups}
    return [gi[max(v.groups, key=lambda x: x.weight).group] if v.groups else '' for v in o.data.vertices]
_DT = _dono(TEN); _DC = _dono(CORPO)
IT = {l: [i for i, n in enumerate(_DT) if n.startswith(l)] for l in ('Left', 'Right')}
def _cls(n):
    for l in ('Left', 'Right'):
        if n.startswith(l + 'Foot') or n.startswith(l + 'ToeBase'): return 'pe_' + l
        if n.startswith(l + 'Leg'): return 'canela_' + l
        if n.startswith(l + 'Hand') or n.startswith(l + 'ForeArm'): return 'mao_' + l
    return 'corpo'
_CC = [_cls(n) for n in _DC]
IC = {k: [i for i, c in enumerate(_CC) if c == k] for k in set(_CC)}
def vs(o):
    dg = bpy.context.evaluated_depsgraph_get(); e = o.evaluated_get(dg); me = e.to_mesh(); M = o.matrix_world
    v = [M @ x.co for x in me.vertices]; e.to_mesh_clear(); return v
def quadro(f):
    sc.frame_set(f); bpy.context.view_layer.update()
    tv = vs(TEN); cv = vs(CORPO); r = {'f': f, 'tv': tv}
    for l in ('Left', 'Right'):
        i0 = min(IT[l], key=lambda i: tv[i].z); r[l] = (tv[i0].z, i0)
        r['pe_' + l] = min(cv[i].z for i in IC['pe_' + l])            # pé do Default (contato pretendido no Blender aprovado)
        im = min(IC['mao_' + l], key=lambda i: cv[i].z); r['mao_' + l] = (cv[im].z, _DC[im])
    j = min(IC['corpo'] + IC['canela_Left'] + IC['canela_Right'], key=lambda i: cv[i].z); r['corpo'] = (cv[j].z, _DC[j])
    return r
def medir_acao(nome, f0=None, f1=None, guardar_tv=False):
    a = bpy.data.actions[nome]; G.animation_data.action = a
    a0, a1 = map(int, a.frame_range); f0 = a0 if f0 is None else f0; f1 = a1 if f1 is None else f1
    Q = [quadro(f) for f in range(f0, f1 + 1)]
    res = {'acao': nome, 'quadros': (f0, f1)}
    dentro = 0; ond = None
    for q in Q:
        cands = [(-q['Left'][0], 'tenis_E'), (-q['Right'][0], 'tenis_D'), (-q['corpo'][0], 'corpo ' + q['corpo'][1]),
                 (-q['mao_Left'][0], 'mao ' + q['mao_Left'][1]), (-q['mao_Right'][0], 'mao ' + q['mao_Right'][1])]
        for v, o in cands:
            if v > dentro: dentro = v; ond = (o, q['f'])
    res['dentro_mm'] = round(dentro * 1000, 1); res['dentro_onde'] = ond
    res['tenis_min_mm'] = {l: round(min(q[l][0] for q in Q) * 1000, 1) for l in ('Left', 'Right')}
    res['corpo_min_mm'] = round(min(q['corpo'][0] for q in Q) * 1000, 1)
    res['maos_min_mm'] = round(min(min(q['mao_Left'][0], q['mao_Right'][0]) for q in Q) * 1000, 1)
    for l in ('Left', 'Right'):
        jan = []; cur = None
        for k in range(1, len(Q)):
            q, p = Q[k], Q[k - 1]
            if q[l][0] <= CONTATO and p[l][0] <= CONTATO:
                i = q[l][1]; d = (q['tv'][i] - p['tv'][i]); d.z = 0
                if cur is None: cur = [p['f'], q['f'], 0.0]
                cur[1] = q['f']; cur[2] += d.length
            else:
                if cur: jan.append(cur); cur = None
        if cur: jan.append(cur)
        res['deslize_' + l] = [(a_, b_, round(s * 1000, 1)) for a_, b_, s in jan if s > 0.002]
        res['deslize_max_mm_' + l] = round(max([s for _, _, s in jan] + [0]) * 1000, 1)
        ap = [q[l][0] for q in Q if q[l][0] <= CONTATO]
        res['apoio_' + l] = (len(ap), round(min(ap) * 1000, 1) if ap else None, round(max(ap) * 1000, 1) if ap else None)
    res['serie'] = [(q['f'], round(q['Left'][0] * 1000, 1), round(q['Right'][0] * 1000, 1), round(q['corpo'][0] * 1000, 1),
                     round(min(q['mao_Left'][0], q['mao_Right'][0]) * 1000, 1), round(q['pe_Left'] * 1000, 1), round(q['pe_Right'] * 1000, 1)) for q in Q]
    if guardar_tv: res['_Q'] = Q
    return res
