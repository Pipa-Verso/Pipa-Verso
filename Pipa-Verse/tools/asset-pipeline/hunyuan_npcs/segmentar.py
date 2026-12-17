"""Segmenta a malha Hunyuan em regioes de cor (candidatas a pele/roupa/cabelo).

Cada face recebe a cor media da textura nos seus cantos; as cores sao
agrupadas (k-means em Lab) e os grupos ficam num atributo de face 'regiao'.
Uma cor de diagnostico por grupo e gravada como Color Attribute para ver na
viewport.
"""
import bpy
import numpy as np

DIAG = [(0.9, 0.1, 0.1), (0.1, 0.8, 0.1), (0.1, 0.3, 0.9), (0.95, 0.85, 0.1), (0.8, 0.1, 0.8),
        (0.1, 0.85, 0.85), (1.0, 0.5, 0.0), (0.5, 0.5, 0.5), (0.3, 0.15, 0.05), (1, 1, 1)]


def _textura(obj):
    for slot in obj.material_slots:
        nt = slot.material.node_tree
        for n in nt.nodes:
            if n.type == 'TEX_IMAGE' and n.image:
                return n.image
    raise RuntimeError('sem textura')


def _rgb_para_lab(rgb):
    c = np.where(rgb > 0.04045, ((rgb + 0.055) / 1.055) ** 2.4, rgb / 12.92)
    M = np.array([[0.4124, 0.3576, 0.1805], [0.2126, 0.7152, 0.0722], [0.0193, 0.1192, 0.9505]])
    xyz = c @ M.T / np.array([0.9505, 1.0, 1.089])
    f = np.where(xyz > 0.008856, np.cbrt(xyz), 7.787 * xyz + 16 / 116)
    return np.stack([116 * f[:, 1] - 16, 500 * (f[:, 0] - f[:, 1]), 200 * (f[:, 1] - f[:, 2])], 1)


def cores_das_faces(obj):
    img = _textura(obj)
    w, h = img.size
    px = np.array(img.pixels[:], dtype=np.float32).reshape(h, w, 4)[:, :, :3]
    me = obj.data
    uv = np.empty(len(me.loops) * 2)
    me.uv_layers.active.data.foreach_get('uv', uv)
    uv = uv.reshape(-1, 2)
    xi = np.clip((uv[:, 0] % 1) * (w - 1), 0, w - 1).astype(int)
    yi = np.clip((uv[:, 1] % 1) * (h - 1), 0, h - 1).astype(int)
    cor_loop = px[yi, xi]
    ini = np.empty(len(me.polygons), dtype=np.int64); me.polygons.foreach_get('loop_start', ini)
    tot = np.empty(len(me.polygons), dtype=np.int64); me.polygons.foreach_get('loop_total', tot)
    soma = np.add.reduceat(cor_loop, ini)
    return soma / tot[:, None]  # sRGB 0..1 (imagem do glTF ja vem em sRGB)


def kmeans(X, k, it=30, seed=0):
    rng = np.random.default_rng(seed)
    C = X[rng.choice(len(X), k, replace=False)]
    for _ in range(it):
        d = ((X[:, None, :] - C[None]) ** 2).sum(-1)
        lab = d.argmin(1)
        for j in range(k):
            if (lab == j).any():
                C[j] = X[lab == j].mean(0)
    return lab, C


def segmentar(obj, k=8):
    rgb = cores_das_faces(obj)
    lab, C = kmeans(_rgb_para_lab(rgb), k)
    me = obj.data
    if 'regiao' not in me.attributes:
        me.attributes.new('regiao', 'INT', 'FACE')
    me.attributes['regiao'].data.foreach_set('value', lab.astype(np.int32))
    if 'diag' in me.color_attributes:
        me.color_attributes.remove(me.color_attributes['diag'])
    ca = me.color_attributes.new('diag', 'BYTE_COLOR', 'CORNER')
    tot = np.empty(len(me.polygons), dtype=np.int64); me.polygons.foreach_get('loop_total', tot)
    cor = np.array([DIAG[j % len(DIAG)] + (1.0,) for j in lab])
    ca.data.foreach_set('color', np.repeat(cor, tot, axis=0).ravel())
    medias = {j: tuple(np.round(rgb[lab == j].mean(0), 2)) for j in range(k)}
    contagem = {j: int((lab == j).sum()) for j in range(k)}
    return lab, medias, contagem


