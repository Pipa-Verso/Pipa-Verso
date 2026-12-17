# P01c 23/11/2026 — medidas da remada do skate, em TODOS os quadros, na MALHA (só lê). Define medir_acao(corpo, skate) → lista por quadro.
# pé×pé / perna×perna: menor distância entre a malha de um pé (ou perna abaixo do joelho) e a malha da outra perna + nº de vértices dentro.
import bpy, math, json, statistics
from mathutils import Vector, Matrix
from mathutils.bvhtree import BVHTree
exec(open("D:/Pipa Verse/Pipa-Verse/tools/skate_anim/skate_base.py", encoding="utf-8").read())      # zera a pose, cria bio (repouso)
exec(open("D:/Pipa Verse/Pipa-Verse/tools/animacao/colisao.py", encoding="utf-8").read())
# ---- AVATAR CALÇADO: se o tênis do jogo está no arquivo (calcar.py → 'Tenis_P01c'), TODAS as medidas passam a usar a malha calçada:
# os vértices do tênis entram no fim da lista de vértices, a pele do pé debaixo dele sai das contas (como o escondeBase do jogo).
TENIS = bpy.data.objects.get('Tenis_P01c'); _mk = CORPO.modifiers.get('P01c_mascara')
if _mk: _mk.show_viewport = False; bpy.context.view_layer.update()      # medir com o corpo inteiro (índices fixos); as fotos religam
if TENIS:
    _nb = len(CORPO.data.vertices); _tg = {g.index: g.name for g in TENIS.vertex_groups}
    _dt = [(_tg[max(v.groups, key=lambda x: x.weight).group] if v.groups else '') for v in TENIS.data.vertices]
    _vgh = CORPO.vertex_groups['P01c_sob_tenis'].index
    _HID = set(v.index for v in CORPO.data.vertices if any(g.group == _vgh and g.weight > 0.5 for g in v.groups))
    _DONO = _DONO + _dt
    _PARTE = [('oculto' if i in _HID else pt) for i, pt in enumerate(_PARTE)] + [_parte(d) for d in _dt]
    _POLYS = [p for p in _POLYS if not any(i in _HID for i in p)] + [tuple(i + _nb for i in p.vertices) for p in TENIS.data.polygons]
    _PE = {l: [_nb + i for i, d in enumerate(_dt) if d.startswith(l)] for l in ('Left', 'Right')}
    for _mb in _RAIZ:
        _lado = _mb.split('_')[1]
        _ALVOS[_mb] = {
            'corpo': [p for p in _POLYS if all(_PARTE[i] in ('tronco', 'ombro_Left', 'ombro_Right') and not (_PARTE[i] == 'ombro_' + _lado and _mb.startswith('braco')) for i in p)],
            'membro': [p for p in _POLYS if all(_PARTE[i] == _OUTRO[_mb] for i in p)],
        }

    def _malha():
        dg = bpy.context.evaluated_depsgraph_get(); out = []
        for o in (CORPO, TENIS):
            ev = o.evaluated_get(dg); me = ev.to_mesh(); M = o.matrix_world; out += [M @ v.co for v in me.vertices]; ev.to_mesh_clear()
        return out
    _v0 = _malha(); SOLA_TENIS = min(_v0[i].z for i in _HID) - min(v.z for v in _v0[_nb:])      # pose de repouso: quanto a sola desce abaixo do pé
    print("medindo com TÊNIS:", TENIS.name, len(_dt), "vértices; pele do pé fora das contas:", len(_HID))
G = arm; SK = bpy.data.objects['Skate']; DECK = bpy.data.objects['Skating_Board']; M0 = Matrix(SK['SK_M0'])
RODAS = [o for o in SK.children_recursive if o.type == 'MESH' and o.name.startswith('Wheels')]
_BAIXO = {}; _POL_BAIXO = {}; _POL_PE = {}
for _l in ('Left', 'Right'):
    _BAIXO[_l] = [i for i, dn in enumerate(_DONO) if _PARTE[i] != 'oculto' and dn.replace('Bind', '').startswith((_l + 'Leg', _l + 'Foot', _l + 'ToeBase'))]
    _s = set(_BAIXO[_l]); _POL_BAIXO[_l] = [p for p in _POLYS if all(i in _s for i in p)]
    _s = set(_PE[_l]); _POL_PE[_l] = [p for p in _POLYS if all(i in _s for i in p)]
