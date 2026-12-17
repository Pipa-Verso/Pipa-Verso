# 30/10/2026 — peças do AliExpress APROVADAS (A1, A4, A5, A6, A7, A9, A11, A14, A15) prontas para o jogo pelo método do
# preparar.py: ≤ 7.500 triângulos, pesos do molde do catálogo (+ corpo onde é justo, pernas separadas nas de baixo),
# versão masculina (_M, corpo F -> corpo M) amarrada no Esq_M, medidas nas poses. Acessórios: pesos direto do corpo.
# NÃO mexe em A2, A3, A8, A10, A12, A13 (ainda em aprovação).
import bpy
import pesos, preparar as PR

CALCA = 'Ref_calca_social_F_0_roupa'
CARGO = 'A4_Ref_cargo_chill_0_roupa'
TABELA = {   # peça: (molde, tipo)   tipo: cima | baixo | saia | acessorio
    'A1_Jaqueta': ('A1_Ref_windbreaker_0_roupa', 'cima'), 'A1_Jaqueta_Roxo': ('A1_Ref_windbreaker_0_roupa', 'cima'),
    'A1_Jaqueta_Azul': ('A1_Ref_windbreaker_0_roupa', 'cima'),
    'A1_Calca': (CALCA, 'baixo'), 'A1_Calca_Roxo': (CALCA, 'baixo'), 'A1_Calca_Azul': (CALCA, 'baixo'),
    'A4_Regata_Preta': ('A6_Ref_tank_0_roupa', 'cima'), 'A4_Regata_Branca': ('A6_Ref_tank_0_roupa', 'cima'),
    'A4_Calca_Pink': (CARGO, 'baixo'), 'A4_Calca_Azul': (CARGO, 'baixo'),
    'A4_Luvas_Pretas': (None, 'acessorio'), 'A4_Luvas_Brancas': (None, 'acessorio'),
    'A5_Top_Xadrez': ('A5_Ref_tie_top_0_roupa', 'cima'), 'A5_Saia_Jeans': ('A5_Ref_saia_jeans_0_roupa', 'saia'),
    'A5_Polainas': (None, 'acessorio'), 'A5_Cinto': (None, 'acessorio'), 'A5_Lenco': (None, 'acessorio'),
    'A6_Jaqueta': ('A1_Ref_windbreaker_0_roupa', 'cima'), 'A6_Jaqueta_Verde': ('A1_Ref_windbreaker_0_roupa', 'cima'),
    'A6_Jaqueta_Azul': ('A1_Ref_windbreaker_0_roupa', 'cima'), 'A6_Jaqueta_Lilas': ('A1_Ref_windbreaker_0_roupa', 'cima'),
    'A6_Calca': (CALCA, 'baixo'), 'A6_Calca_Lilas': (CALCA, 'baixo'), 'A6_Calca_Verde': (CALCA, 'baixo'), 'A6_Calca_Azul': (CALCA, 'baixo'),
    'A6_Top': ('A5_Ref_chill_crop_0_roupa', 'cima'),
    'A7_Calca_Vermelha': (CARGO, 'baixo'), 'A7_Calca_Preta': (CARGO, 'baixo'), 'A7_Calca_Cinza': (CARGO, 'baixo'),
    'A9_Calca_azul': (CALCA, 'baixo'), 'A9_Calca_cinza': (CALCA, 'baixo'),
    'A11_Moletom': ('A1_Ref_sweater_0_roupa', 'cima'), 'A11_Moletom_Verde': ('A1_Ref_sweater_0_roupa', 'cima'),
    'A11_Moletom_Amarelo': ('A1_Ref_sweater_0_roupa', 'cima'),
    'A11_Calca': (CALCA, 'baixo'), 'A11_Calca_Verde': (CALCA, 'baixo'), 'A11_Calca_Amarelo': (CALCA, 'baixo'),
    'A14_Short_azul': (CALCA, 'baixo'), 'A14_Short_preto': (CALCA, 'baixo'),
    'A15_Short_lacos': (CALCA, 'baixo'), 'A15_Short_flores': (CALCA, 'baixo'),
}
AXILA = dict(pecas={'A1_Jaqueta', 'A6_Jaqueta', 'A4_Regata_Preta', 'A11_Moletom'}, perto=0.015, longe=0.045, suaviza=2, voltas=0, teto=0.0)   # 30/10: testes de axila não melhoraram (ver relatório)
SAIA = 'A5_Ref_saia_jeans_0_roupa'
TABELA.update({
    'A2_Vestido_roxo': (('A6_Ref_tank_0_roupa', SAIA), 'vestido'), 'A2_Short_roxo': (CALCA, 'baixo'),
    'A2_Munhequeira_roxo': (None, 'acessorio'), 'A2_Meiao': (None, 'acessorio'),
    'A3_Top_rosa': ('A5_Ref_tie_top_0_roupa', 'cima'), 'A3_Saia_rosa': (SAIA, 'saia'), 'A3_Short_forro_rosa': (CALCA, 'baixo'),
    'A3_Luva_rosa': (None, 'acessorio'), 'A3_Polaina_rosa': (None, 'acessorio'),
    'A8_Legging_flare_rosa': (CALCA, 'baixo'), 'A10_Saia_plissada_preto': (SAIA, 'saia'), 'A12_Ciclista_preto': (CALCA, 'baixo'),
    'A13_Legging_preto': (CALCA, 'baixo'), 'A13_Saia_preto': (SAIA, 'saia'),
})
LOTE2 = {   # peça preparada: variações de cor (cópias)
    'A2_Vestido_roxo': [f'A2_Vestido_{c}' for c in ('azul', 'dourado', 'rosa', 'verde', 'prata')],
    'A2_Short_roxo': [f'A2_Short_{c}' for c in ('azul', 'dourado', 'rosa', 'verde', 'prata')],
    'A2_Munhequeira_roxo': [f'A2_Munhequeira_{c}' for c in ('azul', 'dourado', 'rosa', 'verde', 'prata')], 'A2_Meiao': [],
    'A3_Top_rosa': ['A3_Top_prata'], 'A3_Saia_rosa': ['A3_Saia_prata'], 'A3_Short_forro_rosa': ['A3_Short_forro_prata'],
    'A3_Luva_rosa': ['A3_Luva_prata'], 'A3_Polaina_rosa': ['A3_Polaina_branca'],
    'A8_Legging_flare_rosa': ['A8_Legging_flare_preto', 'A8_Legging_flare_lilas'],
    'A10_Saia_plissada_preto': [f'A10_Saia_plissada_{c}' for c in ('vermelho', 'branco', 'rosa', 'marinho', 'cinza', 'vinho', 'caramelo')],
    'A12_Ciclista_preto': [f'A12_Ciclista_{c}' for c in ('branco', 'rosa', 'cinza', 'rosaclaro')],
    'A13_Legging_preto': [f'A13_Legging_{c}' for c in ('cinza', 'rosa', 'marinho', 'marrom')],
    'A13_Saia_preto': [f'A13_Saia_{c}' for c in ('cinza', 'rosa', 'marinho', 'marrom')],
}
POSES = ('bracos_cima', 'bracos_frente', 'passo', 'agachar', 'torcer')


