"""T06b (26/11): lê a cena fonte em texto (sem Unity) e lista todo MeshRenderer que usa um material (guid), com caminho do
objeto, lista de materiais, malha (fileID+guid) e posição no mundo (cadeia de Transforms, só translação+rotação+escala).
Também lista renderers cujo nome bate um padrão (ex. Calcada_quadra_).
Uso: python cena_mats.py <cena.unity> <guid_material> [padrao_nome] > saida.txt
Leve na memória: guarda só os campos usados."""
import re, sys, numpy as np
sys.stdout.reconfigure(encoding="utf-8")
cena, alvo = sys.argv[1], sys.argv[2]
padrao = sys.argv[3] if len(sys.argv) > 3 else None
re_head = re.compile(r'^--- !u!(\d+) &(-?\d+)')
re_v = re.compile(r'\{x: ([-\d.eE+]+), y: ([-\d.eE+]+), z: ([-\d.eE+]+)(?:, w: ([-\d.eE+]+))?\}')
nome = {}; tr = {}; mf = {}; mr = {}
t = None; cid = None; inm = False
with open(cena, encoding='utf-8', errors='replace') as f:
    for line in f:
        m = re_head.match(line)
        if m:
            t = int(m.group(1)); cid = m.group(2); inm = False
            if t == 4: tr[cid] = {}
            elif t == 33: mf[cid] = {}
            elif t == 23: mr[cid] = {'mats': []}
            continue
        s = line.strip()
        if t == 1 and s.startswith('m_Name:'):
            nome[cid] = s[7:].strip()
        elif t in (4, 33, 23):
            d = tr[cid] if t == 4 else (mf[cid] if t == 33 else mr[cid])
            if s.startswith('m_GameObject:'): d['go'] = re.search(r'fileID: (-?\d+)', s).group(1)
            elif t == 4 and s.startswith('m_Father:'): d['pai'] = re.search(r'fileID: (-?\d+)', s).group(1)
            elif t == 4 and s.startswith('m_LocalPosition:'): d['p'] = [float(x) for x in re_v.search(s).groups()[:3]]
            elif t == 4 and s.startswith('m_LocalRotation:'): d['r'] = [float(x) for x in re_v.search(s).groups()]
            elif t == 4 and s.startswith('m_LocalScale:'): d['e'] = [float(x) for x in re_v.search(s).groups()[:3]]
            elif t == 33 and s.startswith('m_Mesh:'):
                fm = re.search(r'fileID: (-?\d+)(?:, guid: (\w+))?', s); d['mesh'] = (fm.group(1), fm.group(2))
            elif t == 23:
                if s.startswith('m_Materials:'): inm = True
                elif inm and s.startswith('- {fileID'):
                    g = re.search(r'guid: (\w+)', s); d['mats'].append(g.group(1) if g else '0')
                elif inm: inm = False
                if s.startswith('m_Enabled:'): d['hab'] = s.endswith('1')
tr_go = {d['go']: k for k, d in tr.items() if 'go' in d}
mf_go = {d['go']: d for d in mf.values() if 'go' in d}

def q2m(q):
    x, y, z, w = q
    return np.array([[1-2*(y*y+z*z), 2*(x*y-z*w), 2*(x*z+y*w)], [2*(x*y+z*w), 1-2*(x*x+z*z), 2*(y*z-x*w)], [2*(x*z-y*w), 2*(y*z+x*w), 1-2*(x*x+y*y)]])

def mundo(tid):
    M = np.eye(4)
    while tid and tid in tr:
        d = tr[tid]; L = np.eye(4)
        L[:3, :3] = q2m(d.get('r', [0, 0, 0, 1])) * np.array(d.get('e', [1, 1, 1])); L[:3, 3] = d.get('p', [0, 0, 0])
        M = L @ M; tid = d.get('pai')
    return M

def caminho(go):
    ns = []; tid = tr_go.get(go)
    while tid and tid in tr:
        ns.append(nome.get(tr[tid].get('go'), '?')); tid = tr[tid].get('pai')
    return '/'.join(reversed(ns))

for rid, d in mr.items():
    go = d.get('go'); n = nome.get(go, '')
    if alvo in d['mats'] or (padrao and padrao in n):
        M = mundo(tr_go.get(go)); f = mf_go.get(go, {})
        print('%s | MR &%s GO &%s | mats %s | malha %s | mundo (%.1f, %.2f, %.1f) | hab %s' % (
            caminho(go), rid, go, d['mats'], f.get('mesh'), M[0, 3], M[1, 3], M[2, 3], d.get('hab')))