OUTRO = {'Left': 'Right', 'Right': 'Left'}
# braço/mão × pernas (o colisao.py só mede braço × tronco e braço × braço)
_POL_PERNAS = [p for p in _POLYS if all(_PARTE[i].startswith('perna') for i in p)]
_BRACO = {l: [i for i, pt in enumerate(_PARTE) if pt == 'braco_' + l] for l in ('Left', 'Right')}


def braco_x_pernas(l, vs=None, arv=None):
    """(menor distância m — negativa = dentro, nº de vértices dentro, vértice mais fundo/perto, normal da perna para fora)."""
    vs = vs or _malha(); arv = arv or BVHTree.FromPolygons(vs, _POL_PERNAS); menor = 9.0; dentro = 0; pv = None; pn = None
    for i in _BRACO[l]:
        loc, nrm, k, d = arv.find_nearest(vs[i], 0.12)
        if loc is None: continue
        if (vs[i] - loc).dot(nrm) < 0:
            n = 0
            for dd in _DIRS:
                h = arv.ray_cast(vs[i] + dd * 0.0005, dd, 0.6)
                if h[0] is not None and h[1].dot(dd) > 0: n += 1
            if n >= 5: dentro += 1; d = -d
        if d < menor: menor = d; pv = vs[i].copy(); pn = nrm.copy()
    return menor, dentro, pv, pn
OSSOS_T = ['Hips', 'Spine2', 'Head', 'LeftLeg', 'RightLeg', 'LeftFoot', 'RightFoot', 'LeftToeBase', 'RightToeBase', 'LeftHand', 'RightHand']


def _tor(a, b):
    ra = G.data.bones[a].matrix_local.to_3x3().normalized(); rb = G.data.bones[b].matrix_local.to_3x3().normalized()
    wa = G.pose.bones[a].matrix.to_3x3().normalized(); wb = G.pose.bones[b].matrix.to_3x3().normalized()
    q = ((ra.inverted() @ rb).inverted() @ wa.inverted() @ wb).to_quaternion()
    t = math.degrees(2 * math.atan2(q.y, q.w)); return (t + 180) % 360 - 180


def _pares(l):
    return ((l + "LegTwist3Bind", l + "FootBind", "torn"), ("Hips", l + "UpLegTwist1Bind", "virilha"), (l + "UpLegTwist3Bind", l + "Leg", "joelho"))


def _dist(vs, idx, polys):
    """(menor distância m — negativa se dentro, nº vértices dentro, ponto) dos vértices idx à malha polys."""
    arv = BVHTree.FromPolygons(vs, polys); menor = 9.0; dentro = 0; onde = None
    for i in idx:
        loc, nrm, k, d = arv.find_nearest(vs[i], 0.30)
        if loc is None: continue
        if (vs[i] - loc).dot(nrm) < 0:
            n = 0
            for dd in _DIRS:
                h = arv.ray_cast(vs[i] + dd * 0.0005, dd, 0.6)
                if h[0] is not None and h[1].dot(dd) > 0: n += 1
            if n >= 5: dentro += 1; d = -d
        if d < menor: menor = d; onde = vs[i].copy()
    return menor, dentro, onde


_DECK_CACHE = {}