def col_m(nome):
    base = bpy.data.objects[nome].users_collection[0].name
    return pesos.colecao(base + '_M')


def _lados(o, z_sep=0.66):
    """Lado (+1/-1) de cada vértice das pernas separadas (componente abaixo de z_sep), como em pesos.lado_pernas."""
    me = o.data; viz = [[] for _ in me.vertices]
    for e in me.edges: a, b = e.vertices; viz[a].append(b); viz[b].append(a)
    lado = {}
    for s0 in range(len(me.vertices)):
        if s0 in lado or me.vertices[s0].co.z >= z_sep: continue
        comp, pilha = [s0], [s0]; lado[s0] = 0
        while pilha:
            v = pilha.pop()
            for w in viz[v]:
                if w not in lado and me.vertices[w].co.z < z_sep: lado[w] = 0; comp.append(w); pilha.append(w)
        xs = [me.vertices[i].co.x for i in comp]
        if min(xs) < -0.02 and max(xs) > 0.02:          # short: as pernas se unem na barra da virilha -> lado pelo x
            for i in comp: lado[i] = 1 if me.vertices[i].co.x > 0 else -1
        else:
            sx = 1 if sum(xs) > 0 else -1
            for i in comp: lado[i] = sx
    return lado


def lado_pernas2(o, z_duro=0.60, z_sep=0.66):
    """pesos.lado_pernas com o lado certo também nos shorts (componente única nas duas pernas)."""
    lado = _lados(o, z_sep); nomes = {g.index: g.name for g in o.vertex_groups}
    for v in o.data.vertices:
        if v.index not in lado: continue
        oposto = 'Right' if lado[v.index] > 0 else 'Left'
        k = 1.0 if v.co.z <= z_duro else max(0.0, (z_sep - v.co.z) / (z_sep - z_duro))
        if abs(v.co.x) < 0.006: k *= abs(v.co.x) / 0.006         # bem no meio da virilha: as duas pernas
        ws = []; tot = 0.0
        for g in v.groups:
            n = nomes[g.group]; w = g.weight
            if n.startswith(oposto) and n[len(oposto):] in pesos.PERNA_OSSOS: w *= (1 - k)
            ws.append((g.group, w)); tot += w
        if tot <= 1e-6: continue
        for gi, w in ws: o.vertex_groups[gi].add([v.index], w / tot, 'REPLACE')


