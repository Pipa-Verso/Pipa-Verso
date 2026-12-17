# Lê ReeloCity.unity (YAML) e guarda em pickle: GameObjects, Transforms, MeshFilters, MeshColliders (sem as malhas embutidas).
import re, sys, pickle, os
CENA = r"D:\Pipa Verse\Pipa-Verse\PipaVerse-Unity63\Assets\PipaVerse\Cenas\ReeloCity.unity"
S = os.path.dirname(os.path.abspath(__file__))
go = {}; tr = {}; mf = {}; mc = {}; malhas = {}; outros = {}
cab = re.compile(r'^--- !u!(\d+) &(-?\d+)( stripped)?')
def fim(cls, fid, strip, linhas):
    if cls is None: return
    t = ''.join(linhas)
    if cls == 1:
        nm = re.search(r'm_Name: (.*)', t); comps = re.findall(r'component: \{fileID: (-?\d+)\}', t)
        go[fid] = dict(nome=nm.group(1).strip() if nm else '', comps=comps, ativo='m_IsActive: 1' in t, layer=int(re.search(r'm_Layer: (\d+)', t).group(1)) if 'm_Layer' in t else 0)
    elif cls == 4:
        g = re.search(r'm_GameObject: \{fileID: (-?\d+)\}', t)
        def v(k, n):
            m = re.search(k + r': \{' + ', '.join(c + r': ([-\d.e+]+)' for c in n) + r'\}', t)
            return tuple(float(x) for x in m.groups()) if m else None
        pai = re.search(r'm_Father: \{fileID: (-?\d+)\}', t)
        tr[fid] = dict(go=g.group(1) if g else None, q=v('m_LocalRotation', 'xyzw'), p=v('m_LocalPosition', 'xyz'), s=v('m_LocalScale', 'xyz'), pai=pai.group(1) if pai else '0', strip=bool(strip),
                       pref=(re.search(r'm_PrefabInstance: \{fileID: (-?\d+)\}', t) or [None, '0'])[1])
    elif cls == 33:
        g = re.search(r'm_GameObject: \{fileID: (-?\d+)\}', t); m = re.search(r'm_Mesh: \{fileID: (-?\d+)(?:, guid: ([0-9a-f]+))?', t)
        if g and m: mf[g.group(1)] = (m.group(1), m.group(2))
    elif cls == 64:
        g = re.search(r'm_GameObject: \{fileID: (-?\d+)\}', t); m = re.search(r'm_Mesh: \{fileID: (-?\d+)(?:, guid: ([0-9a-f]+))?', t)
        if g and m: mc[g.group(1)] = (m.group(1), m.group(2), 'm_Convex: 1' in t, 'm_Enabled: 1' in t, 'm_IsTrigger: 1' in t)
    elif cls == 43:
        nm = re.search(r'm_Name: (.*)', t); malhas[fid] = nm.group(1).strip() if nm else ''
    elif cls == 1001:
        outros[fid] = t if len(t) < 20000 else t[:20000]
cls = fid = strip = None; linhas = []
with open(CENA, encoding='utf-8', errors='replace') as f:
    for l in f:
        if l.startswith('--- !u!'):
            fim(cls, fid, strip, linhas)
            m = cab.match(l); c = int(m.group(1)); fid = m.group(2); strip = m.group(3)
            cls = c if c in (1, 4, 33, 64, 43, 1001) else None; linhas = []
        elif cls is not None and (cls != 43 or len(linhas) < 6): linhas.append(l)
fim(cls, fid, strip, linhas)
pickle.dump(dict(go=go, tr=tr, mf=mf, mc=mc, malhas=malhas, pref=outros), open(os.path.join(S, 'cena.pkl'), 'wb'))
print(len(go), 'GO', len(tr), 'Tr', len(mf), 'MF', len(mc), 'MC', len(malhas), 'malhas embutidas', len(outros), 'prefabs')
b = [(k, g) for k, g in go.items() if g['nome'].lower().startswith('banco')]
print(len(b), 'bancos GO')
for k, g in b[:400]:
    print(g['nome'], g['ativo'], 'MF', mf.get(k), 'MC', mc.get(k))
