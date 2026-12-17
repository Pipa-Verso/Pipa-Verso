# Lê a ReeloCity.unity (YAML) e dá a posição de mundo da fachada da Reelo Pipas (cadeia de Transforms; só leitura)
import re, sys
p = sys.argv[1]; go_alvo = sys.argv[2]
tr = {}; cur = None; buf = []
with open(p, encoding='utf-8', errors='ignore') as f:
    for line in f:
        if line.startswith('--- !u!'):
            if cur: tr[cur[0]] = ''.join(buf)
            m = re.match(r'--- !u!(\d+) &(-?\d+)', line)
            cur = (m.group(2),) if m and m.group(1) in ('4', '224') else None; buf = []
        elif cur: buf.append(line)
    if cur: tr[cur[0]] = ''.join(buf)
def campo(t, n):
    m = re.search(n + r': \{x: ([-\d.e]+), y: ([-\d.e]+), z: ([-\d.e]+)(?:, w: ([-\d.e]+))?\}', t)
    return [float(v) for v in m.groups() if v is not None]
alvo = [k for k, t in tr.items() if 'm_GameObject: {fileID: %s}' % go_alvo in t][0]
k = alvo
while k and k != '0':
    t = tr[k]; nm = re.search(r'm_GameObject: \{fileID: (-?\d+)\}', t).group(1)
    print(k, 'go', nm, 'pos', campo(t, 'm_LocalPosition'), 'rot', campo(t, 'm_LocalRotation'), 'esc', campo(t, 'm_LocalScale'))
    k = re.search(r'm_Father: \{fileID: (-?\d+)\}', t).group(1)