def forca_coxa(o, z0=0.70, z1=0.62):
    """Barra de short / perna de calça segue a COXA: abaixo de z0 o peso do quadril/coluna passa aos poucos para os ossos
    da coxa do próprio lado (no agachar a barra de trás ficava presa ao quadril e esticava em pontas)."""
    lado = _lados(o); nomes = {g.index: g.name for g in o.vertex_groups}
    def gi(n):
        if n not in o.vertex_groups: o.vertex_groups.new(name=n)
        return o.vertex_groups[n].index
    for v in o.data.vertices:
        if v.index not in lado or v.co.z > z0: continue
        sx = 'Left' if lado[v.index] > 0 else 'Right'
        k = min(1.0, (z0 - v.co.z) / (z0 - z1)); k = k * k * (3 - 2 * k)
        w = {g.group: g.weight for g in v.groups}
        tronco = sum(x for g, x in w.items() if nomes[g] in ('HipsBind', 'SpineBind', 'Spine1Bind', 'Spine2Bind'))
        if tronco <= 0: continue
        mover = tronco * k
        for g in list(w):
            if nomes[g] in ('HipsBind', 'SpineBind', 'Spine1Bind', 'Spine2Bind'): w[g] *= (1 - k)
        a, b = gi(sx + 'UpLegTwist1Bind'), gi(sx + 'UpLegTwist2Bind')
        w[a] = w.get(a, 0) + mover * 0.7; w[b] = w.get(b, 0) + mover * 0.3
        tot = sum(w.values())
        for g, x in w.items(): o.vertex_groups[g].add([v.index], x / tot, 'REPLACE')


def processar(nome):
    ref, tipo = TABELA[nome]
    o = bpy.data.objects[nome]
    for m in [m for m in o.modifiers if m.type == 'ARMATURE']: o.modifiers.remove(m)
    o.parent = None; o.matrix_world.identity()
    a, d = PR.reduzir(o)
    if tipo == 'acessorio':
        o.vertex_groups.clear()
        pesos.misturar_corpo(o, perto=10.0, longe=20.0)        # tudo do corpo (ponto mais perto da pele)
        pesos.limpar_pesos(o, suaviza=1)
        # 30/10: ponta_na_perna testado no cinto e DESFEITO (a ponta não toca a coxa; quem entra é a faixa da frente)
    elif tipo == 'vestido':                                   # corpo do molde de regata, saia do molde de saia, misturados pela altura
        pesos_vestido(o, bpy.data.objects[ref[0]], bpy.data.objects[ref[1]])
        pesos.misturar_corpo(o); pesos.limpar_pesos(o)
    else:
        pesos.copiar_pesos(o, bpy.data.objects[ref])
        if tipo == 'baixo':
            pesos.misturar_corpo(o, perto=0.06, longe=0.12)    # virilha/coxa seguem a pele (a pele furava na frente)
            forca_coxa(o)
        else:
            pesos.misturar_corpo(o, perto=AXILA['perto'], longe=AXILA['longe']) if nome in AXILA['pecas'] else pesos.misturar_corpo(o)
        pesos.limpar_pesos(o, suaviza=AXILA['suaviza'] if nome in AXILA['pecas'] else 2)
        if tipo == 'baixo': print('  órfãos (peso da outra perna):', corrigir_orfaos(o)); lado_pernas2(o); lado_x(o)
        if nome in AXILA['pecas']: axila_segue_braco(o, teto=AXILA['teto']); print('  axila: suavizados', suavizar_regiao(o, voltas=AXILA['voltas']))
    nm = nome + '_M'; old = bpy.data.objects.get(nm)
    if old: bpy.data.objects.remove(old)
    om = o.copy(); om.data = o.data.copy(); om.name = nm; om.data.name = nm
    for c in list(om.users_collection): c.objects.unlink(om)
    col_m(nome).objects.link(om)
    for m in list(om.modifiers): om.modifiers.remove(m)
    om.parent = None; om.matrix_world.identity()
    pesos.para_masculino(om.data)
    pesos.amarrar(o, bpy.data.objects['Esq_F'])
    pesos.amarrar(om, bpy.data.objects['Esq_M']); om.matrix_parent_inverse.identity(); om.location = (0, 0, 0)
    bpy.context.view_layer.update()
    return a, d


