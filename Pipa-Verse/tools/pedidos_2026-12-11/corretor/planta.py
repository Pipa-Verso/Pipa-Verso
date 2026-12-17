# Pedido 11/12 item 9: desenha a planta (vista de cima) do arquivo do c_dump.cs: topos (n.y > 0,8) pintados por malha, paredes como linhas grossas.
import sys, math
from PIL import Image, ImageDraw
arq, x0, x1, z0, z1, saida = sys.argv[1], *map(float, sys.argv[2:6]), sys.argv[6]
S = 1600 / max(x1 - x0, z1 - z0); W, H = int((x1 - x0) * S), int((z1 - z0) * S)
img = Image.new('RGB', (W, H), 'white'); d = ImageDraw.Draw(img)
cores = {}; pal = [(230,180,120),(150,200,150),(150,170,230),(230,150,200),(200,200,120),(120,220,220),(220,130,100)]
def P(x, z): return ((x - x0) * S, H - (z - z0) * S)
tops, walls = [], []
for l in open(arq, encoding='utf-8'):
    c = l.rstrip('\n').split('|'); nome = c[0]; pts = [tuple(map(float, q.split(','))) for q in c[3:6]]
    a, b, cc = pts; u = [b[i]-a[i] for i in range(3)]; v = [cc[i]-a[i] for i in range(3)]
    n = (u[1]*v[2]-u[2]*v[1], u[2]*v[0]-u[0]*v[2], u[0]*v[1]-u[1]*v[0]); L = math.sqrt(sum(x*x for x in n)) or 1
    if abs(n[1]) / L > 0.8:
        if min(p[1] for p in pts) > 0.1 or 'Asfalto' in nome: tops.append((nome, c[2], pts))
    elif abs(n[1]) / L < 0.3: walls.append((nome, c[2], pts))
for nome, mat, pts in sorted(tops, key=lambda t: max(p[1] for p in t[2])):
    k = nome if 'Asfalto' not in nome else 'Asfalto'
    if k not in cores: cores[k] = (90,90,90) if k == 'Asfalto' else pal[len(cores) % len(pal)]
    d.polygon([P(p[0], p[2]) for p in pts], fill=cores[k], outline=tuple(max(0, x-40) for x in cores[k]))
for nome, mat, pts in walls:
    hi = sorted(pts, key=lambda p: -p[1])[:2]
    col = (200,0,0) if nome == 'Calcadas' else (0,0,200)
    d.line([P(hi[0][0], hi[0][2]), P(hi[1][0], hi[1][2])], fill=col, width=3)
y = 5
for k, c in cores.items(): d.rectangle([5, y, 25, y+15], fill=c); d.text((30, y), k, fill='black'); y += 20
d.text((5, y), 'vermelho = parede guia velha (Calcadas); azul = parede de outra malha', fill='black')
for gx in range(math.ceil(x0), int(x1)+1):
    d.text((P(gx, z0)[0], H-12), str(gx), fill='black')
for gz in range(math.ceil(z0), int(z1)+1):
    d.text((2, P(x0, gz)[1]), str(gz), fill='black')
img.save(saida); print(len(tops), 'topos', len(walls), 'paredes', cores.keys())
