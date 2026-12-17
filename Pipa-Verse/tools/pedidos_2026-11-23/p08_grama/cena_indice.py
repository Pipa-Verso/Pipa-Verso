"""Indexa uma cena .unity (texto): renderers -> nome do GameObject, malha, materiais, caminho.
Uso: python cena_indice.py <cena> <saida.json>"""
import re, sys, json
cena, saida = sys.argv[1], sys.argv[2]
docs = {}
cur = None
re_head = re.compile(r'^--- !u!(\d+) &(-?\d+)')
with open(cena, encoding='utf-8', errors='replace') as f:
    for line in f:
        m = re_head.match(line)
        if m:
            cur = {'t': int(m.group(1)), 'id': m.group(2), 'mats': []}
            docs[cur['id']] = cur
            cur['_inmats'] = False
            continue
        if cur is None: continue
        s = line.strip()
        if s.startswith('m_Name:'): cur['name'] = s[7:].strip()
        elif s.startswith('m_GameObject:'): cur['go'] = re.search(r'fileID: (-?\d+)', s).group(1)
        elif s.startswith('m_Father:'): cur['father'] = re.search(r'fileID: (-?\d+)', s).group(1)
        elif s.startswith('m_Mesh:'):
            g = re.search(r'guid: (\w+)', s); cur['mesh'] = g.group(1) if g else None
        elif s.startswith('m_Materials:'): cur['_inmats'] = True
        elif cur.get('_inmats'):
            if s.startswith('- {fileID'):
                g = re.search(r'guid: (\w+)', s); cur['mats'].append(g.group(1) if g else '0')
            else: cur['_inmats'] = False
        elif s.startswith('m_LocalPosition:'):
            cur['pos'] = [float(x) for x in re.findall(r'[-\d.eE]+', s.split(':',1)[1])[:3]]
        elif s.startswith('m_IsActive:'): cur['ativo'] = s.endswith('1')
# go -> transform, mesh
tr_by_go = {}; mf_by_go = {}
for d in docs.values():
    if d['t'] == 4 and 'go' in d: tr_by_go[d['go']] = d
    if d['t'] == 33 and 'go' in d: mf_by_go[d['go']] = d
def caminho(go):
    nomes = []
    while go and go in docs:
        nomes.append(docs[go].get('name', '?'))
        t = tr_by_go.get(go)
        if not t or t.get('father') in (None, '0'): break
        go = docs.get(t['father'], {}).get('go')
    return '/'.join(reversed(nomes))
out = []
for d in docs.values():
    if d['t'] in (23, 137) and 'go' in d:
        go = d['go']; mf = mf_by_go.get(go, {})
        out.append({'go': go, 'nome': docs.get(go, {}).get('name'), 'caminho': caminho(go),
                    'ativo': docs.get(go, {}).get('ativo'), 'malha': mf.get('mesh') or d.get('mesh'),
                    'mats': d['mats'], 'pos': tr_by_go.get(go, {}).get('pos')})
json.dump(out, open(saida, 'w', encoding='utf-8'))
print(len(out), 'renderers')
