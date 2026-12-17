# II (05/11/2026): lê a cena .unity (texto) e grava um índice compacto (pickle) para análise sem abrir o Unity.
import re, sys, pickle
F = sys.argv[1]; OUT = sys.argv[2]
hdr = re.compile(r'^--- !u!(\d+) &(-?\d+)( stripped)?')
ref = re.compile(r'fileID: (-?\d+)(?:, guid: ([0-9a-f]+))?')
docs = {}
cur = None
def flush():
    pass
with open(F, encoding='utf-8', errors='replace') as f:
    for line in f:
        if line.startswith('--- '):
            m = hdr.match(line)
            cur = {'t': int(m.group(1)), 's': bool(m.group(3)), 'L': []}
            docs[int(m.group(2))] = cur
            continue
        if cur is None: continue
        t = cur['t']
        # guardar só linhas úteis
        if t in (1, 4, 1001, 23, 205, 33, 64, 65, 136, 114, 108, 20) or cur['s']:
            cur['L'].append(line.rstrip('\n'))
pickle.dump(docs, open(OUT, 'wb'), protocol=4)
print(len(docs))