def rodar(nomes, poses=POSES):
    for n in nomes:
        try:
            a, d = processar(n)
            med = medir_dentro(n, 'F', poses)
            print('PREP', n, 'tri', a, '->', d, med)
        except Exception as e:
            import traceback; print('FALHOU', n, repr(e)); traceback.print_exc()


ZOOM_CIMA = [('frente', 'frente', (0.0, 0.0, 1.00), 1.0), ('34', '34', (0.0, 0.0, 1.00), 1.0)]
ZOOM_BAIXO = [('frente', 'frente', (0.0, -0.02, 0.50), 1.3), ('34', '34', (0.0, -0.02, 0.50), 1.3)]


def fotos_pose(nome, poses=('bracos_cima', 'passo', 'agachar'), tipo=None):
    """Fotos da peça F vestida no corpo em cada pose (zoom nas juntas que importam para o tipo)."""
    import foto, poses as P
    o = bpy.data.objects[nome]; col = o.users_collection[0]; esq = bpy.data.objects['Esq_F']
    for x in col.objects: x.hide_viewport = (x != o)
    tipo = tipo or TABELA[nome][1]
    zs = ZOOM_CIMA if tipo == 'cima' else ZOOM_BAIXO
    saidas = []
    for ps in poses:
        P.aplicar(esq, ps)
        for (z, v, c, d) in zs:
            saidas.append(foto.ver(f'aj_P_{nome}_{ps}_{z}', ['Corpo_F', col.name], v, perto=(c, d)))
    P.zerar(esq)
    for x in col.objects: x.hide_viewport = False
    return saidas


def mesma_malha(a, b):
    """Variações de cor: mesma malha e mesmo UV (só o material muda)?"""
    import numpy as np
    ma, mb = a.data, b.data
    if len(ma.vertices) != len(mb.vertices) or len(ma.polygons) != len(mb.polygons): return False
    ca = np.zeros(len(ma.vertices) * 3); cb = np.zeros_like(ca)
    ma.vertices.foreach_get('co', ca); mb.vertices.foreach_get('co', cb)
    if np.abs(ca - cb).max() > 1e-6: return False
    ua, ub = ma.uv_layers.get('map1'), mb.uv_layers.get('map1')
    if not ua or not ub: return False
    xa = np.zeros(len(ma.loops) * 2); xb = np.zeros_like(xa); ua.data.foreach_get('uv', xa); ub.data.foreach_get('uv', xb)
    return np.abs(xa - xb).max() < 1e-6


def variante(base, nome):
    """A variação vira cópia da peça já preparada (malha reduzida, pesos, _M) com o PRÓPRIO material."""
    for suf in ('', '_M'):
        b = bpy.data.objects[base + suf]; old = bpy.data.objects[nome + suf] if (nome + suf) in bpy.data.objects else None
        mats = list(old.data.materials) if old else list(bpy.data.objects[nome].data.materials)
        cols = list(old.users_collection) if old else list(b.users_collection)
        if old: bpy.data.objects.remove(old)
        n = b.copy(); n.data = b.data.copy(); n.name = nome + suf; n.data.name = nome + suf
        for c in list(n.users_collection): c.objects.unlink(n)
        for c in cols: c.objects.link(n)
        n.data.materials.clear()
        for m in mats: n.data.materials.append(m)
    return True


