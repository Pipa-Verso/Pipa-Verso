# Passo D2: limpa as texturas assadas e monta os materiais.
# Pele: onde o rótulo é roupa/tênis/meia/olho -> pele (cor espalhada da pele vizinha); cabelo fica (couro sob o cabelo).
# Normal: fora da pele -> plano. Olho: só a íris do Digo; o resto do globo vira branco do olho.
import bpy, numpy as np
TEX = r"D:/Pipa Verse/Pipa-Verse/tools/digo_avatar/texturas/"
CORES = np.array([[1, .75, .6], [.25, .12, .05], [.9, .05, .05], [.2, .2, .7], [1, 1, 1], [.1, .8, 1], [1, 1, 0], [0, 0, 0]])


def ler(nome):
    im = bpy.data.images[nome]; w, h = im.size
    a = np.empty(w * h * 4, np.float32); im.pixels.foreach_get(a); return im, a.reshape(h, w, 4)


def gravar(im, a):
    im.pixels.foreach_set(a.astype(np.float32).ravel()); im.update()
    im.filepath_raw = TEX + im.name + '.png'; im.file_format = 'PNG'; im.save()


def lin(c): return np.where(c <= 0.04045, c / 12.92, ((c + 0.055) / 1.055) ** 2.4)


def preencher(cor, conhecido, valido, it=40):
    """Desconhecidos recebem a mediana da pele e depois se misturam à pele vizinha (médias sucessivas só neles)."""
    out = cor.copy(); m = valido & ~conhecido
    out[m] = np.median(cor[conhecido], axis=0)
    for _ in range(it):
        s = np.zeros_like(out)
        for dy, dx in ((0, 2), (0, -2), (2, 0), (-2, 0)): s += np.roll(out, (dy, dx), (0, 1))
        out[m] = s[m] / 4
    return out


def ilhas(ob, res):
    """Máscara dos pixels dentro dos triângulos do UV."""
    me = ob.data; uv = np.empty(len(me.loops) * 2, np.float32); me.uv_layers[0].data.foreach_get('uv', uv)
    uv = uv.reshape(-1, 3, 2) * res
    m = np.zeros((res, res), bool)
    for t in uv:
        x0, y0 = np.floor(t.min(0)).astype(int); x1, y1 = np.ceil(t.max(0)).astype(int)
        x0, y0 = max(x0, 0), max(y0, 0); x1, y1 = min(x1, res - 1), min(y1, res - 1)
        if x1 < x0 or y1 < y0: continue
        yy, xx = np.mgrid[y0:y1 + 1, x0:x1 + 1]; px = xx + 0.5; py = yy + 0.5
        (ax, ay), (bx, by), (cx, cy) = t
        den = (by - cy) * (ax - cx) + (cx - bx) * (ay - cy)
        if abs(den) < 1e-12: continue
        l1 = ((by - cy) * (px - cx) + (cx - bx) * (py - cy)) / den
        l2 = ((cy - ay) * (px - cx) + (ax - cx) * (py - cy)) / den
        dentro = (l1 >= -0.02) & (l2 >= -0.02) & (1 - l1 - l2 >= -0.02)
        m[y0:y1 + 1, x0:x1 + 1] |= dentro
    return m


def espalhar(arr, conhecido, ilha, it_dentro=60, it_fora=24):
    out = arr.copy(); k = conhecido.copy()
    out[ilha & ~k] = np.median(arr[k], axis=0)
    livre = ilha & ~conhecido
    for _ in range(it_dentro):
        s_ = np.zeros_like(out); q = np.zeros(k.shape, np.float32)
        for dy, dx in ((0, 2), (0, -2), (2, 0), (-2, 0)):
            s_ += np.roll(out * ilha[..., None], (dy, dx), (0, 1)); q += np.roll(ilha.astype(np.float32), (dy, dx), (0, 1))
        upd = livre & (q > 0)
        out[upd] = s_[upd] / q[upd][:, None]
    k = ilha.copy()
    for _ in range(it_fora):
        s_ = np.zeros_like(out); q = np.zeros(k.shape, np.float32)
        for dy, dx in ((0, 1), (0, -1), (1, 0), (-1, 0)):
            s_ += np.roll(out * k[..., None], (dy, dx), (0, 1)); q += np.roll(k.astype(np.float32), (dy, dx), (0, 1))
        novo = (~k) & (q > 0); out[novo] = s_[novo] / q[novo][:, None]; k |= novo
    return out


for base, nome_ob in [('pele_rosto', 'D_rosto'), ('pele_corpo', 'D_corpo')]:
    imc, c = ler(base + '_cor'); _, r = ler(base + '_rotulo'); imn, n = ler(base + '_normal')
    res = c.shape[0]; ilha = ilhas(bpy.data.objects[nome_ob], res)
    rl = r[..., :3]
    CS = np.where(CORES <= 0.0031308, CORES * 12.92, 1.055 * CORES ** (1 / 2.4) - 0.055)
    L = ((rl[..., None, :] - CS[None, None]) ** 2).sum(-1).argmin(-1)
    rgb0 = c[..., :3]; Vv = rgb0.max(-1); Sv = (rgb0.max(-1) - rgb0.min(-1)) / np.maximum(Vv, 1e-4)
    vermelho = (rgb0[..., 0] > 0.45) & (rgb0[..., 1] < rgb0[..., 0] * 0.45) & (Sv > 0.6)
    ok = np.isin(L, [0, 1, 7]) if base == 'pele_rosto' else (L == 0)
    conhecido = ilha & ok & ~vermelho & (Vv > 0.05)
    c[..., :3] = espalhar(c[..., :3], conhecido, ilha)
    nn = n[..., :3].copy(); nn[ilha & ~conhecido] = (0.5, 0.5, 1.0)
    n[..., :3] = espalhar(nn, conhecido, ilha, it_dentro=0)
    gravar(imc, c); gravar(imn, n)
    print(base, 'ilha px', int(ilha.sum()), 'pele conhecida', int(conhecido.sum()))

