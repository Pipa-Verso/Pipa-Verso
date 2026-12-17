# -*- coding: utf-8 -*-
"""Agente TT (06/11/2026), SO LEITURA: quem, na cena, puxa cada textura?
Uso: python donos_texturas.py <pasta Assets> <cena.unity> <saida.txt>
- mapa GUID -> arquivo (.meta);
- percorre a cena: cada documento -> GameObject -> raiz da hierarquia; guarda (raiz, componente/script, guid);
- fecho transitivo de guids em YAML (.prefab .mat .asset .controller .overrideController .playable .unity);
- custo de textura na GPU: dimensoes reais do arquivo (png/jpg/tga) ou das imagens embutidas nos .glb,
  formato Standalone do .meta (comprimido ~0,5-1 B/px, sem compressao 4 B/px), mips x1,333.
"""
import os, re, sys, json, struct, collections

ASSETS, CENA, SAIDA = sys.argv[1], sys.argv[2], sys.argv[3]
YAML_EXT = ('.prefab', '.mat', '.asset', '.controller', '.overridecontroller', '.playable', '.unity', '.mask', '.lighting')
TEX_EXT = ('.png', '.jpg', '.jpeg', '.tga', '.psd', '.exr', '.tif', '.tiff', '.bmp', '.hdr')
MOD_EXT = ('.glb', '.gltf', '.fbx', '.obj', '.blend', '.dae')
RE_GUID = re.compile(rb'guid: ([0-9a-f]{32})')

# ---- mapa guid -> caminho
g2p = {}
for r, ds, fs in os.walk(ASSETS):
    for f in fs:
        if f.endswith('.meta'):
            p = os.path.join(r, f)
            try:
                with open(p, 'rb') as fh:
                    m = RE_GUID.search(fh.read(400))
                if m: g2p[m.group(1).decode()] = p[:-5]
            except OSError:
                pass
print('guids', len(g2p))


def dims_img(p):
    try:
        with open(p, 'rb') as fh: b = fh.read(65536)
    except OSError:
        return None
    return dims_bytes(b)


def dims_bytes(b):
    if b[:8] == b'\x89PNG\r\n\x1a\n':
        w, h = struct.unpack('>II', b[16:24]); alpha = b[25] in (4, 6); return w, h, alpha
    if b[:2] == b'\xff\xd8':
        i = 2
        while i < len(b) - 9:
            if b[i] != 0xFF: i += 1; continue
            mk = b[i + 1]
            if mk in (0xC0, 0xC1, 0xC2):
                h, w = struct.unpack('>HH', b[i + 5:i + 9]); return w, h, False
            ln = struct.unpack('>H', b[i + 2:i + 4])[0]; i += 2 + ln
        return None
    if len(b) > 18 and b[2] in (2, 10):  # tga
        w, h = struct.unpack('<HH', b[12:16]); return w, h, b[16] == 32
    return None


BPP = {10: .5, 12: 1, 25: 1, 26: .5, 27: 1, 28: .5, 29: 1, 4: 4, 3: 3, 5: 4, 1: 1, 63: 1, 64: 1, -1: None}


def custo_tex(p):
    d = dims_img(p)
    if not d: return 0, '?'
    w, h, alpha = d
    try:
        m = open(p + '.meta', encoding='utf-8', errors='ignore').read()
    except OSError:
        m = ''
    mx = 2048; fmt = -1; comp = 1
    blocos = re.split(r'\n  - serializedVersion: \d+\n', m)
    for bl in blocos:
        if 'buildTarget: Standalone' in bl and re.search(r'overridden: 1', bl):
            a = re.search(r'maxTextureSize: (\d+)', bl); mx = int(a.group(1)) if a else mx
            a = re.search(r'textureFormat: (-?\d+)', bl); fmt = int(a.group(1)) if a else -1
    for bl in blocos:
        if 'buildTarget: DefaultTexturePlatform' in bl:
            a = re.search(r'textureCompression: (\d)', bl); comp = int(a.group(1)) if a else 1
            if fmt == -1:
                a = re.search(r'maxTextureSize: (\d+)', bl)
                if a and 'overridden' not in bl: pass
    a = re.search(r'\n  maxTextureSize: (\d+)', m)
    if fmt == -1 and a: mx = max(32, int(a.group(1))) if mx == 2048 else mx
    escala = max(1, max(w, h) / mx); w2, h2 = w / escala, h / escala
    bpp = BPP.get(fmt) or ((1 if alpha else .5) if comp else 4)
    mip = 1.333 if 'enableMipMap: 0' not in m else 1
    return w2 * h2 * bpp * mip, '%dx%d %s' % (w2, h2, ('fmt%d' % fmt) if fmt != -1 else ('comp' if comp else 'RGBA32'))