def medir_dentro(nome, s='F', poses=POSES, tol=0.002):
    """Pelo lado da peça (não depende da normal da peça): vértices da peça que ficam DENTRO do corpo posado
    (atrás da pele mais perto, além de 'tol'). Devolve {pose: (pior mm, quantos, esticar p99)}."""
    import numpy as np, poses as P
    from mathutils.bvhtree import BVHTree
    o = bpy.data.objects[nome]; esq = bpy.data.objects['Esq_' + s]; P.zerar(esq)
    pele = [bpy.data.objects[f'Corpo_{s}_{p}'] for p in ('3_pele', '6_pele')]
    cv0, _, ce = P.malha(o)
    bv0, bt = P.juntar(pele); b0 = BVHTree.FromPolygons(bv0, bt)
    ja = set()
    for i, p in enumerate(cv0):                       # quem já está dentro em repouso não conta (ex.: forro que encosta)
        h = b0.find_nearest(p)
        if h[0] is not None and (p - h[0]).dot(h[1]) < -tol: ja.add(i)
    out = {}
    for ps in poses:
        P.aplicar(esq, ps)
        bv, _ = P.juntar(pele); bvh = BVHTree.FromPolygons(bv, bt); cv, _, _ = P.malha(o)
        prof = []
        for i, p in enumerate(cv):
            if i in ja: continue
            h = bvh.find_nearest(p)
            if h[0] is None: continue
            d = (p - h[0]).dot(h[1])
            if d < -tol: prof.append(-d)
        e = P.esticar(cv0, cv, ce)
        out[ps] = (round(max(prof) * 1000, 1) if prof else 0.0, len(prof), round(float(np.percentile(e, 99)), 2))
    P.zerar(esq)
    return out


def separar_ponte(o, zmax=0.60, xmax=0.02):
    """Algumas calças vieram com as pernas costuradas uma na outra pela parte de dentro (faces atravessando o meio
    abaixo da virilha): no passo isso vira uma membrana esticada. Tira essas faces (só as que têm vértices dos dois
    lados, perto do meio) e diz quantas bordas novas ficaram."""
    import bmesh
    bm = bmesh.new(); bm.from_mesh(o.data)
    ruins = [f for f in bm.faces if min(v.co.z for v in f.verts) < zmax and max(abs(v.co.x) for v in f.verts) < xmax
             and any(v.co.x > 1e-5 for v in f.verts) and any(v.co.x < -1e-5 for v in f.verts)]
    b0 = sum(1 for e in bm.edges if e.is_boundary)
    bmesh.ops.delete(bm, geom=ruins, context='FACES')
    bmesh.ops.delete(bm, geom=[v for v in bm.verts if not v.link_faces], context='VERTS')
    b1 = sum(1 for e in bm.edges if e.is_boundary)
    bm.to_mesh(o.data); bm.free(); o.data.update()
    return len(ruins), b1 - b0


def lado_x(o, z0=0.70, z1=0.64, x_min=0.012):
    """Na virilha (onde as pernas ainda são uma peça só) o lado vem do x: tira aos poucos o peso da perna do outro lado."""
    nomes = {g.index: g.name for g in o.vertex_groups}
    for v in o.data.vertices:
        if v.co.z > z0 or abs(v.co.x) < x_min: continue
        k = min(1.0, (z0 - v.co.z) / (z0 - z1)) * min(1.0, (abs(v.co.x) - x_min) / 0.01)
        oposto = 'Right' if v.co.x > 0 else 'Left'
        ws = [(g.group, g.weight * ((1 - k) if nomes[g.group].startswith(oposto) and nomes[g.group][len(oposto):] in pesos.PERNA_OSSOS else 1))
              for g in v.groups]
        tot = sum(w for _, w in ws)
        if tot <= 0: continue
        for gi, w in ws: o.vertex_groups[gi].add([v.index], w / tot, 'REPLACE')


def restaurar_malha(nome, backup=r"D:/Pipa Verse/Pipa-Verse/Roupas/Meninas/Conjuntos_Ali_antes_pesos_2026-10-30.blend"):
    """Volta a malha da peça para a do arquivo de antes dos pesos (mantém o material atual)."""
    o = bpy.data.objects[nome]; mats = list(o.data.materials)
    with bpy.data.libraries.load(backup) as (src, dst): dst.objects = [nome]
    ob = dst.objects[0]; me = ob.data; bpy.data.objects.remove(ob)
    velho = o.data; o.data = me; me.name = nome
    me.materials.clear()
    for m in mats: me.materials.append(m)
    if velho.users == 0: bpy.data.meshes.remove(velho)
    o.vertex_groups.clear()


