# t09: imagem da grade (vista de cima; +x para a direita, +z para baixo = sul, como o print do Eduardo olhando para o norte fica invertido)
# verde = grama vazia com folga, verde-escuro = grama vazia sem folga, cinza = ocupado, azul = rua/calçada/caminho, preto = fora do nível 3,
# vermelho = casas novas (se casas_t09.csv existir)
import sys, os, csv, pickle
import numpy as np
from PIL import Image, ImageDraw
SCR = sys.argv[1]; saida = sys.argv[2]
SUF = sys.argv[3] if len(sys.argv) > 3 else ''
d = np.load(SCR + '/grade' + SUF + '.npz')
topo, grama, outro, ocup, livre0, livre = d['topo'], d['grama'], d['outro'], d['ocup'], d['livre0'], d['livre']
X0, Z0, H = (float(sys.argv[4]), float(sys.argv[5]), 0.25) if len(sys.argv) > 5 else (-92.0, -22.0, 0.25)
NIV = float(sys.argv[6]) if len(sys.argv) > 6 else 3.0
NX, NZ = topo.shape
img = np.zeros((NZ, NX, 3), np.uint8)
n3 = (np.abs(topo - NIV) < 0.2) if NIV > 0.5 else (topo < 0.5)
img[n3.T] = (60, 40, 30)
img[(n3 & grama).T] = (40, 90, 40)
img[(n3 & outro).T] = (70, 90, 160)
img[(ocup > 0).T] = (150, 150, 150)
img[livre0.T] = (60, 140, 60)
img[livre.T] = (110, 220, 110)
im = Image.fromarray(img).resize((NX * 2, NZ * 2), Image.NEAREST)
dr = ImageDraw.Draw(im)
def px(x, z): return ((x - X0) / H * 2, (z - Z0) / H * 2)
for x in range(int(X0) // 10 * 10, int(X0 + NX * H) + 1, 10):
    dr.line([px(x, Z0), px(x, Z0 + 2)], fill=(255, 255, 0)); dr.text(px(x, Z0 + 2), str(x), fill=(255, 255, 0))
for z in range(int(Z0) // 10 * 10, int(Z0 + NZ * H) + 1, 10):
    dr.line([px(X0, z), px(X0 + 2, z)], fill=(255, 255, 0)); dr.text(px(X0 + 2, z), str(z), fill=(255, 255, 0))
csvp = os.path.join(os.path.dirname(os.path.abspath(__file__)), 'casas_t09.csv')
if os.environ.get('T09_CSV') and os.path.exists(csvp):
    for r in csv.DictReader(open(csvp, encoding='utf-8'), delimiter=';'):
        x0, x1, z0, z1 = (float(r[k]) for k in ('x_min', 'x_max', 'z_min', 'z_max'))
        dr.rectangle([px(x0, z0), px(x1, z1)], outline=(255, 40, 40), width=2)
        dr.text(px(x0 + 0.3, z0 + 0.3), r['id'] + ' G' + r['casa_modelo'], fill=(255, 255, 255))
im.save(saida)
print(saida)
