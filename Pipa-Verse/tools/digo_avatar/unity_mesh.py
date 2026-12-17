# Leitor das malhas do catálogo próprio (Unity YAML, texto) — 20/10/2026, Digo montado como avatar Genies.
# Lê vértices, normais, UV, pesos de osso, bindposes, triângulos e blendshapes de um Mesh .asset,
# e os nomes dos ossos/papel de cada parte a partir da PecaAvatar (.asset) que aponta para as malhas.
import re, os, struct
import numpy as np

RAIZ = r"D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63/Assets/PipaVerse"
MALHAS = RAIZ + "/AvatarProprio/Malhas"

# VertexAttributeFormat do Unity -> (numpy dtype, normalizador)
FMT = {0: ('<f4', None), 1: ('<f2', None), 2: ('u1', 255.0), 3: ('i1', 127.0), 4: ('<u2', 65535.0), 5: ('<i2', 32767.0),
       6: ('u1', None), 7: ('i1', None), 8: ('<u2', None), 9: ('<i2', None), 10: ('<u4', None), 11: ('<i4', None)}
# ordem dos canais no Unity 2019+: Position, Normal, Tangent, Color, UV0..UV7, BlendWeight, BlendIndices
NOMES = ['pos', 'nor', 'tan', 'cor', 'uv0', 'uv1', 'uv2', 'uv3', 'uv4', 'uv5', 'uv6', 'uv7', 'peso', 'osso']

_num = r'(-?[0-9.eE+-]+)'


def _vec3(s):
    m = re.findall(r'[xyz]: ' + _num, s)
    return [float(v) for v in m]


def guid_para_malha():
    """guid -> caminho do .asset de malha (lendo os .meta)."""
    d = {}
    for n in os.listdir(MALHAS):
        if n.endswith('.asset.meta'):
            with open(os.path.join(MALHAS, n), encoding='utf-8') as f:
                m = re.search(r'guid: ([0-9a-f]+)', f.read())
            if m: d[m.group(1)] = os.path.join(MALHAS, n[:-5])
    return d


def ler_peca(caminho):
    """Lista de partes: {malha (caminho), ossos [nomes], raiz, papel}."""
    with open(caminho, encoding='utf-8') as f: txt = f.read()
    g2m = guid_para_malha()
    partes = []
    blocos = re.split(r'\n  - malha: ', txt.split('\n  partes:')[1].split('\n  ossosExtras:')[0])
    for b in blocos[1:]:
        guid = re.search(r'guid: ([0-9a-f]+)', b).group(1)
        ossos = re.findall(r'\n    - (\S+)', b.split('ossos:')[1].split('ossoRaiz:')[0])
        raiz = re.search(r'ossoRaiz: (\S*)', b).group(1)
        papel = re.search(r'papel: (\S*)', b).group(1)
        partes.append(dict(malha=g2m.get(guid), ossos=ossos, raiz=raiz, papel=papel))
    return partes