def separar_pernas_costuradas(o, zmax=0.60, faixa=0.02, folga=0.0015):
    """Pernas costuradas pela parte de dentro: rasga a malha na linha onde as faces trocam de lado (centro da face x>0
    / x<0) abaixo de zmax e afasta cada lado do meio ('folga') — duas pernas fechadas, sem buraco nem membrana."""
    import bmesh
    bm = bmesh.new(); bm.from_mesh(o.data)
    lado = {f: (1 if f.calc_center_median().x > 0 else -1) for f in bm.faces}
    corte = [e for e in bm.edges if len(e.link_faces) == 2 and min(v.co.z for v in e.verts) < zmax
             and max(abs(v.co.x) for v in e.verts) < faixa and lado[e.link_faces[0]] != lado[e.link_faces[1]]]
    bmesh.ops.split_edges(bm, edges=corte)
    movidos = 0
    for v in bm.verts:
        if v.co.z >= zmax + 0.01 or abs(v.co.x) > faixa or not v.link_faces: continue
        s = 1 if sum(lado.get(f, 0) for f in v.link_faces) > 0 else -1
        w = 1.0 if v.co.z < zmax else 1 - (v.co.z - zmax) / 0.01
        alvo = max(v.co.x * s, folga * w)
        if alvo != v.co.x * s: v.co.x = alvo * s; movidos += 1
    bm.to_mesh(o.data); bm.free(); o.data.update()
    return len(corte), movidos


def afastar_pernas(o, z_sep=0.60, folga=0.004):
    """Depois do rasgo: cada perna (componente abaixo de z_sep) fica do seu lado do meio (bermuda.separar_pernas)."""
    import bmesh, bermuda
    bm = bmesh.new(); bm.from_mesh(o.data)
    bermuda.separar_pernas(bm, folga=folga, z_sep=z_sep)
    bm.to_mesh(o.data); bm.free(); o.data.update()


def corrigir_orfaos(o, voltas=6):
    """Vértice de perna que só tinha peso da OUTRA perna (dobra fina da barra puxava peso do lado errado; o lado_pernas
    não mexe quando tudo é do outro lado) passa a ter a média dos vizinhos bons do próprio lado."""
    lado = _lados(o); nomes = {g.index: g.name for g in o.vertex_groups}; me = o.data
    viz = [[] for _ in me.vertices]
    for e in me.edges: a, b = e.vertices; viz[a].append(b); viz[b].append(a)
    def ruim(i):
        if i not in lado: return False
        op = 'Right' if lado[i] > 0 else 'Left'
        w_op = sum(g.weight for g in me.vertices[i].groups if nomes[g.group].startswith(op) and nomes[g.group][len(op):] in pesos.PERNA_OSSOS)
        return w_op > 0.3
    ruins = {i for i in lado if ruim(i)}; total = len(ruins)
    for _ in range(voltas):
        if not ruins: break
        feitos = set()
        for i in ruins:
            bons = [j for j in viz[i] if j not in ruins]
            if not bons: continue
            acc = {}
            for j in bons:
                for g in me.vertices[j].groups: acc[g.group] = acc.get(g.group, 0) + g.weight / len(bons)
            for g in o.vertex_groups: g.remove([i])
            for gi, w in acc.items(): o.vertex_groups[gi].add([i], w, 'REPLACE')
            feitos.add(i)
        ruins -= feitos
    return total, len(ruins)