PECAS = ['pele', 'camiseta', 'bermuda', 'tenis', 'cabelo']
COR_PECA = {'pele': (0.85, 0.6, 0.45), 'camiseta': (1.0, 0.45, 0.1), 'bermuda': (0.2, 0.4, 0.9),
            'tenis': (0.1, 0.8, 0.7), 'cabelo': (0.1, 0.1, 0.1)}


def vizinhanca_faces(me):
    """Faces que compartilham aresta, soldando vertices na mesma posicao
    (o glTF duplica vertices nas costuras de UV)."""
    from collections import defaultdict
    co = np.empty(len(me.vertices) * 3); me.vertices.foreach_get('co', co)
    chave = np.round(co.reshape(-1, 3) / 1e-5).astype(np.int64)
    _, solda = np.unique(chave, axis=0, return_inverse=True)
    solda = solda.ravel()
    dono = defaultdict(list)
    for p in me.polygons:
        vs = [int(solda[v]) for v in p.vertices]
        for a, b in zip(vs, vs[1:] + vs[:1]):
            dono[(min(a, b), max(a, b))].append(p.index)
    viz = [[] for _ in me.polygons]
    for fs in dono.values():
        for a in fs:
            for b in fs:
                if a != b:
                    viz[a].append(b)
    return viz


def rotular(obj, regra, iteracoes=4):
    """regra(cluster, centro_xyz, normal) -> nome da peca. Depois suaviza por maioria."""
    me = obj.data
    cl = np.empty(len(me.polygons), dtype=np.int32)
    me.attributes['regiao'].data.foreach_get('value', cl)
    cen = np.empty(len(me.polygons) * 3); me.polygons.foreach_get('center', cen); cen = cen.reshape(-1, 3)
    nor = np.empty(len(me.polygons) * 3); me.polygons.foreach_get('normal', nor); nor = nor.reshape(-1, 3)
    lab = np.array([PECAS.index(regra(int(c), p, n)) for c, p, n in zip(cl, cen, nor)])
    viz = vizinhanca_faces(me)
    for _ in range(iteracoes):
        novo = lab.copy()
        for f, vs in enumerate(viz):
            if vs:
                cont = np.bincount(lab[vs], minlength=len(PECAS))
                if cont.max() > len(vs) / 2:
                    novo[f] = cont.argmax()
        lab = novo
    if 'peca' not in me.attributes:
        me.attributes.new('peca', 'INT', 'FACE')
    me.attributes['peca'].data.foreach_set('value', lab.astype(np.int32))
    ca = me.color_attributes['diag']
    tot = np.empty(len(me.polygons), dtype=np.int64); me.polygons.foreach_get('loop_total', tot)
    cor = np.array([COR_PECA[PECAS[j]] + (1.0,) for j in lab])
    ca.data.foreach_set('color', np.repeat(cor, tot, axis=0).ravel())
    return {p: int((lab == i).sum()) for i, p in enumerate(PECAS)}


