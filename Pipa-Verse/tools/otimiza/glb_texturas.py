# 20/10/2026: lê todos os .glb de Assets e mede as imagens embutidas (largura × altura). O glTFast importa essas texturas SEM
# compressão (RGBA32 + mips = largura × altura × 4 × 1,33 bytes na placa de vídeo). Grava glb_texturas.tsv e imprime o resumo.
import json, os, struct, sys
RAIZ = r"D:\Pipa Verse\Pipa-Verse\PipaVerse-Unity63\Assets"
SAIDA = os.path.join(os.path.dirname(os.path.abspath(__file__)), "glb_texturas.tsv")

def dims(b):
    if b[:8] == b'\x89PNG\r\n\x1a\n': return struct.unpack('>II', b[16:24])
    if b[:2] == b'\xff\xd8':
        i = 2
        while i < len(b) - 9:
            if b[i] != 0xFF: i += 1; continue
            m = b[i + 1]
            if m in (0xC0, 0xC1, 0xC2): h, w = struct.unpack('>HH', b[i + 5:i + 9]); return w, h
            i += 2 + struct.unpack('>H', b[i + 2:i + 4])[0]
    return 0, 0

linhas = []; porpasta = {}
for raiz, _, arqs in os.walk(RAIZ):
    for a in arqs:
        if not a.lower().endswith('.glb'): continue
        p = os.path.join(raiz, a)
        try:
            with open(p, 'rb') as f: d = f.read()
            n = struct.unpack('<I', d[12:16])[0]; js = json.loads(d[20:20 + n]); bin0 = 20 + n + 8
            bvs = js.get('bufferViews', []); total = 0; qt = 0; maior = 0
            for im in js.get('images', []):
                if 'bufferView' not in im: continue
                bv = bvs[im['bufferView']]; o = bin0 + bv.get('byteOffset', 0)
                w, h = dims(d[o:o + 65536]); qt += 1; maior = max(maior, w, h)
                total += w * h * 4 * 4 / 3
            rel = os.path.relpath(p, RAIZ); pasta = '/'.join(rel.replace('\\', '/').split('/')[:3])
            linhas.append((total, qt, maior, os.path.getsize(p), rel))
            pv = porpasta.setdefault(pasta, [0, 0, 0]); pv[0] += total; pv[1] += 1; pv[2] += qt
        except Exception as e:
            print('erro', p, e, file=sys.stderr)
linhas.sort(reverse=True)
with open(SAIDA, 'w', encoding='utf-8') as f:
    f.write('MB_na_placa\timagens\tmaior_lado\tMB_arquivo\tglb\n')
    for t, q, m, s, r in linhas: f.write(f'{t/1048576:.1f}\t{q}\t{m}\t{s/1048576:.1f}\t{r}\n')
print(f'{len(linhas)} glb; texturas na placa (sem compressão): {sum(l[0] for l in linhas)/1073741824:.2f} GB')
for k, v in sorted(porpasta.items(), key=lambda kv: -kv[1][0])[:15]:
    print(f'{v[0]/1048576:8.0f} MB  {v[1]:4d} glb  {v[2]:5d} imagens  {k}')
print('maiores:'); [print(f'  {t/1048576:7.0f} MB {m}px {r}') for t, q, m, s, r in linhas[:12]]