def suavizar_regiao(o, voltas=30, x0=0.08, z0=0.90, z1=1.22, forca=0.7):
    """Pesos da axila/ombro espalhados numa faixa maior (Laplaciano pela malha da peça, só na região do ombro): a troca
    braço -> tronco deixa de ser um degrau curto que estica 10-20x na axila quando o braço sobe."""
    import numpy as np
    me = o.data; nv = len(me.vertices); ng = len(o.vertex_groups)
    W = np.zeros((nv, ng))
    for v in me.vertices:
        for g in v.groups: W[v.index, g.group] = g.weight
    P = np.array([v.co[:] for v in me.vertices])
    sel = (np.abs(P[:, 0]) > x0) & (P[:, 2] > z0) & (P[:, 2] < z1)
    # peso suave nas bordas da região
    a = np.clip((np.abs(P[:, 0]) - x0) / 0.03, 0, 1) * np.clip((P[:, 2] - z0) / 0.03, 0, 1) * np.clip((z1 - P[:, 2]) / 0.03, 0, 1)
    viz = [[] for _ in range(nv)]
    for e in me.edges: i, j = e.vertices; viz[i].append(j); viz[j].append(i)
    idx = np.nonzero(sel)[0]
    for _ in range(voltas):
        N = W.copy()
        for i in idx:
            if viz[i]: N[i] = W[viz[i]].mean(0)
        W[idx] = W[idx] * (1 - forca * a[idx, None]) + N[idx] * (forca * a[idx, None])
    for g in o.vertex_groups: g.remove(list(map(int, idx)))
    for gi, g in enumerate(o.vertex_groups):
        for i in idx:
            if W[i, gi] > 1e-4: g.add([int(i)], float(W[i, gi]), 'REPLACE')
    pesos.limpar_pesos(o, suaviza=0)
    return int(sel.sum())


def axila_segue_braco(o, x0=0.10, x1=0.17, z0=0.88, z1=1.03, teto=0.6):
    """O pano da axila (lado do tronco logo abaixo do braço) acompanha parte do braço: a dobra que estica deixa de ficar
    só na costura da axila e se espalha pelo lado do tronco."""
    def gi(n):
        if n not in o.vertex_groups: o.vertex_groups.new(name=n)
        return o.vertex_groups[n].index
    for v in o.data.vertices:
        ax = abs(v.co.x)
        if ax < x0 or v.co.z < z0 or v.co.z > z1 + 0.04: continue
        fx = min(1.0, (ax - x0) / (x1 - x0)); fz = min(1.0, (v.co.z - z0) / (z1 - z0))
        if v.co.z > z1: fz = max(0.0, 1 - (v.co.z - z1) / 0.04)
        f = teto * fx * fx * (3 - 2 * fx) * fz
        if f <= 0.01: continue
        s = 'Left' if v.co.x > 0 else 'Right'
        w = {g.group: g.weight for g in v.groups}
        braco = sum(x for g, x in w.items() if o.vertex_groups[g].name.startswith(s + 'Arm'))
        if braco >= f: continue
        add = f - braco; esc = (1 - f) / max(1e-6, 1 - braco)
        novo = {g: (x if o.vertex_groups[g].name.startswith(s + 'Arm') else x * esc) for g, x in w.items()}
        a = gi(s + 'ArmTwist1Bind'); novo[a] = novo.get(a, 0) + add
        tot = sum(novo.values())
        for g, x in novo.items(): o.vertex_groups[g].add([v.index], x / tot, 'REPLACE')


def folga_ombro(o, mm=0.003, x0=0.08, z0=1.08):
    """Ombro: o alto do ombro comprime ao subir o braço e a pele passava 2-7 mm pela roupa. Dá 'mm' de folga a mais
    (para fora da pele, só onde a peça está a < 8 mm dela), sumindo suave nas bordas da região."""
    from mathutils.bvhtree import BVHTree
    import camisa
    corpo = camisa.corpo_bvh(); n = 0
    for v in o.data.vertices:
        ax = abs(v.co.x)
        if ax < x0 or v.co.z < z0: continue
        h = corpo.find_nearest(v.co)
        if h[0] is None: continue
        d = (v.co - h[0]).dot(h[1])
        if d > 0.016: continue
        f = min(1.0, (ax - x0) / 0.03) * min(1.0, (v.co.z - z0) / 0.03)
        v.co = v.co + h[1] * mm * f; n += 1
    o.data.update(); return n