def dist_real(l, vs=None):
    """Menor distância REAL (m) entre a malha do pé e a malha do shape (qualquer direção: sola × tampo, sola × borda)."""
    vs = vs or _malha()
    dg = bpy.context.evaluated_depsgraph_get(); ev = DECK.evaluated_get(dg); me = ev.to_mesh(); M = DECK.matrix_world
    dv = [M @ v.co for v in me.vertices]; dp = [tuple(p.vertices) for p in me.polygons]; ev.to_mesh_clear()
    arvD = BVHTree.FromPolygons(dv, dp); arvP = BVHTree.FromPolygons(vs, _POL_PE[l]); m = 9.0
    # vértices e pontos ao longo das arestas (aresta × aresta: pé apoiado na quina do shape)
    pts = [vs[i] for i in _PE[l]]
    for pl in _POL_PE[l]:
        for k in range(len(pl)):
            a_, b_ = vs[pl[k]], vs[pl[(k + 1) % len(pl)]]
            pts += [a_.lerp(b_, s) for s in ((0.5,) if TENIS else (0.2, 0.4, 0.6, 0.8))]
    for q in pts:
        r = arvD.find_nearest(q, 0.05)
        if r[0] is not None and r[3] < m: m = r[3]
    if m < 9.0:
        c = sum(pts, Vector((0, 0, 0))) / len(pts); perto = []
        for pl in dp:
            if (dv[pl[0]] - c).length > 0.22: continue
            for k in range(len(pl)):
                a_, b_ = dv[pl[k]], dv[pl[(k + 1) % len(pl)]]; n_ = max(1, int((a_ - b_).length / 0.004))
                perto += [a_.lerp(b_, s / n_) for s in range(n_ + 1)]
        for q in perto:
            r = arvP.find_nearest(q, 0.05)
            if r[0] is not None and r[3] < m: m = r[3]
    return m


def medir_pes(vs=None):
    """Só pé×pé e perna×perna (rápido, usado pelo gerador)."""
    vs = vs or _malha()
    a = [_dist(vs, _PE[l], _POL_PE[OUTRO[l]]) for l in ('Left', 'Right')]
    b = [_dist(vs, _BAIXO[l], _POL_BAIXO[OUTRO[l]]) for l in ('Left', 'Right')]
    return min(x[0] for x in a), sum(x[1] for x in a), min(x[0] for x in b), sum(x[1] for x in b), min(b, key=lambda x: x[0])[2]


def medir_quadro():
    vs = _malha(); r = {}
    pp, ppd, pl, pld, onde = medir_pes(vs)
    r['pe_pe_mm'] = round(pp * 1000, 1); r['pe_pe_dentro'] = ppd
    r['perna_perna_mm'] = round(pl * 1000, 1); r['perna_perna_dentro'] = pld
    r['onde'] = [round(c, 4) for c in onde] if onde else None
    # membro × corpo / outro membro (colisao.py)
    mc = {}
    for mb, v in medir_todos().items():
        for alvo, (pen, nrm, cont, fundo) in v.items():
            if cont: mc[mb + 'x' + alvo] = (round(pen * 1000, 1), cont)
    r['membro_corpo'] = mc
    arvP = BVHTree.FromPolygons(vs, _POL_PERNAS); bp = [braco_x_pernas(l, vs, arvP) for l in ('Left', 'Right')]
    r['braco_perna_mm'] = round(min(b[0] for b in bp) * 1000, 1); r['braco_perna_dentro'] = sum(b[1] for b in bp)
    # pé × shape (dentro e flutuando) e pé × chão z=0
    nrm = ((SK.matrix_world @ M0.inverted()).to_3x3() @ Vector((0, 0, 1))).normalized()
    pen = pe_no_shape(DECK, nrm, 0.0); arv = _bvh_obj(DECK)
    for l in ('Left', 'Right'):
        menor = None; sobre = 0
        for i in _PE[l]:
            h = arv.ray_cast(vs[i] + nrm * 0.002, -nrm, 0.25)
            if h[0] is None: continue
            sobre += 1; d = (vs[i] - h[0]).dot(nrm)
            if menor is None or d < menor: menor = d
        r[l[0] + '_no_shape'] = sobre >= 10
        r[l[0] + '_folga_shape_mm'] = round(menor * 1000, 1) if (menor is not None and sobre >= 10) else None
        r[l[0] + '_pen_shape_mm'] = round(pen[l][0] * 1000, 1); r[l[0] + '_pen_chao_mm'] = round(pen[l][1] * 1000, 1)
        dr = dist_real(l, vs); r[l[0] + '_real_mm'] = round(dr * 1000, 1) if dr < 9 else None
        r[l[0] + '_zmin_mm'] = round(min(vs[i].z for i in _PE[l]) * 1000, 1)
    # corpo × shape e × rodas (triângulos que se cruzam)
    r['corpo_x_shape'] = corpo_x_obj(DECK); rr = {}
    for o in RODAS:
        for k, v in corpo_x_obj(o).items(): rr[k] = rr.get(k, 0) + v
    r['corpo_x_rodas'] = rr
    # biomecânica + torção
    m = bio.medir(); r['bio'] = {k: round(v, 1) for k, v in m.items()}; r['bio_fora'] = bio.fora(m)
    r['tor'] = {l[0] + k: round(_tor(x, y), 1) for l in ('Left', 'Right') for x, y, k in _pares(l)}
    # mão/braço × shape (clipes em que a mão segura o shape) — só distância
    _ms = 9.0
    for l in ('Left', 'Right'):
        for i in _BRACO[l][::3]:
            h = arv.find_nearest(vs[i], 0.10)
            if h[0] is not None and h[3] < _ms: _ms = h[3]
    r['mao_shape_mm'] = round(_ms * 1000, 1) if _ms < 9 else None
    _Ti = (SK.matrix_world @ M0.inverted()).inverted()            # posições EM RELAÇÃO AO SHAPE (é como o jogo mostra; o shape pode seguir o pé de apoio)
    r['pos'] = {o: [round(c, 5) for c in (_Ti @ (W @ P[o].head))] for o in OSSOS_T}
    r['shape_pos'] = [round(c, 5) for c in SK.matrix_world.translation]
    return r