def texturas_glb(p):
    """[(nome, bytes_gpu, desc)] das imagens embutidas (glTFast importa sem compressao: RGBA32 + mips)."""
    out = []
    try:
        with open(p, 'rb') as fh:
            hd = fh.read(20)
            if hd[:4] != b'glTF': return out
            jl = struct.unpack('<I', hd[12:16])[0]; js = json.loads(fh.read(jl))
            bin_ini = 20 + jl + 8
            bvs = js.get('bufferViews', [])
            for i, im in enumerate(js.get('images', [])):
                if 'bufferView' not in im: continue
                bv = bvs[im['bufferView']]; fh.seek(bin_ini + bv.get('byteOffset', 0)); b = fh.read(min(65536, bv['byteLength']))
                d = dims_bytes(b)
                if d:
                    w, h, _ = d; out.append((im.get('name') or 'img%d' % i, w * h * 4 * 1.333, '%dx%d RGBA32(glTFast)' % (w, h)))
    except Exception:
        pass
    return out


# ---- fecho transitivo por guid (cache)
filhos_cache = {}


def filhos(guid):
    if guid in filhos_cache: return filhos_cache[guid]
    p = g2p.get(guid); r = set()
    if p and p.lower().endswith(YAML_EXT) and not p.lower().endswith('.unity'):
        try:
            with open(p, 'rb') as fh: r = {x.decode() for x in RE_GUID.findall(fh.read())}
        except OSError:
            pass
    r.discard(guid); filhos_cache[guid] = r; return r


tex_cache = {}


def tex_de(guid):
    """{chave_textura: (bytes, desc)} alcancaveis a partir de guid."""
    vistos = set(); pilha = [guid]; res = {}
    while pilha:
        g = pilha.pop()
        if g in vistos: continue
        vistos.add(g); p = g2p.get(g)
        if not p: continue
        pl = p.lower()
        if pl.endswith(TEX_EXT):
            if g not in tex_cache: tex_cache[g] = custo_tex(p)
            res[p] = tex_cache[g]
        elif pl.endswith(('.glb',)):
            if g not in tex_cache: tex_cache[g] = texturas_glb(p)
            for n, b, d in tex_cache[g]: res[p + '#' + n] = (b, d)
        else:
            pilha.extend(filhos(g))
    return res


# ---- cena: documentos
txt = open(CENA, 'rb').read()
docs = re.split(rb'\n--- !u!', txt)
go_nome = {}; tr_go = {}; tr_pai = {}; comp_go = {}; comp_info = {}; pi_pai = {}; pi_fonte = {}; pi_nome = {}; stripped_pi = {}
RE_FID = lambda k: re.compile(k + rb': \{fileID: (-?\d+)')
for d in docs[1:]:
    cab, _, corpo = d.partition(b'\n')
    m = re.match(rb'(\d+) &(-?\d+)( stripped)?', cab)
    if not m: continue
    cls, fid, strip = int(m.group(1)), m.group(2).decode(), bool(m.group(3))
    if strip:
        a = re.search(rb'm_PrefabInstance: \{fileID: (-?\d+)', corpo)
        if a: stripped_pi[fid] = a.group(1).decode()
        continue
    if cls == 1:
        a = re.search(rb'm_Name: (.*)', corpo); go_nome[fid] = a.group(1).decode('utf-8', 'ignore').strip() if a else '?'
    elif cls in (4, 224):
        a = RE_FID(rb'm_GameObject').search(corpo); b = RE_FID(rb'm_Father').search(corpo)
        if a: tr_go[a.group(1).decode()] = fid; comp_go[fid] = a.group(1).decode()
        if b: tr_pai[fid] = b.group(1).decode()
    elif cls == 1001:
        a = RE_FID(rb'm_TransformParent').search(corpo); pi_pai[fid] = a.group(1).decode() if a else '0'
        a = re.search(rb'm_SourcePrefab: \{fileID: \d+, guid: ([0-9a-f]{32})', corpo)
        if a: pi_fonte[fid] = a.group(1).decode()
        a = re.search(rb'propertyPath: m_Name\n\s+value: (.*)', corpo)
        pi_nome[fid] = a.group(1).decode('utf-8', 'ignore').strip() if a else None
    else:
        a = RE_FID(rb'm_GameObject').search(corpo)
        if a:
            comp_go[fid] = a.group(1).decode()
            s = re.search(rb'm_Script: \{fileID: \d+, guid: ([0-9a-f]{32})', corpo)
            nome = os.path.basename(g2p.get(s.group(1).decode(), '?')) if s else 'cls%d' % cls
            gs = {x.decode() for x in RE_GUID.findall(corpo)}
            if s: gs.discard(s.group(1).decode())
            comp_info[fid] = (nome, gs)


