# 18/10/2026 (aprovado pelo Eduardo: "Agora sim"): grama realista no gramado da mansão Praca_Casa2 (Material.006).
# Troca, dentro dos .glb, as 3 imagens usadas só por esse material: cor = Grass004 × AO 40%; normal = Grass004 (OpenGL);
# ORM = R 1 (sem oclusão), G rugosidade 0,75–0,95, B 0. Tira occlusionTexture. UV do gramado × 4,35 (tile de 2,5 m). 1024 px.
import json, struct, io, sys, os
import numpy as np
from PIL import Image
R = r"D:\Pipa Verse\Pipa-Verse"
T = os.path.join(R, "Texturas gratuitas", "grama"); U = os.path.join(R, "PipaVerse-Unity63", "Assets", "PipaVerse", "Cenario", "CasasNovas")
ESC = 4.35
def jpg(img):
    b = io.BytesIO(); img.convert('RGB').resize((1024, 1024), Image.LANCZOS).save(b, 'JPEG', quality=92); return b.getvalue()
cor = np.asarray(Image.open(os.path.join(T, "grama_cor.jpg")).convert('RGB')).astype(float)
ao = np.asarray(Image.open(os.path.join(T, "grama_ao.jpg")).convert('L')).astype(float)[..., None] / 255
COR = jpg(Image.fromarray(np.clip(cor * (0.6 + 0.4 * ao), 0, 255).astype(np.uint8)))
NOR = jpg(Image.open(os.path.join(T, "grama_normal.jpg")))
rug = np.asarray(Image.open(os.path.join(T, "grama_rugosidade.jpg")).convert('L')).astype(float) / 255
orm = np.stack([np.full_like(rug, 255), (0.75 + 0.2 * rug) * 255, np.zeros_like(rug)], -1).astype(np.uint8)
ORM = jpg(Image.fromarray(orm))
for nome in ("Praca_Casa2.glb", "Praca_Casa2_LOD1.glb"):
    f = os.path.join(U, nome); d = open(f, 'rb').read()
    n = struct.unpack('<I', d[12:16])[0]; j = json.loads(d[20:20 + n]); b0 = 20 + n + 8
    binv = d[b0:b0 + struct.unpack('<I', d[20 + n:24 + n])[0]]
    mi = next(i for i, m in enumerate(j['materials']) if m['name'] == 'Material.006'); m = j['materials'][mi]
    src = lambda t: j['textures'][t['index']]['source']
    novos = {src(m['pbrMetallicRoughness']['baseColorTexture']): COR, src(m['normalTexture']): NOR,
             src(m['pbrMetallicRoughness']['metallicRoughnessTexture']): ORM}
    # nenhuma outra material usa essas imagens
    for i, mm in enumerate(j['materials']):
        if i == mi: continue
        for v in list(mm.values()) + list(mm.get('pbrMetallicRoughness', {}).values()):
            assert not (isinstance(v, dict) and 'index' in v and src(v) in novos), (nome, i)
    m.pop('occlusionTexture', None); m['pbrMetallicRoughness']['metallicFactor'] = 0; m['pbrMetallicRoughness']['roughnessFactor'] = 1
    m['name'] = 'Grama_mansao_real'
    troca_bv = {j['images'][s]['bufferView']: dados for s, dados in novos.items()}
    for s in novos: j['images'][s]['mimeType'] = 'image/jpeg'
    # UV do gramado
    prim = next(p for me in j['meshes'] for p in me['primitives'] if p.get('material') == mi)
    acc = j['accessors'][prim['attributes']['TEXCOORD_0']]; bv = j['bufferViews'][acc['bufferView']]
    o = bv.get('byteOffset', 0) + acc.get('byteOffset', 0); st = bv.get('byteStride', 8)
    uvs = bytearray(binv)
    for k in range(acc['count']):
        u, v = struct.unpack_from('<2f', uvs, o + k * st); struct.pack_into('<2f', uvs, o + k * st, u * ESC, v * ESC)
    if 'min' in acc: acc['min'] = [x * ESC for x in acc['min']]; acc['max'] = [x * ESC for x in acc['max']]
    # remonta o BIN na ordem dos bufferViews
    novo = bytearray()
    for i, bv in enumerate(j['bufferViews']):
        dados = troca_bv.get(i) or bytes(uvs[bv.get('byteOffset', 0):bv.get('byteOffset', 0) + bv['byteLength']])
        while len(novo) % 4: novo += b'\0'
        bv['byteOffset'] = len(novo); bv['byteLength'] = len(dados); novo += dados
    while len(novo) % 4: novo += b'\0'
    j['buffers'][0]['byteLength'] = len(novo)
    js = json.dumps(j, separators=(',', ':')).encode()
    while len(js) % 4: js += b' '
    out = b'glTF' + struct.pack('<II', 2, 12 + 8 + len(js) + 8 + len(novo)) + struct.pack('<I', len(js)) + b'JSON' + js + struct.pack('<I', len(novo)) + b'BIN\0' + bytes(novo)
    open(f + ".tmp", 'wb').write(out); os.replace(f + ".tmp", f)
    print(nome, len(d), "->", len(out))
