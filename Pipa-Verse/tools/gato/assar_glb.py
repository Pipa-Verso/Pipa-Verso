# Gera "Gato 1 assado.glb": malhas com a pele aplicada (pose de repouso do glTF), sem skin, em coordenadas do mundo glTF.
import json, struct, numpy as np, sys
SRC = r"D:\Pipa Verse\Pipa-Verse\Elementos Cenario\Gatos\Gato 1.glb"
DST = r"D:\Pipa Verse\Pipa-Verse\tools\gato\gato_assado.glb"
b = open(SRC, 'rb').read(); n = struct.unpack('<I', b[12:16])[0]; j = json.loads(b[20:20+n])
off = 20 + n; bl = struct.unpack('<I', b[off:off+4])[0]; BIN = bytearray(b[off+8:off+8+bl])
CT = {5126: np.float32, 5123: np.uint16, 5121: np.uint8, 5125: np.uint32}; NC = {"SCALAR":1,"VEC2":2,"VEC3":3,"VEC4":4,"MAT4":16}
def acc(i):
    a = j['accessors'][i]; bv = j['bufferViews'][a['bufferView']]; dt = CT[a['componentType']]; nc = NC[a['type']]
    st = bv.get('byteStride', 0); o = bv.get('byteOffset', 0) + a.get('byteOffset', 0)
    if st and st != nc * np.dtype(dt).itemsize:
        arr = np.array([np.frombuffer(BIN, dt, nc, o + k * st) for k in range(a['count'])])
    else: arr = np.frombuffer(BIN, dt, a['count'] * nc, o).reshape(a['count'], nc)
    if a.get('normalized') and dt != np.float32: arr = arr / np.iinfo(dt).max
    return arr.astype(np.float64) if dt == np.float32 or a.get('normalized') else arr
def trs(nd):
    M = np.eye(4)
    if 'matrix' in nd: return np.array(nd['matrix']).reshape(4, 4).T
    t = nd.get('translation', [0,0,0]); r = nd.get('rotation', [0,0,0,1]); s = nd.get('scale', [1,1,1])
    x, y, z, w = r
    R = np.array([[1-2*(y*y+z*z), 2*(x*y-z*w), 2*(x*z+y*w)], [2*(x*y+z*w), 1-2*(x*x+z*z), 2*(y*z-x*w)], [2*(x*z-y*w), 2*(y*z+x*w), 1-2*(x*x+y*y)]])
    M[:3, :3] = R * np.array(s); M[:3, 3] = t; return M
pai = {}
for i, nd in enumerate(j['nodes']):
    for c in nd.get('children', []): pai[c] = i
def mundo(i):
    M = trs(j['nodes'][i])
    while i in pai: i = pai[i]; M = trs(j['nodes'][i]) @ M
    return M
sk = j['skins'][0]; IB = acc(sk['inverseBindMatrices']).reshape(-1, 4, 4).transpose(0, 2, 1)
JM = np.array([mundo(ji) @ IB[k] for k, ji in enumerate(sk['joints'])])
novo_bin = bytearray(BIN)
for ni, nd in enumerate(j['nodes']):
    if 'mesh' not in nd: continue
    for p in j['meshes'][nd['mesh']]['primitives']:
        A = p['attributes']; P = acc(A['POSITION']); N = acc(A['NORMAL']) if 'NORMAL' in A else None
        nome_m = j['meshes'][nd['mesh']]['name']
        if 'high_poly' in nome_m: Mv = np.repeat(np.eye(4)[None], len(P), 0)   # corpo: dados brutos (a pele do arquivo está quebrada)
        elif 'JOINTS_0' in A:
            J = acc(A['JOINTS_0']).astype(int); W = acc(A['WEIGHTS_0']); W = W / np.maximum(W.sum(1, keepdims=True), 1e-9)
            Mv = np.einsum('vk,vkab->vab', W, JM[J])
        else: Mv = np.repeat(mundo(ni)[None], len(P), 0)
        Ph = np.concatenate([P, np.ones((len(P), 1))], 1); P2 = np.einsum('vab,vb->va', Mv, Ph)[:, :3]
        print(j['meshes'][nd['mesh']]['name'], len(P), "min", P2.min(0).round(3), "max", P2.max(0).round(3))
        # grava posições/normais assadas no lugar (float32, mesmo accessor)
        def gravar(ai, arr):
            a = j['accessors'][ai]; bv = j['bufferViews'][a['bufferView']]; o = bv.get('byteOffset', 0) + a.get('byteOffset', 0); st = bv.get('byteStride', 12) or 12
            for k in range(len(arr)): novo_bin[o + k*st: o + k*st + 12] = arr[k].astype(np.float32).tobytes()
            a['min'] = arr.min(0).tolist(); a['max'] = arr.max(0).tolist()
        gravar(A['POSITION'], P2)
        if N is not None:
            N2 = np.einsum('vab,vb->va', Mv[:, :3, :3], N); N2 /= np.maximum(np.linalg.norm(N2, axis=1, keepdims=True), 1e-9); gravar(A['NORMAL'], N2)
        for k in ('JOINTS_0', 'WEIGHTS_0', 'TANGENT'): A.pop(k, None)
    nd.pop('skin', None)
# cena só com as malhas na raiz, sem transformação
malhas = [i for i, nd in enumerate(j['nodes']) if 'mesh' in nd]
for i in malhas:
    for k in ('translation', 'rotation', 'scale', 'matrix'): j['nodes'][i].pop(k, None)
    j['nodes'][i].pop('children', None)
for nd in j['nodes']:
    if 'children' in nd: nd['children'] = [c for c in nd['children'] if c not in malhas]
j['scenes'] = [{'nodes': malhas}]; j['scene'] = 0; j.pop('skins', None); j.pop('animations', None)
js = json.dumps(j).encode(); js += b' ' * ((4 - len(js) % 4) % 4); bb = bytes(novo_bin); bb += b'\0' * ((4 - len(bb) % 4) % 4)
out = b'glTF' + struct.pack('<II', 2, 12 + 8 + len(js) + 8 + len(bb)) + struct.pack('<I', len(js)) + b'JSON' + js + struct.pack('<I', len(bb)) + b'BIN\0' + bb
open(DST, 'wb').write(out); print("gravado", DST, len(out) // 1024, "KB")
