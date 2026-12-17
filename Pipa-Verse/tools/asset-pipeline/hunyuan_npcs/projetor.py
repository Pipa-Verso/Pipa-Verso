"""Projetor de referencia: copia da malha Hunyuan pintada com as fotos do NPC.

Cada foto (Frente, Costas, Esquerda, Direita, com fundo removido) e projetada
ortogonalmente nas faces que olham para a camera dela. A posicao/escala de cada
foto e registrada automaticamente contra a textura do Hunyuan (que esta colada
na malha), separadamente por regiao do corpo. As laterais so valem na cabeca e
nas pernas (nas fotos laterais os bracos estao abaixados, sobre o tronco).
O objeto resultante e a origem dos bakes de todas as pecas.
"""
import os
import bpy
import numpy as np

# arquivo, eixo da normal, sinal, eixo->u, sinal de u
VISTAS = [
    ('front.png', 1, -1, 0, +1),
    ('back.png', 1, +1, 0, -1),
    ('left.png', 0, +1, 1, +1),    # camera em +X: direita da tela = +Y
    ('right.png', 0, -1, 1, -1),   # camera em -X: direita da tela = -Y
]


def _imagem(caminho):
    img = bpy.data.images.load(caminho, check_existing=True)
    w, h = img.size
    px = np.array(img.pixels[:], dtype=np.float32).reshape(h, w, 4)
    ys, xs = np.nonzero(px[:, :, 3] > 0.5)
    return img, px, (xs.min(), xs.max(), ys.min(), ys.max())


def _faces(me):
    n = len(me.polygons)
    cen = np.empty(n * 3); me.polygons.foreach_get('center', cen)
    nor = np.empty(n * 3); me.polygons.foreach_get('normal', nor)
    return cen.reshape(-1, 3), nor.reshape(-1, 3)


def _uv(pts, eixo_u, sinal_u, ext, caixa, wh, p):
    """Coordenadas de pixel de pontos 3D para uma vista, com ajuste p=(du,dv,su,sv)."""
    (umin, umax, zmin, zmax), (x0, x1, y0, y1), (w, h) = ext, caixa, wh
    u = (pts[:, eixo_u] - umin) / (umax - umin)
    if sinal_u < 0:
        u = 1 - u
    v = (pts[:, 2] - zmin) / (zmax - zmin)
    du, dv, su, sv = p
    u = 0.5 + (u - 0.5) * su
    v = 0.5 + (v - 0.5) * sv
    return x0 + u * (x1 - x0) + du, y0 + v * (y1 - y0) + dv


def _registrar(px, pts, cor_ref, eixo_u, sinal_u, ext, caixa):
    """Busca (du,dv,su,sv) que minimiza a diferenca foto x textura Hunyuan."""
    h, w = px.shape[:2]

    def custo(p):
        xi, yi = _uv(pts, eixo_u, sinal_u, ext, caixa, (w, h), p)
        xi = np.clip(xi.astype(int), 0, w - 1); yi = np.clip(yi.astype(int), 0, h - 1)
        a = px[yi, xi]
        ok = a[:, 3] > 0.5
        if ok.sum() < 50:
            return 1e9
        return float(np.abs(a[ok, :3] - cor_ref[ok]).mean()) + (1 - ok.mean()) * 0.5

    p = [0.0, 0.0, 1.0, 1.0]
    melhor = custo(p)
    for passo_px, passo_s in ((12, 0.03), (6, 0.015), (3, 0.007), (1, 0.003)):
        mudou = True
        while mudou:
            mudou = False
            for k, d in ((0, passo_px), (0, -passo_px), (1, passo_px), (1, -passo_px),
                         (2, passo_s), (2, -passo_s), (3, passo_s), (3, -passo_s)):
                q = list(p); q[k] += d
                if abs(q[0]) > 25 or abs(q[1]) > 25 or abs(q[2] - 1) > 0.06 or abs(q[3] - 1) > 0.06:
                    continue  # regioes de cor uniforme (cabelo) puxam para solucoes degeneradas
                c = custo(q)
                if c < melhor - 1e-6:
                    p, melhor, mudou = q, c, True
    return p, melhor