def limpar_ilhas(obj, min_faces=400):
    """Componentes de uma peca menores que min_faces viram a peca vizinha."""
    me = obj.data
    lab = np.empty(len(me.polygons), dtype=np.int32)
    me.attributes['peca'].data.foreach_get('value', lab)
    viz = vizinhanca_faces(me)
    visto = np.zeros(len(lab), bool)
    trocas = 0
    for f0 in range(len(lab)):
        if visto[f0]:
            continue
        comp, pilha, borda = [], [f0], []
        visto[f0] = True
        while pilha:
            f = pilha.pop(); comp.append(f)
            for g in viz[f]:
                if lab[g] == lab[f0]:
                    if not visto[g]:
                        visto[g] = True; pilha.append(g)
                else:
                    borda.append(lab[g])
        if len(comp) < min_faces and borda:
            lab[comp] = np.bincount(borda).argmax(); trocas += len(comp)
    me.attributes['peca'].data.foreach_set('value', lab)
    ca = me.color_attributes['diag']
    tot = np.empty(len(me.polygons), dtype=np.int64); me.polygons.foreach_get('loop_total', tot)
    cor = np.array([COR_PECA[PECAS[j]] + (1.0,) for j in lab])
    ca.data.foreach_set('color', np.repeat(cor, tot, axis=0).ravel())
    return trocas


def _carregar_vista(caminho):
    """Imagem RGBA (fundo removido) -> pixels float e caixa do personagem."""
    img = bpy.data.images.load(caminho, check_existing=True)
    w, h = img.size
    px = np.array(img.pixels[:], dtype=np.float32).reshape(h, w, 4)  # linha 0 = baixo
    ys, xs = np.nonzero(px[:, :, 3] > 0.5)
    return px, (xs.min(), xs.max(), ys.min(), ys.max())


def cores_projetadas(obj, vistas_dir, limiar=0.35):
    """Cor por face: Frente/Costas projetadas ortogonalmente onde a face olha
    para a camera; textura do Hunyuan no resto. Devolve (rgb, origem)."""
    import os
    me = obj.data
    rgb = cores_das_faces(obj)
    cen = np.empty(len(me.polygons) * 3); me.polygons.foreach_get('center', cen); cen = cen.reshape(-1, 3)
    nor = np.empty(len(me.polygons) * 3); me.polygons.foreach_get('normal', nor); nor = nor.reshape(-1, 3)
    xmin, xmax = cen[:, 0].min(), cen[:, 0].max()
    zmin, zmax = cen[:, 2].min(), cen[:, 2].max()
    origem = np.zeros(len(cen), dtype=np.int8)  # 0 hunyuan, 1 frente, 2 costas
    for nome, sinal, cod in (('front.png', -1, 1), ('back.png', 1, 2)):
        px, (x0, x1, y0, y1) = _carregar_vista(os.path.join(vistas_dir, nome))
        sel = nor[:, 1] * sinal > limiar
        u = (cen[sel, 0] - xmin) / (xmax - xmin)
        if sinal > 0:          # vista de costas: direita da imagem = -X
            u = 1 - u
        v = (cen[sel, 2] - zmin) / (zmax - zmin)
        xi = np.clip((x0 + u * (x1 - x0)).astype(int), 0, px.shape[1] - 1)
        yi = np.clip((y0 + v * (y1 - y0)).astype(int), 0, px.shape[0] - 1)
        amostra = px[yi, xi]
        ok = amostra[:, 3] > 0.5
        idx = np.nonzero(sel)[0][ok]
        rgb[idx] = amostra[ok, :3]
        origem[idx] = cod
    return rgb, origem


def segmentar_projetado(obj, vistas_dir, k=8):
    rgb, origem = cores_projetadas(obj, vistas_dir)
    lab, C = kmeans(_rgb_para_lab(rgb), k)
    me = obj.data
    me.attributes['regiao'].data.foreach_set('value', lab.astype(np.int32))
    ca = me.color_attributes['diag']
    tot = np.empty(len(me.polygons), dtype=np.int64); me.polygons.foreach_get('loop_total', tot)
    cor = np.array([DIAG[j % len(DIAG)] + (1.0,) for j in lab])
    ca.data.foreach_set('color', np.repeat(cor, tot, axis=0).ravel())
    medias = {j: tuple(float(c) for c in np.round(rgb[lab == j].mean(0), 2)) for j in range(k)}
    return medias, {j: int((lab == j).sum()) for j in range(k)}, np.bincount(origem)
