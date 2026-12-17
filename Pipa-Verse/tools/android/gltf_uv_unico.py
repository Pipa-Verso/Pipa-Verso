"""Remove texCoord>0 de texturas de material quando o conjunto de UV é idêntico ao TEXCOORD_0.

glTFast no URP só aceita texCoord 0/1 e acusa erro (UVMulti) no índice 2. Só altera o JSON;
o bloco binário (malha/texturas) fica byte a byte igual. Recusa o arquivo se alguma UV divergir.
Uso: python tools/android/gltf_uv_unico.py <arquivo.gltf|.glb> [...]
"""
import json, struct, sys, os
import numpy as np

def carregar(p):
    b = open(p, 'rb').read()
    if b[:4] == b'glTF':
        ln = struct.unpack('<I', b[12:16])[0]
        return b, json.loads(b[20:20 + ln]), b[20 + ln:]
    return b, json.loads(b.decode('utf-8')), None

def uv(j, resto, d, ai):
    a = j['accessors'][ai]; bv = j['bufferViews'][a['bufferView']]
    assert a['componentType'] == 5126 and a['type'] == 'VEC2' and 'sparse' not in a
    if resto is not None:
        buf = resto[8:8 + struct.unpack('<I', resto[:4])[0]]
    else:
        buf = open(os.path.join(d, j['buffers'][bv['buffer']]['uri']), 'rb').read()
    off = bv.get('byteOffset', 0) + a.get('byteOffset', 0); st = bv.get('byteStride', 8)
    raw = np.frombuffer(buf, np.uint8, st * (a['count'] - 1) + 8, off)
    return np.lib.stride_tricks.as_strided(raw, (a['count'], 8), (st, 1)).copy().view(np.float32)

def corrigir(p):
    b, j, resto = carregar(p); d = os.path.dirname(p); n = 0
    for mi, mat in enumerate(j.get('materials', [])):
        infos = []
        def walk(o):
            if isinstance(o, dict):
                if 'index' in o and o.get('texCoord', 0) > 0: infos.append(o)
                for v in o.values(): walk(v)
            elif isinstance(o, list):
                for v in o: walk(v)
        walk(mat)
        for info in infos:
            t = info['texCoord']
            for m in j['meshes']:
                for pr in m['primitives']:
                    if pr.get('material') != mi: continue
                    at = pr['attributes']
                    if np.abs(uv(j, resto, d, at['TEXCOORD_%d' % t]) - uv(j, resto, d, at['TEXCOORD_0'])).max() != 0:
                        raise SystemExit(f'{p}: material {mi} TEXCOORD_{t} difere de TEXCOORD_0 — não alterado')
            del info['texCoord']; n += 1
    if not n:
        print(p, 'nada a corrigir'); return
    if resto is not None:
        js = json.dumps(j, ensure_ascii=False, separators=(',', ':')).encode('utf-8')
        js += b' ' * (-len(js) % 4)
        corpo = struct.pack('<I', len(js)) + b'JSON' + js + resto
        novo = b[:4] + struct.pack('<I', 2) + struct.pack('<I', 12 + len(corpo)) + corpo
    else:
        novo = json.dumps(j, ensure_ascii=False, indent=2).encode('utf-8')
    open(p, 'wb').write(novo)
    print(p, 'texCoord removidos:', n)

for p in sys.argv[1:]:
    corrigir(p)
