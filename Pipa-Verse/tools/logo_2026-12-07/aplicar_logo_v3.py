"""Logo v3 (pipa na frente, quadro 0 do GIF) nos alvos estáticos: preenche a tela inteira do arquivo (2% de margem),
para a logo aparecer maior na mesma caixa da interface."""
from PIL import Image
import os, shutil, sys
R = 'D:/Pipa Verse/'
logo = Image.open(R + 'Pipa-Verse/tools/logo_2026-12-07/v3/quadro0.png').convert('RGBA')
v2 = R + 'Pipa-Verse/tools/logo_2026-12-07/v2_antes_v3/'; os.makedirs(v2, exist_ok=True)
for a in sys.argv[1:]:
    p = R + a; shutil.copy2(p, v2 + a.replace('/', '__'))
    W, H = Image.open(p).size
    s = min(W * 0.98 / logo.width, H * 0.98 / logo.height)
    nw, nh = round(logo.width * s), round(logo.height * s)
    out = Image.new('RGBA', (W, H), (0, 0, 0, 0)); r = logo.resize((nw, nh), Image.LANCZOS)
    out.paste(r, ((W - nw) // 2, (H - nh) // 2), r)
    if p.endswith('.webp'): out.save(p, 'WEBP', quality=92)
    else: out.save(p, optimize=True)
    print('OK', a, (W, H), (nw, nh))