def criar(hy, vistas_dir, nome, z_cabeca, z_pernas, cores_hunyuan):
    """cores_hunyuan: cor sRGB por face da textura Hunyuan (segmentar.cores_das_faces)."""
    if nome in bpy.data.objects:
        bpy.data.objects.remove(bpy.data.objects[nome])
    pj = hy.copy(); pj.data = hy.data.copy(); pj.name = nome
    for m in list(pj.modifiers):
        pj.modifiers.remove(m)
    bpy.context.scene.collection.objects.link(pj)
    me = pj.data
    co = np.array([v.co[:] for v in me.vertices])
    cen, nor = _faces(me)
    regiao = np.where(cen[:, 2] > z_cabeca, 0, np.where(cen[:, 2] < z_pernas, 2, 1))  # 0 cabeca 1 tronco 2 pernas
    vidx = np.empty(len(me.loops), dtype=np.int64); me.loops.foreach_get('vertex_index', vidx)
    ini = np.empty(len(me.polygons), dtype=np.int64); me.polygons.foreach_get('loop_start', ini)
    tot = np.empty(len(me.polygons), dtype=np.int64); me.polygons.foreach_get('loop_total', tot)
    face_do_loop = np.repeat(np.arange(len(me.polygons)), tot)
    base_uv = me.uv_layers[0].name

    mat = bpy.data.materials.new(nome + '_Mat'); mat.use_nodes = True
    nt = mat.node_tree; bsdf = nt.nodes['Principled BSDF']
    bsdf.inputs['Metallic'].default_value = 0.0
    tex_hy = next(n.image for s in hy.material_slots for n in s.material.node_tree.nodes
                  if n.type == 'TEX_IMAGE' and n.image)
    t0 = nt.nodes.new('ShaderNodeTexImage'); t0.image = tex_hy
    u0 = nt.nodes.new('ShaderNodeUVMap'); u0.uv_map = base_uv
    nt.links.new(u0.outputs['UV'], t0.inputs['Vector'])
    atual = t0.outputs['Color']
    geo = nt.nodes.new('ShaderNodeNewGeometry')
    sep = nt.nodes.new('ShaderNodeSeparateXYZ')
    nt.links.new(geo.outputs['Normal'], sep.inputs['Vector'])
    relatorio = {}
    # laterais primeiro; frente/costas por cima
    for arq, eixo_n, sinal_n, eixo_u, sinal_u in sorted(VISTAS, key=lambda v: v[1] == 1):
        caminho = os.path.join(vistas_dir, arq)
        if not os.path.exists(caminho):
            continue
        img, px, caixa = _imagem(caminho)
        h, w = px.shape[:2]
        ext = (co[:, eixo_u].min(), co[:, eixo_u].max(), co[:, 2].min(), co[:, 2].max())
        lateral = eixo_n == 0
        regioes = (0, 2) if lateral else (0, 1, 2)
        uv = np.full((len(me.loops), 2), -1.0)  # fora da imagem = sem contribuicao
        for r in regioes:
            olha = (nor[:, eixo_n] * sinal_n > 0.6) & (regiao == r)
            if olha.sum() < 50:
                continue
            p, c = _registrar(px, cen[olha], cores_hunyuan[olha], eixo_u, sinal_u, ext, caixa)
            relatorio[(arq, r)] = ([round(x, 3) for x in p], round(c, 3))
            lp = np.isin(face_do_loop, np.nonzero(regiao == r)[0])
            xi, yi = _uv(co[vidx[lp]], eixo_u, sinal_u, ext, caixa, (w, h), p)
            uv[lp] = np.stack([xi / w, yi / h], 1)
        lay = me.uv_layers.new(name='proj_' + arq[:-4])
        lay.data.foreach_set('uv', uv.ravel().astype(np.float32))
        ti = nt.nodes.new('ShaderNodeTexImage'); ti.image = img; ti.extension = 'CLIP'
        un = nt.nodes.new('ShaderNodeUVMap'); un.uv_map = lay.name
        nt.links.new(un.outputs['UV'], ti.inputs['Vector'])
        comp = sep.outputs['XYZ'[eixo_n]]
        mr = nt.nodes.new('ShaderNodeMapRange')
        nt.links.new(comp, mr.inputs['Value'])
        mr.inputs['From Min'].default_value = 0.2 * sinal_n
        mr.inputs['From Max'].default_value = 0.55 * sinal_n
        mul = nt.nodes.new('ShaderNodeMath'); mul.operation = 'MULTIPLY'
        nt.links.new(mr.outputs['Result'], mul.inputs[0]); nt.links.new(ti.outputs['Alpha'], mul.inputs[1])
        mix = nt.nodes.new('ShaderNodeMix'); mix.data_type = 'RGBA'
        nt.links.new(mul.outputs['Value'], mix.inputs['Factor'])
        nt.links.new(atual, mix.inputs['A']); nt.links.new(ti.outputs['Color'], mix.inputs['B'])
        atual = mix.outputs['Result']
    nt.links.new(atual, bsdf.inputs['Base Color'])
    me.materials.clear(); me.materials.append(mat)
    me.uv_layers.active = me.uv_layers[base_uv]
    return pj, relatorio