def ponta_na_perna(o, z_topo=0.76, trans=0.06):
    """Ponta pendurada (cinto/faixa): abaixo de z_topo segue a COXA do lado onde cai e, abaixo do joelho, a canela —
    no agachar ela acompanha a perna em vez de ficar presa ao quadril e entrar na coxa."""
    import numpy as np
    P = np.array([v.co[:] for v in o.data.vertices]); ponta = P[:, 2] < z_topo
    s = 'Left' if P[ponta, 0].mean() > 0 else 'Right'
    def gi(n):
        if n not in o.vertex_groups: o.vertex_groups.new(name=n)
        return o.vertex_groups[n].index
    def ossos(z):
        if z > 0.60: return [(s + 'UpLegTwist1Bind', 0.6), (s + 'UpLegTwist2Bind', 0.4)]
        if z > 0.47: return [(s + 'UpLegTwist2Bind', 0.4), (s + 'UpLegTwist3Bind', 0.6)]
        if z > 0.40: return [(s + 'UpLegTwist3Bind', 0.5), (s + 'LegTwist1Bind', 0.5)]
        return [(s + 'LegTwist1Bind', 0.6), (s + 'LegTwist2Bind', 0.4)]
    n = 0
    for v in o.data.vertices:
        if v.co.z >= z_topo: continue
        k = min(1.0, (z_topo - v.co.z) / trans); k = k * k * (3 - 2 * k)
        w = {g.group: g.weight * (1 - k) for g in v.groups}
        for nm, x in ossos(v.co.z):
            a = gi(nm); w[a] = w.get(a, 0) + x * k
        tot = sum(w.values())
        for g in o.vertex_groups: g.remove([v.index])
        for g, x in w.items():
            if x / tot > 1e-4: o.vertex_groups[g].add([v.index], x / tot, 'REPLACE')
        n += 1
    return s, n


def ombro_no_ombro(o, frac=0.5, x0=0.09, x1=0.14, z0=1.09, z1=1.20):
    """Alto do ombro: passa 'frac' do peso dos ossos do braço para o ShoulderBind do mesmo lado."""
    for v in o.data.vertices:
        ax = abs(v.co.x)
        if ax < x0 or v.co.z < z0 or v.co.z > z1: continue
        f = frac * min(1.0, (ax - x0) / (x1 - x0)) * min(1.0, (v.co.z - z0) / 0.03)
        s = 'Left' if v.co.x > 0 else 'Right'
        w = {g.group: g.weight for g in v.groups}
        mov = 0.0
        for g in list(w):
            if o.vertex_groups[g].name.startswith(s + 'Arm'): mov += w[g] * f; w[g] *= (1 - f)
        if mov <= 0: continue
        if s + 'ShoulderBind' not in o.vertex_groups: o.vertex_groups.new(name=s + 'ShoulderBind')
        a = o.vertex_groups[s + 'ShoulderBind'].index; w[a] = w.get(a, 0) + mov
        for g, x in w.items(): o.vertex_groups[g].add([v.index], x, 'REPLACE')


def pesos_vestido(o, ref_cima, ref_saia, z_saia=0.72, z_cima=0.82):
    """Vestido: acima de z_cima pesos da regata do catálogo, abaixo de z_saia os da saia, entre eles a mistura."""
    import numpy as np
    tmp = o.copy(); tmp.data = o.data.copy(); bpy.context.scene.collection.objects.link(tmp)
    pesos.copiar_pesos(o, ref_cima); pesos.copiar_pesos(tmp, ref_saia)
    nomes = sorted({g.name for g in o.vertex_groups} | {g.name for g in tmp.vertex_groups})
    for n in nomes:
        if n not in o.vertex_groups: o.vertex_groups.new(name=n)
    def M(ob):
        W = np.zeros((len(ob.data.vertices), len(nomes))); gi = {g.index: nomes.index(g.name) for g in ob.vertex_groups}
        for v in ob.data.vertices:
            for g in v.groups: W[v.index, gi[g.group]] = g.weight
        s_ = W.sum(1, keepdims=True); s_[s_ == 0] = 1; return W / s_
    A, B = M(o), M(tmp)
    z = np.array([v.co.z for v in o.data.vertices]); t = np.clip((z - z_saia) / (z_cima - z_saia), 0, 1)[:, None]
    W = A * t + B * (1 - t)
    bpy.data.objects.remove(tmp)
    for g in o.vertex_groups: g.remove(range(len(z)))
    for k, n in enumerate(nomes):
        g = o.vertex_groups[n]
        for i in np.nonzero(W[:, k] > 1e-4)[0]: g.add([int(i)], float(W[i, k]), 'REPLACE')


def lote2(bases):
    for b in bases:
        iguais = {v: mesma_malha(bpy.data.objects[b], bpy.data.objects[v]) for v in LOTE2[b]}   # antes de reduzir a base
        rodar([b])
        for v in LOTE2[b]:
            if iguais[v]: variante(b, v); print('VARIANTE', v, '<-', b)
            else:
                TABELA[v] = TABELA[b]; rodar([v]); print('PREPARADA À PARTE (malha diferente)', v)
