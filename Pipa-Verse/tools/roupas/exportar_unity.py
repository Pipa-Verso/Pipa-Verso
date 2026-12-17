# 30/10/2026 — leva as 42 roupas Quebrada/Jotaz aprovadas para o catálogo próprio do Unity (ordem do Eduardo: "Pode levar pro Unity").
# Para cada peça, versão F (Esq_F) e M (Esq_M), grava tools/roupas/unity/dados/<peça>_<F|M>.json com:
#   pos/nor/uv por vértice (espaço da malha do corpo base do Unity: u = (-x, z, -y) do espaço do esqueleto no Blender),
#   tris (ordem invertida, como o importador fez ao trazer do Unity), ossos (nomes) + 4 índices/pesos por vértice,
#   esconde = triângulos do corpo base debaixo do tecido (parte*1.000.000 + triângulo, igual ao escondeBase do catálogo).
import bpy, json, os, numpy as np
from mathutils import Vector
from mathutils.bvhtree import BVHTree

SAIDA = r"D:/Pipa Verse/Pipa-Verse/tools/roupas/unity/dados/"
DENTRO, FORA = 0.004, 0.06     # raio que sai da pele: começa 4 mm para dentro, procura tecido até 6 cm para fora
MAX_INF = 4


def b2u(v):
    v = np.asarray(v, dtype=np.float64)
    return np.stack([-v[..., 0], v[..., 2], -v[..., 1]], axis=-1)


def esqueleto_de(o):
    for m in o.modifiers:
        if m.type == 'ARMATURE' and m.object: return m.object
    return o.parent


def malha_no_esqueleto(o, esq):
    """Malha sem deformação do esqueleto (pose de ligação), no espaço do esqueleto."""
    arm = [m for m in o.modifiers if m.type == 'ARMATURE']
    vis = [m.show_viewport for m in arm]
    for m in arm: m.show_viewport = False
    dg = bpy.context.evaluated_depsgraph_get(); oe = o.evaluated_get(dg)
    me = oe.to_mesh()
    M = esq.matrix_world.inverted() @ o.matrix_world
    me.transform(M)
    me.calc_loop_triangles()
    for m, v in zip(arm, vis): m.show_viewport = v
    return oe, me


def exportar_peca(nome, sexo, cabeca=False):
    o = bpy.data.objects[nome]; esq = esqueleto_de(o)
    assert esq and esq.name == 'Esq_' + sexo, (nome, esq)
    ossos_esq = set(b.name for b in esq.data.bones)
    outros = [m.type for m in o.modifiers if m.type != 'ARMATURE']
    oe, me = malha_no_esqueleto(o, esq)
    if len(me.materials) > 1: print('  AVISO', nome, 'tem', len(me.materials), 'materiais')
    uvl = me.uv_layers.get('map1') or me.uv_layers.active
    # grupos de osso -> índice
    gnome = {g.index: g.name for g in o.vertex_groups if g.name in ossos_esq}
    usados = sorted({gnome[g.group] for v in me.vertices for g in v.groups if g.group in gnome and g.weight > 1e-4})
    oi = {n: i for i, n in enumerate(usados)}
    pv = []
    for v in me.vertices:
        ws = sorted(((g.weight, oi[gnome[g.group]]) for g in v.groups if g.group in gnome and g.weight > 1e-4), reverse=True)[:MAX_INF]
        s = sum(w for w, _ in ws)
        if s <= 0: raise RuntimeError(f'{nome}: vértice {v.index} sem peso')
        ws = [(w / s, i) for w, i in ws] + [(0.0, 0)] * (MAX_INF - len(ws))
        pv.append(ws)
    # vértice Unity = (vértice Blender, uv, normal) únicos por canto
    chave, pos, nor, uv, wi, ww, tris = {}, [], [], [], [], [], []
    for t in me.loop_triangles:
        idx = []
        for li in t.loops:
            l = me.loops[li]; vi = l.vertex_index
            n = tuple(round(c, 4) for c in me.corner_normals[li].vector)
            u = tuple(round(c, 6) for c in uvl.data[li].uv) if uvl else (0.0, 0.0)
            k = (vi, u, n)
            if k not in chave:
                chave[k] = len(pos); pos.append(me.vertices[vi].co[:]); nor.append(n); uv.append(u)
                wi.append([i for _, i in pv[vi]]); ww.append([w for w, _ in pv[vi]])
            idx.append(chave[k])
        tris.append(idx[::-1])
    esconde = [] if cabeca else esconder(me, sexo)
    d = dict(nome=nome, sexo=sexo, ossos=usados, pos=np.round(b2u(pos), 6).tolist(), nor=np.round(b2u(nor), 4).tolist(),
             uv=uv, wi=wi, ww=np.round(ww, 5).tolist(), tris=tris, esconde=esconde, modificadores=outros)
    oe.to_mesh_clear()
    os.makedirs(SAIDA, exist_ok=True)
    with open(SAIDA + f"{nome.removesuffix('_M')}_{sexo}.json", 'w') as f: json.dump(d, f, separators=(',', ':'))
    return len(pos), len(tris), len(usados), len(esconde), outros


def esconder(me_roupa, sexo):
    """Triângulos do corpo base (pele e regata/cueca) cobertos pelo tecido, na pose de ligação."""
    vs = [v.co.copy() for v in me_roupa.vertices]
    ts = [tuple(t.vertices) for t in me_roupa.loop_triangles]
    bvh = BVHTree.FromPolygons(vs, ts)
    tn = [t.normal.copy() for t in me_roupa.loop_triangles]
    res = []
    for ob in bpy.data.collections['Corpo_' + sexo].objects:
        papel = ob.get('papel')
        if papel not in ('pele', 'roupa'): continue
        parte = int(ob.name.split('_')[2])
        me = ob.data; me.calc_loop_triangles()
        V = [v.co.copy() for v in me.vertices]   # a malha do corpo já está no espaço do esqueleto (importar_pecas)
        assert len(me.polygons) == len(me.loop_triangles), ob.name   # triângulo i do Unity = polígono i
        cob = []
        for p in me.polygons:
            a, b, c = (V[i] for i in p.vertices)
            n = (b - a).cross(c - a)
            if n.length < 1e-12: continue
            n.normalize()
            pts = (a, b, c, (a + b + c) / 3)
            if all(_coberto(bvh, tn, q, n) for q in pts): cob.append(p.index)
        # regata/cueca do corpo base: sai inteira só se o tecido cobre ao menos 3/4 dela (a camiseta cobre o cós da
        # cueca, mas a cueca tem de continuar lá se não houver calça); senão sai só o que está debaixo do tecido
        # (regata = parte "roupa" de cima: basta 1/4, como o recorte das roupas da loja; as faces de dentro dela não contam)
        regata = sum(v.z for v in V) / len(V) > 0.9
        if papel == 'roupa' and len(cob) * 4 >= len(me.polygons) * (1 if regata else 3): cob = list(range(len(me.polygons)))
        res += [parte * 1000000 + t for t in cob]
    return res


def _coberto(bvh, tn, q, n):
    o = q - n * DENTRO; dist = DENTRO + FORA
    for _ in range(4):
        hit, _, fi, d = bvh.ray_cast(o, n, dist)
        if hit is None: return False
        if tn[fi].dot(n) >= 0.3: return True
        o = hit + n * 1e-4; dist -= d + 1e-4
        if dist <= 0: return False
    return False
