"""Item 04: materiais usados na cena (guids em MeshRenderer m_Materials) -> textura principal (_BaseMap/_MainTex) -> cor média
(reduzida) e cor _BaseColor. Lista os azulados (B - R > 8 no produto textura*cor). Leitura só, sem Unity."""
import re, sys, glob, os
from PIL import Image
sys.stdout.reconfigure(encoding='utf-8')
cena = sys.argv[1]
raiz = r'D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63/Assets'
usados = {}
for l in open(cena, encoding='utf-8', errors='replace'):
    if l.startswith('  - {fileID: 2100000, guid:'):
        g = l.split('guid: ')[1][:32]; usados[g] = usados.get(g, 0) + 1
g2p = {}
for meta in glob.glob(raiz + '/**/*.meta', recursive=True):
    if not (meta.endswith('.mat.meta') or meta.lower().endswith(('.png.meta', '.jpg.meta', '.jpeg.meta', '.tga.meta', '.tif.meta'))): continue
    with open(meta, encoding='utf-8', errors='replace') as f:
        for l in f:
            if l.startswith('guid:'): g2p[l.split()[1]] = meta[:-5]; break
res = []
for g, n in usados.items():
    p = g2p.get(g)
    if not p or not p.endswith('.mat'): continue
    t = open(p, encoding='utf-8', errors='replace').read()
    tex = None
    for nomeprop in ('_BaseMap', '_MainTex', '_BaseColorMap'):
        m = re.search(r'- %s:\s+m_Texture: \{fileID: \d+, guid: (\w+)' % nomeprop, t)
        if m: tex = g2p.get(m.group(1)); break
    cm = re.search(r'- _BaseColor: \{r: ([\d.e-]+), g: ([\d.e-]+), b: ([\d.e-]+)', t) or re.search(r'- _Color: \{r: ([\d.e-]+), g: ([\d.e-]+), b: ([\d.e-]+)', t)
    c = [float(x) for x in cm.groups()] if cm else [1, 1, 1]
    avg = (255, 255, 255)
    if tex:
        try:
            im = Image.open(tex).convert('RGB'); im.thumbnail((64, 64)); px = list(im.getdata())
            avg = tuple(sum(q[k] for q in px) / len(px) for k in range(3))
        except Exception as e: avg = None
    if avg is None: continue
    f = [avg[k] * c[k] for k in range(3)]
    if f[2] - f[0] > 8 and f[2] > 60:
        res.append((f[2] - f[0], os.path.relpath(p, raiz), n, [round(x) for x in f], os.path.basename(tex) if tex else '-'))
for r in sorted(res, reverse=True): print('B-R %5.1f | %s | %d usos | cor %s | tex %s' % r)
