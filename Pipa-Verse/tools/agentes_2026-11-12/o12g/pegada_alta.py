# O12G — pegada do PRÉDIO a partir das peças altas (≥ 2,5 m) de cada .glb: ignora placa/praça/calçada/muretas/canteiros
# que vieram junto do Sketchfab. Só leitura. Saída: pegada_alta.json (Blender: x, y=-z_gltf, z=y_gltf).
import json, struct, os, sys, glob
import numpy as np
ns = {}; exec(open(os.path.join(os.path.dirname(os.path.abspath(__file__)), 'glb_medidas.py'), encoding='utf-8').read().split('for pat in sys.argv')[0], ns)
A = 'D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63/Assets/PipaVerse/Cenario/'
P = json.load(open('predios_params.json', encoding='utf-8'))
out = {}
for nome, p in P.items():
    if p.get('tipo') == 'K': continue
    with open(A + p['arq'], 'rb') as f:
        f.read(12); L, _ = struct.unpack('<II', f.read(8)); j = json.loads(f.read(L))
    acc = j['accessors']; meshes = j.get('meshes', []); nodes = j.get('nodes', [])
    caixas = []
    def walk(i, M0):
        n = nodes[i]; M = M0 @ ns['trs'](n)
        if 'mesh' in n:
            for pr in meshes[n['mesh']]['primitives']:
                a = acc[pr['attributes']['POSITION']]; pts = []
                for cx in (a['min'][0], a['max'][0]):
                    for cy in (a['min'][1], a['max'][1]):
                        for cz in (a['min'][2], a['max'][2]):
                            pts.append((M @ np.array([cx, cy, cz, 1]))[:3])
                pts = np.array(pts); lo, hi = pts.min(0), pts.max(0)
                caixas.append((lo, hi))
        for c in n.get('children', []): walk(c, M)
    for r in j['scenes'][j.get('scene', 0)]['nodes']: walk(r, np.eye(4))
    allo = np.min([c[0] for c in caixas], 0); allh = np.max([c[1] for c in caixas], 0)
    z0 = allo[1]
    sketch = not (nome.startswith('Predio_') or nome.startswith('T31_') or nome == 'Predio1')
    if sketch:  # Sketchfab: o prédio são as peças altas (≥ 5 m) ou que começam acima do térreo (≥ 2 m); placa/praça/pódio baixo saem
        altas = [c for c in caixas if (c[1][1] - c[0][1] >= 5.0 or c[0][1] - z0 >= 2.0) and (c[1][1] - c[0][1]) > 0.3]
    else:       # nossos (Reais/T31): a pegada inteira é o prédio (sacadas e marquises incluídas)
        altas = caixas
    lo = np.min([c[0] for c in altas], 0); hi = np.max([c[1] for c in altas], 0)
    W, D = hi[0] - lo[0], hi[2] - lo[2]; H = hi[1] - allo[1]
    out[nome] = dict(W=round(float(W), 2), D=round(float(D), 2), H=round(float(H), 2),
                     centro=[round(float((lo[0] + hi[0]) / 2), 3), round(float(-(lo[2] + hi[2]) / 2), 3), round(float(allo[1]), 3)],
                     antes=[p['W'], p['D'], p['H']], pecas=len(caixas), altas=len(altas))
json.dump(out, open('pegada_alta.json', 'w', encoding='utf-8'), indent=1)
for k, v in out.items():
    a = v['antes']
    if abs(v['W'] - a[0]) > 0.5 or abs(v['D'] - a[1]) > 0.5 or abs(v['H'] - a[2]) > 0.3:
        print(f"{k:50s} antes {a[0]:.1f}x{a[1]:.1f}x{a[2]:.1f} -> {v['W']:.1f}x{v['D']:.1f}x{v['H']:.1f}  ({v['altas']}/{v['pecas']} peças)")
