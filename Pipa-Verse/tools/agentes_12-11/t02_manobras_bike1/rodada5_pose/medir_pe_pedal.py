# t02 rodada5-pose (13/11/2026) — mede, NA MALHA, o pé (tênis do jogador Tenis_T2_M + pé do corpo) contra o SEU pedal da BMX,
# e a mão contra a manopla, em cada quadro de uma ação. Pedal: caixa chanfrada convexa (48 vért.) → dentro = lado de dentro da
# face mais perto; profundidade = distância a essa face. Folga = menor distância de vértice de fora à malha do pedal.
# Uso (MCP): exec(open(ESTE, encoding='utf-8').read()); r = medir_acao('pedalar_sentado_bmx_APROVADA', None)
import bpy
from mathutils import Vector
from mathutils.bvhtree import BVHTree

G = bpy.data.objects['Genies']; CORPO = bpy.data.objects['Default']; TENIS = bpy.data.objects['Tenis_T2_M_unity']
R = bpy.data.objects['BMX_Azul']
PEDAIS = {'Left': 'Pedal', 'Right': 'Pedal.001'}

def _lados(o, pref_pe=True):
    grp = {g.index: g.name for g in o.vertex_groups}; out = {'Left': [], 'Right': []}; maos = {'Left': [], 'Right': []}
    for v in o.data.vertices:
        if not v.groups: continue
        n = grp[max(v.groups, key=lambda x: x.weight).group]
        for l in ('Left', 'Right'):
            if n.startswith(l) and ('Foot' in n or 'ToeBase' in n or 'LegTwist3' in n): out[l].append(v.index)
            if n.startswith(l + 'Hand'): maos[l].append(v.index)
    return out, maos
_PE_T, _ = _lados(TENIS); _PE_C, _MAO_C = _lados(CORPO)

def _vs(o):
    dg = bpy.context.evaluated_depsgraph_get(); ev = o.evaluated_get(dg); me = ev.to_mesh(); M = o.matrix_world
    vs = [M @ v.co for v in me.vertices]; ps = [tuple(p.vertices) for p in me.polygons]; ev.to_mesh_clear(); return vs, ps

def _arv(o):
    """Casco convexo da peça no mundo: lista de planos (normal para fora, d) + BVH do casco para a folga."""
    import bmesh
    vs, ps = _vs(o); bm = bmesh.new()
    for v in vs: bm.verts.new(v)
    bm.verts.ensure_lookup_table(); r = bmesh.ops.convex_hull(bm, input=bm.verts)
    for g in r.get('geom_interior', []) + r.get('geom_unused', []):
        if isinstance(g, bmesh.types.BMVert) and g.is_valid and not g.link_faces: bm.verts.remove(g)
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    c = sum((v.co for v in bm.verts), Vector()) / len(bm.verts); planos = []
    for f in bm.faces:
        n = f.normal.copy(); q = f.calc_center_median()
        if (q - c).dot(n) < 0: n = -n
        planos.append((n, n.dot(q)))
    arv = BVHTree.FromBMesh(bm); bm.free(); return (planos, arv)

def _contato(pts, casco, raio=0.30, up=None):
    """folga (m) = menor distância de vértice de fora ao casco; dentro (m) = profundidade até a face mais perto;
    sobe (m) = quanto o vértice mais fundo precisa subir (no 'para cima' da bike) para sair pelo topo do pedal."""
    planos, arv = casco; folga = 9.9; dentro = 0.0; nd = 0; sobe = 0.0
    for p in pts:
        s = max(n.dot(p) - d for n, d in planos)          # < 0 = dentro de todos os planos
        if s < 0:
            dentro = max(dentro, -s); nd += 1
            if up is not None:
                t = min(((d - n.dot(p)) / n.dot(up) for n, d in planos if n.dot(up) > 1e-6), default=0.0)
                sobe = max(sobe, t)
        else:
            loc, nrm, idx, dd = arv.find_nearest(p, raio)
            if loc is not None: folga = min(folga, dd)
    return folga, dentro, nd, sobe