def raiz_de_tr(tr, prof=0):
    """sobe pela hierarquia; devolve o caminho (lista de nomes) ate a raiz."""
    cam = []
    while tr and tr != '0' and prof < 200:
        prof += 1
        if tr in stripped_pi:  # transform de prefab aninhado
            pi = stripped_pi[tr]; cam.append(pi_nome.get(pi) or os.path.basename(g2p.get(pi_fonte.get(pi, ''), '?')))
            tr = pi_pai.get(pi, '0'); continue
        go = comp_go.get(tr); cam.append(go_nome.get(go, '?')); tr = tr_pai.get(tr, '0')
    return cam[::-1]


fontes = []  # (caminho, componente, guids)
for fid, (nome, gs) in comp_info.items():
    go = comp_go[fid]; tr = tr_go.get(go)
    if not tr:  # GameObject stripped (dentro de prefab): tenta pelo prefab instance
        continue
    fontes.append((raiz_de_tr(tr), nome, gs))
for pi, g in pi_fonte.items():
    cam = raiz_de_tr(pi_pai.get(pi, '0')) + [pi_nome.get(pi) or os.path.basename(g2p.get(g, '?'))]
    fontes.append((cam, 'Prefab:' + os.path.basename(g2p.get(g, '?')), {g}))
print('fontes', len(fontes))

# ---- custo por textura e donos
donos = collections.defaultdict(set); custo = {}
por_raiz = collections.defaultdict(dict); por_comp = collections.defaultdict(dict)
IGNORA = set(os.environ.get('TT_IGNORA', '').split(','))
for cam, comp, gs in fontes:
    if comp in IGNORA: continue
    raiz = cam[0] if cam else '?'
    dono = '/'.join(cam[:3]) + ' [' + comp + ']'
    for g in gs:
        for k, (b, dsc) in tex_de(g).items():
            custo[k] = (b, dsc); donos[k].add(dono); por_raiz[raiz][k] = b; por_comp[comp][k] = b

tot = sum(b for b, _ in custo.values())
with open(SAIDA, 'w', encoding='utf-8') as out:
    def w(s=''): out.write(s + '\n'); print(s)
    w('cena %s | texturas distintas alcancaveis %d | custo estimado na GPU %.0f MB' % (CENA, len(custo), tot / 2**20))
    w('\n== por objeto raiz da cena (MB de texturas distintas que ele puxa)')
    for r, d in sorted(por_raiz.items(), key=lambda kv: -sum(kv[1].values()))[:30]:
        w('  %8.1f MB  %5d tex  %s' % (sum(d.values()) / 2**20, len(d), r))
    w('\n== por componente/script')
    for r, d in sorted(por_comp.items(), key=lambda kv: -sum(kv[1].values()))[:30]:
        w('  %8.1f MB  %5d tex  %s' % (sum(d.values()) / 2**20, len(d), r))
    w('\n== 40 maiores texturas e seus donos')
    for k, (b, dsc) in sorted(custo.items(), key=lambda kv: -kv[1][0])[:40]:
        ds = sorted(donos[k]); w('  %6.1f MB %-28s %s\n           donos(%d): %s' % (b / 2**20, dsc, k.replace(ASSETS, ''), len(ds), ' | '.join(ds[:3])))
