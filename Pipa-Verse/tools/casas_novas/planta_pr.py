# Planta 2D do lado da Praça: lotes (verde = sem casa), casas novas (laranja = Praça, azul = Vila/Laje), ruas.
import json, struct, sys, numpy as np
from PIL import Image, ImageDraw
from shapely.geometry import box
from shapely import affinity
P = json.load(open(sys.argv[1])); cat = json.load(open('catalogo_real.json'))
MV = json.load(open('../malha/unity/malha_viaria.json', encoding='utf-8'))
pr = [l for l in P['lotes'] if l['g'] == 'PR']
x0 = min(l['c'][0] for l in pr) - 30; x1 = max(l['c'][0] for l in pr) + 30; y0 = min(l['c'][1] for l in pr) - 30; y1 = max(l['c'][1] for l in pr) + 30
k = 1.6; im = Image.new('RGB', (int((x1 - x0) * k), int((y1 - y0) * k)), (225, 225, 220)); d = ImageDraw.Draw(im)
px = lambda x, y: ((x - x0) * k, (y1 - y) * k)
with open('../malha/unity/malha_viaria.bin', 'rb') as fh:
    for nome, cor in (('Calcadas', (180, 180, 175)), ('Asfalto', (70, 70, 75))):
        i = MV['malhas'][nome]; fh.seek(i['pos']); nv, nt, npar = struct.unpack('<iii', fh.read(12))
        U = np.frombuffer(fh.read(nv * 12), np.float32).reshape(-1, 3, 3)[:nt]
        for t in U:
            if x0 < t[0, 0] < x1 and y0 < t[0, 2] < y1: d.polygon([px(v[0], v[2]) for v in t], fill=cor)
vaz = set(P['lotes_vazios'])
for l in P['lotes']:
    (bx, by), f, w, dd = l['c'], l['f'], l['w'], l['d']; t = (-f[1], f[0])
    d.polygon([px(bx + f[0] * a * dd / 2 + t[0] * b * w / 2, by + f[1] * a * dd / 2 + t[1] * b * w / 2) for a, b in ((1, 1), (1, -1), (-1, -1), (-1, 1))],
              fill=(110, 170, 90) if l['i'] in vaz else (205, 205, 195), outline=(90, 90, 90))
for c in P['casas']:
    lx, ly = cat[c['modelo']]['tam'][:2]
    p = affinity.translate(affinity.rotate(box(-lx / 2, -ly / 2, lx / 2, ly / 2), c['yaw'], origin=(0, 0)), c['x'], c['y'])
    d.polygon([px(*q) for q in p.exterior.coords], fill=(235, 140, 60) if c['modelo'].startswith('Praca') else (90, 130, 210), outline='black')
im.save(sys.argv[2]); print(im.size)