def ler_malha(caminho):
    with open(caminho, encoding='utf-8') as f: txt = f.read()
    r = {'nome': re.search(r'm_Name: (\S+)', txt).group(1)}
    # submalhas
    subs = []
    for m in re.finditer(r'firstByte: (\d+)\n\s+indexCount: (\d+)\n\s+topology: (\d+)\n\s+baseVertex: (\d+)', txt):
        subs.append((int(m.group(1)), int(m.group(2)), int(m.group(4))))
    fmt_idx = int(re.search(r'm_IndexFormat: (\d+)', txt).group(1))
    ib = bytes.fromhex(re.search(r'm_IndexBuffer: ([0-9a-f]*)', txt).group(1))
    idx = np.frombuffer(ib, dtype='<u2' if fmt_idx == 0 else '<u4').astype(np.int64)
    tris = []
    for fb, cnt, bv in subs:
        s = fb // (2 if fmt_idx == 0 else 4)
        tris.append(idx[s:s + cnt].reshape(-1, 3) + bv)
    r['tris'] = np.concatenate(tris) if tris else np.zeros((0, 3), np.int64)
    r['submalhas'] = [len(t) for t in tris]
    # dados de vértice
    vd = txt.split('m_VertexData:')[1]
    nv = int(re.search(r'm_VertexCount: (\d+)', vd).group(1))
    chans = [(int(a), int(b), int(c), int(d)) for a, b, c, d in
             re.findall(r'- stream: (\d+)\n\s+offset: (\d+)\n\s+format: (\d+)\n\s+dimension: (\d+)', vd.split('m_DataSize')[0])]
    data = bytes.fromhex(re.search(r'_typelessdata: ([0-9a-f]*)', vd).group(1))
    # passo de cada stream e início (streams alinhados a 16 bytes)
    passos = {}
    for st, off, fm, dim in chans:
        if dim == 0: continue
        tam = np.dtype(FMT[fm][0]).itemsize * dim
        passos[st] = max(passos.get(st, 0), off + tam)
    inicio, pos = {}, 0
    for st in sorted(passos):
        inicio[st] = pos
        pos += passos[st] * nv
        pos = (pos + 15) // 16 * 16
    for i, (st, off, fm, dim) in enumerate(chans):
        if dim == 0: continue
        dt, norm = FMT[fm]
        itens = np.dtype(dt).itemsize
        bruto = np.frombuffer(data, dtype=np.uint8, count=passos[st] * nv, offset=inicio[st]).reshape(nv, passos[st])
        col = np.ascontiguousarray(bruto[:, off:off + itens * dim]).view(dt).reshape(nv, dim).astype(np.float64)
        if norm: col = col / norm
        r[NOMES[i]] = col
    # bindposes
    bp = []
    seg = txt.split('m_BindPose:')[1].split('m_BoneNameHashes')[0]
    for m in re.finditer(r'- e00: (.*)\n((?:\s+e\d\d: .*\n){15})', seg):
        vals = [float(m.group(1))] + [float(v) for v in re.findall(r'e\d\d: (\S+)', m.group(2))]
        nomes = ['e00'] + re.findall(r'(e\d\d):', m.group(2))
        M = np.zeros((4, 4))
        for n, v in zip(nomes, vals): M[int(n[1]), int(n[2])] = v
        bp.append(M)
    r['bindposes'] = bp
    # blendshapes
    sh = txt.split('m_Shapes:')[1].split('m_BindPose:')[0]
    verts = sh.split('\n    shapes:')[0]
    dv = np.array([_vec3(l) for l in re.findall(r'- vertex: \{([^}]*)\}', verts)]) if '- vertex' in verts else np.zeros((0, 3))
    dn = np.array([_vec3(l) for l in re.findall(r'normal: \{([^}]*)\}', verts)]) if '- vertex' in verts else np.zeros((0, 3))
    di = np.array([int(v) for v in re.findall(r'index: (\d+)', verts)], dtype=np.int64)
    formas = [(int(a), int(b)) for a, b in re.findall(r'- firstVertex: (\d+)\n\s+vertexCount: (\d+)', sh)]
    canais = re.findall(r'- name: (\S+)\n\s+nameHash: \d+\n\s+frameIndex: (\d+)\n\s+frameCount: (\d+)', sh)
    pesos_cheios = [float(v) for v in re.findall(r'\n    - (\S+)', sh.split('fullWeights:')[1])] if 'fullWeights:' in sh else []
    bs = []
    for nome, fi, fc in canais:
        fi, fc = int(fi), int(fc)
        quadros = []
        for k in range(fi, fi + fc):
            a, n = formas[k]
            d = np.zeros((nv, 3)); d[di[a:a + n]] = dv[a:a + n]
            quadros.append((pesos_cheios[k] if k < len(pesos_cheios) else 100.0, d))
        bs.append((nome, quadros))
    r['blendshapes'] = bs
    return r


# Unity (mão esquerda, Y para cima) -> Blender (Z para cima), mesma convenção do glTF importado:
# Blender = (-x, -z, y)
def u2b(v):
    v = np.asarray(v, dtype=np.float64)
    return np.stack([-v[..., 0], -v[..., 2], v[..., 1]], axis=-1)


def mat_u2b(M):
    """Matriz 4x4 do espaço Unity para o espaço Blender (C M C^-1)."""
    C = np.array([[-1, 0, 0, 0], [0, 0, -1, 0], [0, 1, 0, 0], [0, 0, 0, 1]], dtype=np.float64)
    return C @ M @ np.linalg.inv(C)
