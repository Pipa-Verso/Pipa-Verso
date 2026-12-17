"""Aplica tools/logo_2026-12-07/logo_v2.png nos alvos dados (caminhos relativos a D:/Pipa Verse), no mesmo
tamanho de tela e na mesma área do desenho da logo antiga, e troca o base64 embutido nas páginas das vagas/painel."""
from PIL import Image
import os, shutil, base64, glob, sys
R = 'D:/Pipa Verse/'
novo = Image.open(R + 'Pipa-Verse/tools/logo_2026-12-07/logo_v2.png').convert('RGBA')
def bbox(im, t=24): return im.getchannel('A').point(lambda v: 255 if v > t else 0).getbbox()
nc = novo.crop(bbox(novo))
antes = R + 'Pipa-Verse/tools/logo_2026-12-07/antes/'
v1 = R + 'Pipa-Verse/tools/logo_2026-12-07/v1/'; os.makedirs(v1, exist_ok=True)
troca = {}
for a in sys.argv[1:]:
    p = R + a; key = a.replace('/', '__')
    shutil.copy2(p, v1 + key)
    old_b64 = base64.b64encode(open(p, 'rb').read()).decode()
    ref = Image.open(antes + key).convert('RGBA')
    W, H = ref.size; x0, y0, x1, y1 = bbox(ref); bw, bh = x1 - x0, y1 - y0
    s = min(bw / nc.width, bh / nc.height); nw, nh = round(nc.width * s), round(nc.height * s)
    r = nc.resize((nw, nh), Image.LANCZOS); out = Image.new('RGBA', (W, H), (0, 0, 0, 0))
    out.paste(r, (x0 + (bw - nw) // 2, y0 + (bh - nh) // 2), r)
    if p.endswith('.webp'): out.save(p, 'WEBP', quality=92)
    else: out.save(p, optimize=True)
    troca[old_b64] = base64.b64encode(open(p, 'rb').read()).decode()
    print('OK', a, (W, H), (nw, nh))
for f in glob.glob(R + 'Pipa-Verse/Contratacao/*.html') + glob.glob(R + 'Pipa-Verse/design/painel-creators/*.html'):
    t = open(f, encoding='utf-8').read(); c = 0
    for o, nv in troca.items():
        c += t.count(o); t = t.replace(o, nv)
    if c:
        open(f, 'w', encoding='utf-8', newline='').write(t); print('html', os.path.basename(f), c)
