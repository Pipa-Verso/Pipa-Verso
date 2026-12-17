# o12h 13/11/2026: tira as texturas embutidas dos <planta>_LowPoly.glb (o glTFast importaria sem compressão; LEI "todo .glb passa
# no otimiza_glb"). No Unity a malha usa materiais próprios (.mat) com o atlas em PNG comprimido, então o .glb leva só a malha
# e os materiais "vazios". Refaz o BIN só com os bufferViews dos accessors.
# uso: python glb_sem_textura.py <entrada.glb> <saida.glb>
import json, struct, sys

src, dst = sys.argv[1], sys.argv[2]
b = open(src, 'rb').read()
magic, ver, tot = struct.unpack_from('<III', b, 0)
assert magic == 0x46546C67
p = 12; js = None; binc = b''
while p < tot:
    ln, ty = struct.unpack_from('<II', b, p); data = b[p + 8:p + 8 + ln]; p += 8 + ln
    if ty == 0x4E4F534A: js = json.loads(data.decode('utf-8'))
    elif ty == 0x004E4942: binc = data
for k in ('images', 'textures', 'samplers'):
    js.pop(k, None)
for m in js.get('materials', []):
    pbr = m.get('pbrMetallicRoughness', {})
    for t in ('baseColorTexture', 'metallicRoughnessTexture'):
        pbr.pop(t, None)
    for t in ('normalTexture', 'occlusionTexture', 'emissiveTexture'):
        m.pop(t, None)
usados = sorted({a['bufferView'] for a in js['accessors'] if 'bufferView' in a})
novo = bytearray(); mapa = {}; bvs = []
for i in usados:
    bv = dict(js['bufferViews'][i]); off = bv.get('byteOffset', 0)
    while len(novo) % 4: novo.append(0)
    dado = binc[off:off + bv['byteLength']]
    bv['byteOffset'] = len(novo); bv['buffer'] = 0; novo += dado
    mapa[i] = len(bvs); bvs.append(bv)
for a in js['accessors']:
    if 'bufferView' in a: a['bufferView'] = mapa[a['bufferView']]
js['bufferViews'] = bvs
while len(novo) % 4: novo.append(0)
js['buffers'] = [{'byteLength': len(novo)}]
jb = json.dumps(js, separators=(',', ':')).encode('utf-8')
while len(jb) % 4: jb += b' '
out = struct.pack('<III', 0x46546C67, 2, 12 + 8 + len(jb) + 8 + len(novo)) + struct.pack('<II', len(jb), 0x4E4F534A) + jb + struct.pack('<II', len(novo), 0x004E4942) + bytes(novo)
open(dst, 'wb').write(out)
print(src.split('/')[-1], len(b), '->', len(out), 'bytes')
