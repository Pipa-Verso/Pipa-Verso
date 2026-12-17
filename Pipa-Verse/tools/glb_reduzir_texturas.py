# 17/10/2026 (build para placa de 2 GB): o glTFast importa as texturas dos .glb SEM compressão e sem streaming de mip
# (ficam inteiras na memória de vídeo; 47 .glb somavam 11,3 GB e o sharedassets1.assets.resS passou de 4 GB, o que
# corrompia o level1 do build). Este script reescreve cada .glb com as imagens reduzidas (lado máximo MAX, mesmo formato
# PNG/JPEG, mesma ordem e nomes) — malhas, materiais e nós ficam idênticos. O original vai para Backups/glb_originais_<data>.
# Uso: python -I tools/glb_reduzir_texturas.py <pasta do projeto Unity>
import io, json, os, shutil, struct, sys, glob
from PIL import Image
Image.MAX_IMAGE_PIXELS = None

MAX_PADRAO = 1024
MAX_ESPECIAL = {'EstatuaDigo.glb': 2048, 'digo_novo.glb': 2048}
DATA = '2026-10-17'


def ler(p):
    d = open(p, 'rb').read()
    if d[:4] != b'glTF':
        return None
    jl = struct.unpack('<I', d[12:16])[0]
    j = json.loads(d[20:20 + jl])
    off = 20 + jl
    bl = struct.unpack('<I', d[off:off + 4])[0]
    return j, bytearray(d[off + 8:off + 8 + bl])


def pad4(b, enchimento=b'\x00'):
    while len(b) % 4:
        b += enchimento
    return b


def reduzir(p, maxlado, raiz, backup):
    r = ler(p)
    if r is None:
        return 0, 0
    j, binb = r
    imgs = {im['bufferView']: im for im in j.get('images', []) if 'bufferView' in im}
    novos = {}
    for bvi, im in imgs.items():
        bv = j['bufferViews'][bvi]
        s = bv.get('byteOffset', 0)
        dado = bytes(binb[s:s + bv['byteLength']])
        try:
            img = Image.open(io.BytesIO(dado))
            img.load()
        except Exception:
            continue
        w, h = img.size
        if max(w, h) <= maxlado:
            continue
        k = maxlado / max(w, h)
        img2 = img.resize((max(1, round(w * k)), max(1, round(h * k))), Image.LANCZOS)
        out = io.BytesIO()
        mime = im.get('mimeType', 'image/png')
        if mime == 'image/jpeg':
            img2.convert('RGB').save(out, 'JPEG', quality=92)
        else:
            img2.save(out, 'PNG', optimize=True)
        novos[bvi] = out.getvalue()
    if not novos:
        return 0, 0
    # monta o buffer de novo, view por view, na ordem original (alinhado a 4 bytes)
    ordem = sorted(range(len(j['bufferViews'])), key=lambda i: j['bufferViews'][i].get('byteOffset', 0))
    nb = bytearray()
    for i in ordem:
        bv = j['bufferViews'][i]
        if bv.get('buffer', 0) != 0:
            continue
        s = bv.get('byteOffset', 0)
        dado = novos.get(i, bytes(binb[s:s + bv['byteLength']]))
        nb = pad4(nb)
        bv['byteOffset'] = len(nb)
        bv['byteLength'] = len(dado)
        nb += dado
    nb = pad4(nb)
    j['buffers'][0]['byteLength'] = len(nb)
    js = pad4(bytearray(json.dumps(j, separators=(',', ':'), ensure_ascii=False).encode('utf-8')), b' ')
    total = 12 + 8 + len(js) + 8 + len(nb)
    saida = struct.pack('<4sII', b'glTF', 2, total) + struct.pack('<I4s', len(js), b'JSON') + bytes(js) + struct.pack('<I4s', len(nb), b'BIN\x00') + bytes(nb)
    antes = os.path.getsize(p)
    if backup:   # sem backup = cópia descartável (versão Web, tools/web/sincronizar.py)
        rel = os.path.relpath(p, raiz)
        dst = os.path.join(backup, rel)
        os.makedirs(os.path.dirname(dst), exist_ok=True)
        if not os.path.exists(dst):
            shutil.copy2(p, dst)
    open(p, 'wb').write(saida)
    return len(novos), antes - len(saida)


def main():
    proj = sys.argv[1]
    backup = os.path.join(os.path.dirname(os.path.abspath(proj)), 'Backups', 'glb_originais_' + DATA)
    tot_img = 0
    for p in sorted(glob.glob(os.path.join(proj, 'Assets', '**', '*.glb'), recursive=True)):
        m = MAX_ESPECIAL.get(os.path.basename(p), MAX_PADRAO)
        n, eco = reduzir(p, m, proj, backup)
        if n:
            tot_img += n
            print(f'{n:3d} imagens -> {m}  ({eco / 2**20:6.1f} MB a menos no arquivo)  {os.path.relpath(p, proj)}')
    print('imagens reduzidas:', tot_img, '| originais em', backup)


if __name__ == '__main__':
    main()