for base in ['olhoE', 'olhoD']:
    imc, c = ler(base + '_cor'); h, w = c.shape[:2]
    rgb = c[..., :3]; V = rgb.max(-1); S = (rgb.max(-1) - rgb.min(-1)) / np.maximum(V, 1e-4)
    yy, xx = np.mgrid[0:h, 0:w]
    mask = ((rgb[..., 0] > rgb[..., 1] * 1.3) & (V < 0.6)) | (V < 0.1)
    # componente ligada que contém o pixel da máscara mais perto do centro do globo
    pts = np.argwhere(mask); i0 = tuple(pts[((pts - [h / 2, w / 2]) ** 2).sum(1).argmin()])
    comp = np.zeros_like(mask); comp[i0] = True
    while True:
        cresce = comp | np.roll(comp, 1, 0) | np.roll(comp, -1, 0) | np.roll(comp, 1, 1) | np.roll(comp, -1, 1)
        cresce &= mask
        if cresce.sum() == comp.sum(): break
        comp = cresce
    ys, xs = np.nonzero(comp); cy, cx = (ys.min() + ys.max()) / 2, (xs.min() + xs.max()) / 2
    dist = np.hypot(yy - cy, xx - cx)
    raio = max(ys.max() - ys.min(), xs.max() - xs.min()) / 2 + 3
    esclera = np.array([0.80, 0.78, 0.76])
    borda = np.clip((dist - raio) / 6.0, 0, 1)[..., None]
    c[..., :3] = rgb * (1 - borda) + esclera * borda
    gravar(imc, c)
    print(base, 'íris centro', int(cx), int(cy), 'raio px', round(float(raio), 1))
    import json, os
    fj = r"D:/Pipa Verse/Pipa-Verse/tools/digo_avatar/dados/iris.json"
    dj = json.load(open(fj)) if os.path.exists(fj) else {}
    dj[base] = [float(cx), float(cy), float(raio)]; json.dump(dj, open(fj, 'w'))


def material(ob, base, rug=0.55, normal=True, sss=0.0):
    m = bpy.data.materials.get('M_' + base); nt = m.node_tree; nt.nodes.clear()
    o = nt.nodes.new('ShaderNodeOutputMaterial'); b = nt.nodes.new('ShaderNodeBsdfPrincipled')
    nt.links.new(b.outputs[0], o.inputs[0])
    tc = nt.nodes.new('ShaderNodeTexImage'); tc.image = bpy.data.images[base + '_cor']
    nt.links.new(tc.outputs[0], b.inputs['Base Color'])
    b.inputs['Roughness'].default_value = rug
    if sss: b.inputs['Subsurface Weight'].default_value = sss; b.inputs['Subsurface Radius'].default_value = (0.01, 0.004, 0.002)
    if normal:
        tn = nt.nodes.new('ShaderNodeTexImage'); tn.image = bpy.data.images[base + '_normal']
        tn.image.colorspace_settings.name = 'Non-Color'
        nm = nt.nodes.new('ShaderNodeNormalMap'); nt.links.new(tn.outputs[0], nm.inputs['Color']); nt.links.new(nm.outputs[0], b.inputs['Normal'])
    alvo = nt.nodes.new('ShaderNodeTexImage'); alvo.name = 'ALVO'


material(bpy.data.objects['D_rosto'], 'pele_rosto', 0.5, True, 0.15)
material(bpy.data.objects['D_corpo'], 'pele_corpo', 0.5, True, 0.15)
material(bpy.data.objects['D_olhoE'], 'olhoE', 0.08, False)
material(bpy.data.objects['D_olhoD'], 'olhoD', 0.08, False)


def simples(nome, cor, rug):
    ob = bpy.data.objects[nome]; m = bpy.data.materials.get('M_' + nome) or bpy.data.materials.new('M_' + nome)
    m.use_nodes = True; b = m.node_tree.nodes.get('Principled BSDF')
    b.inputs['Base Color'].default_value = cor; b.inputs['Roughness'].default_value = rug
    ob.data.materials.clear(); ob.data.materials.append(m)


simples('D_dentes', (0.85, 0.82, 0.74, 1), 0.3)
simples('D_gengiva', (0.55, 0.18, 0.18, 1), 0.4)
simples('D_lingua', (0.6, 0.22, 0.22, 1), 0.45)
simples('D_cilios', (0.03, 0.02, 0.015, 1), 0.6)
bpy.data.objects['D_cilios'].hide_set(True)
_s = bpy.data.objects.get('D_sobrancelha')
if _s: bpy.data.objects.remove(_s, do_unlink=True)
print('materiais prontos')
