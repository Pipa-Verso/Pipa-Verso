# 20/10/2026: compara NOME_a.png e NOME_b.png (mesma câmera, 6 quadros de diferença) e marca em vermelho o que mudou além do
# ruído (o que pisca). Grava NOME_diff.png e imprime a porcentagem da tela que mudou.
import sys, os
from PIL import Image, ImageChops
D = os.path.join(os.path.dirname(os.path.abspath(__file__)), 'pisca')
for nome in sys.argv[1:]:
    a = Image.open(os.path.join(D, nome + '_a.png')).convert('RGB'); b = Image.open(os.path.join(D, nome + '_b.png')).convert('RGB')
    d = ImageChops.difference(a, b).convert('L').point(lambda v: 255 if v > 40 else 0)
    n = sum(1 for v in d.getdata() if v); tot = d.size[0] * d.size[1]
    out = a.copy(); out.paste((255, 0, 0), mask=d); out.save(os.path.join(D, nome + '_diff.png'))
    print(f'{nome}: {100 * n / tot:.2f}% da tela mudou entre os dois quadros')