def _sola_sobre_pedal(pedal, arv_tenis, up, passo=0.004):
    """Grade sobre o TOPO do pedal: em cada ponto, raio de cima para baixo acha o topo do pedal e a face mais baixa do tênis
    acima/abaixo dele (sola). Devolve (pen, gap): pen = quanto a sola está abaixo do topo (m, 0 = não entra), gap = menor
    distância sola→topo onde o tênis cobre o pedal (m). Pega o caso que o teste por vértice não pega: a face da sola
    atravessada pelo pedal sem nenhum vértice do tênis dentro dele."""
    pv, pp = _vs(pedal); ap = BVHTree.FromPolygons(pv, pp)
    Mi = R.matrix_world.to_3x3().inverted(); loc_ = [Mi @ v for v in pv]
    xs = [v.x for v in loc_]; ys = [v.y for v in loc_]; zs = [v.z for v in loc_]
    Mb = R.matrix_world.to_3x3(); pen = 0.0; gap = 9.9; ncob = 0
    x = min(xs) + 0.002
    while x < max(xs) - 0.002:
        y = min(ys) + 0.002
        while y < max(ys) - 0.002:
            alto = Mb @ Vector((x, y, max(zs) + 0.30))
            h = ap.ray_cast(alto, -up, 0.6)
            if h[0] is not None:
                topo = h[0]
                # todas as faces do tênis na vertical deste ponto (de cima para baixo)
                o = alto; baixo = None
                for _ in range(40):
                    t = arv_tenis.ray_cast(o, -up, 0.8)
                    if t[0] is None: break
                    baixo = t[0]; o = t[0] - up * 1e-5
                if baixo is not None and (alto - baixo).dot(up) < 0.45:
                    ncob += 1; dz = (baixo - topo).dot(up)
                    if dz < 0: pen = max(pen, -dz)
                    else: gap = min(gap, dz)
            y += passo
        x += passo
    return pen, gap, ncob

def medir_quadro():
    vt, pt = _vs(TENIS); vc, _ = _vs(CORPO); out = {}; arvT = BVHTree.FromPolygons(vt, pt)
    for l, pn in PEDAIS.items():
        arv = _arv(bpy.data.objects[pn])
        up = (bpy.data.objects[pn].matrix_world.to_3x3() @ Vector((0, 0, 1))).normalized()
        up = (R.matrix_world.to_3x3() @ Vector((0, 0, 1))).normalized()
        ft, dt, nt, st = _contato([vt[i] for i in _PE_T[l]], arv, up=up)
        fc, dc, nc, scp = _contato([vc[i] for i in _PE_C[l]], arv, up=up)
        out['pe_' + l] = {'folga_mm': round(min(ft, fc) * 1000, 2), 'dentro_tenis_mm': round(dt * 1000, 2), 'n_tenis': nt,
                          'dentro_corpo_mm': round(dc * 1000, 2), 'n_corpo': nc}
        pen, gap, ncob = _sola_sobre_pedal(bpy.data.objects[pn], arvT, up)
        out['pe_' + l]['sola_dentro_mm'] = round(pen * 1000, 2); out['pe_' + l]['sola_folga_mm'] = round(gap * 1000, 2) if ncob else None
        out['pe_' + l]['sobe_mm'] = round(max(st, scp, pen) * 1000, 2)
        out['pe_' + l]['PE_X_PEDAL_mm'] = round(-max(st, scp, pen) * 1000, 2) if max(st, scp, pen) > 0 else (round(min(gap, ft) * 1000, 2) if ncob else round(ft * 1000, 2))
    grips = [bpy.data.objects[n] for n in ('Grip', 'Grip.001')]
    for l in ('Left', 'Right'):
        mh = G.matrix_world @ G.pose.bones[l + 'Hand'].head
        gp = min(grips, key=lambda o: (o.matrix_world.translation - mh).length)
        f, d, n, _s = _contato([vc[i] for i in _MAO_C[l]], _arv(gp))
        out['mao_' + l] = {'manopla': gp.name, 'folga_mm': round(f * 1000, 2), 'dentro_mm': round(d * 1000, 2)}
    return out

def medir_acao(acao, acao_bike=None, q0=None, q1=None):
    sc = bpy.context.scene; G.animation_data.action = bpy.data.actions[acao]
    if G.animation_data.action_slot is None: G.animation_data.action_slot = G.animation_data.action.slots[0]
    R.animation_data_create(); R.animation_data.action = bpy.data.actions[acao_bike] if acao_bike else None
    if acao_bike and R.animation_data.action_slot is None: R.animation_data.action_slot = R.animation_data.action.slots[0]
    fr = bpy.data.actions[acao].frame_range; a = int(fr[0]) if q0 is None else q0; b = int(fr[1]) if q1 is None else q1
    res = {}
    for f in range(a, b + 1):
        sc.frame_set(f); bpy.context.view_layer.update(); res[f] = medir_quadro()
    return res
