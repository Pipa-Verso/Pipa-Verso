# 11/11/2026 (agente 1D-quadrada-unity): exporta do YAML da ReeloCity as malhas (MeshFilter+MeshRenderer), colisores e
# PipaDecorativa dos grupos onde há pipa de cenário (loja Reelo Pipas, oficina G125, Hall da Fama), em coordenadas do mundo,
# para remontar o entorno numa cena de prévia (sem abrir no editor a cena de 180 MB com a memória baixa).
# Uso: python -I contexto_cenario.py saida.json <fileID do Transform raiz> ...
import re, sys, json, numpy as np
import os
p = os.environ.get("CENA", r"D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63/Assets/PipaVerse/Cenas/ReeloCity.unity")
t = open(p, encoding='utf-8', errors='replace').read()
hdr = re.findall(r'\n--- !u!(\d+) &(-?\d+)([^\n]*)\n', t)
bl = re.split(r'\n--- !u!\d+ &-?\d+[^\n]*\n', t)[1:]
O = {h[1]: (h[0], b, 'stripped' in h[2]) for h, b in zip(hdr, bl)}
GDEC = "a00e345f633735744a22bc16ff5b7c3c"   # PipaDecorativa.cs
NUM = r'-?\d+(?:\.\d+)?(?:[eE][-+]?\d+)?'

def v3(s): return [float(x) for x in re.findall(NUM, s)[:3]]
def q4(s): return [float(x) for x in re.findall(NUM, s)[:4]]

def M(tid):
    b = O[tid][1]
    lp = v3(re.search(r'm_LocalPosition: ([^\n]*)', b).group(1))
    x, y, z, w = q4(re.search(r'm_LocalRotation: ([^\n]*)', b).group(1))
    ls = v3(re.search(r'm_LocalScale: ([^\n]*)', b).group(1))
    R = np.array([[1-2*(y*y+z*z), 2*(x*y-z*w), 2*(x*z+y*w)], [2*(x*y+z*w), 1-2*(x*x+z*z), 2*(y*z-x*w)], [2*(x*z-y*w), 2*(y*z+x*w), 1-2*(x*x+y*y)]])
    m = np.eye(4); m[:3, :3] = R @ np.diag(ls); m[:3, 3] = lp
    return m

def father(tid): return re.search(r'm_Father: \{fileID: (-?\d+)', O[tid][1]).group(1)

def world(tid):
    m = M(tid); f = father(tid)
    while f != '0' and f in O and not O[f][2]:
        m = M(f) @ m; f = father(f)
    return m

def go_of(tid): return re.search(r'm_GameObject: \{fileID: (-?\d+)', O[tid][1]).group(1)
def name(g): return re.search(r'm_Name: ([^\n]*)', O[g][1]).group(1)
def ref(s):
    m = re.search(r'fileID: (-?\d+)(?:, guid: ([0-9a-f]+))?', s)
    return [m.group(1), m.group(2) or '']
def cor(b, k):
    m = re.search(r'\n  ' + k + r': \{r: (' + NUM + r'), g: (' + NUM + r'), b: (' + NUM + r'), a: (' + NUM + r')\}', b)
    return [float(x) for x in m.groups()]
def fl(b, k): return float(re.search(r'\n  ' + k + r': (' + NUM + ')', b).group(1))

out = {'malhas': [], 'caixas': [], 'mcol': [], 'decor': [], 'faltou': 0}

def walk(tid, ativo, raiz=False):
    if tid not in O or O[tid][2]:
        out['faltou'] += 1; return
    g = go_of(tid); gb = O[g][1]; at = ativo and ('m_IsActive: 1' in gb or raiz)   # a raiz pode estar desligada (interiores ligam ao entrar)
    comps = [c for c in re.findall(r'component: \{fileID: (-?\d+)\}', gb) if c in O]
    W = world(tid).T.flatten().tolist(); nm = name(g)
    for c in comps:
        k, b = O[c][0], O[c][1]
        if k == '114' and GDEC in b:
            cr = re.search(r'\n  coresRabiola:((?:\n  - \{[^\n]*)*)', b)
            crs = [[float(x) for x in re.findall(NUM, l)[:4]] for l in cr.group(1).strip().split('\n') if l.strip()] if cr else []
            out['decor'].append({'nome': nm, 'pai': name(go_of(father(tid))), 'm': W, 'ativo': at, 'tipo': int(fl(b, 'tipo')),
                                 'cima': cor(b, 'cima'), 'baixo': cor(b, 'baixo'), 'altura': fl(b, 'altura'), 'comRabiola': int(fl(b, 'comRabiola')),
                                 'escalaRabiola': fl(b, 'escalaRabiola'), 'material': int(fl(b, 'material')), 'coresRabiola': crs})
        if k == '64' and at and 'm_Enabled: 1' in b:
            out['mcol'].append({'nome': nm, 'm': W, 'mesh': ref(re.search(r'm_Mesh: ([^\n]*)', b).group(1)), 'convex': 'm_Convex: 1' in b})
        if k == '65' and at and 'm_Enabled: 1' in b:
            out['caixas'].append({'nome': nm, 'm': W, 'size': v3(re.search(r'm_Size: ([^\n]*)', b).group(1)),
                                  'center': v3(re.search(r'm_Center: ([^\n]*)', b).group(1)), 'trigger': 'm_IsTrigger: 1' in b})
    mf = [c for c in comps if O[c][0] == '33']; mr = [c for c in comps if O[c][0] == '23']
    if mf and mr and at:
        b = O[mr[0]][1]
        mats = [ref(x) for x in re.findall(r'\n  - (\{fileID[^\n]*)', b.split('m_Materials:')[1].split('m_StaticBatchInfo')[0])]
        if 'm_Enabled: 1' in b:
            out['malhas'].append({'nome': nm, 'm': W, 'mesh': ref(re.search(r'm_Mesh: ([^\n]*)', O[mf[0]][1]).group(1)), 'mats': mats})
    ch = re.findall(r'  - \{fileID: (-?\d+)\}', O[tid][1].split('m_Children:')[1].split('m_Father')[0])
    for c in ch: walk(c, at)

for r in sys.argv[2:]: walk(r, True, True)
json.dump(out, open(sys.argv[1], 'w'))
print('malhas', len(out['malhas']), 'mcol', len(out['mcol']), 'caixas', len(out['caixas']), 'decor', len(out['decor']), 'faltou', out['faltou'])