def medir_acao(corpo, skate):
    a = bpy.data.actions[corpo]; G.animation_data.action = a
    if SK.animation_data is None: SK.animation_data_create()
    SK.animation_data.action = bpy.data.actions[skate]
    n = int(a.frame_range[1]) + 1; out = []
    for f in range(n):
        sc.frame_set(f); upd(); r = medir_quadro(); r['q'] = f; out.append(r)
    return out


def tremor(med):
    N = len(med); ruim = []
    for o in OSSOS_T:
        ps = [Vector(m['pos'][o]) for m in med]
        ac = [(ps[f + 1] - 2 * ps[f] + ps[f - 1]).length for f in range(1, N - 1)]; medn = statistics.median(ac) if ac else 0
        for f, v in enumerate(ac, 1):
            if v > max(0.015, 3 * medn): ruim.append((o, f, round(v * 100, 1)))
    return sorted(ruim, key=lambda x: -x[2])


def _pe(r, l):
    return f"{'S' if r[l + '_no_shape'] else '-'} {r[l + '_folga_shape_mm']}/{r.get(l + '_real_mm')}/{r[l + '_pen_shape_mm']}  {r[l + '_zmin_mm']}/{r[l + '_pen_chao_mm']}"


def tabela(med):
    print(" q | pé×pé mm (dentro) | perna×perna mm (dentro) | E: shape folga vertical/distância real/pen  chão zmin/pen | D: idem | membro×corpo | corpo×shape/rodas | bio fora | torção máx")
    for r in med:
        print(f"{r['q']:2d} | {r['pe_pe_mm']:6.1f} ({r['pe_pe_dentro']}) | {r['perna_perna_mm']:6.1f} ({r['perna_perna_dentro']}) | {_pe(r, 'L')} | {_pe(r, 'R')} | {r['membro_corpo'] or '0'} ; braço×perna {r['braco_perna_mm']} ({r['braco_perna_dentro']}) | {r['corpo_x_shape'] or '0'}/{r['corpo_x_rodas'] or '0'} | {r['bio_fora'] or '0'} | {max(abs(v) for v in r['tor'].values())}")
