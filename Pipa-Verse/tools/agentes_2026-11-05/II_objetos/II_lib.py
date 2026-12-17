# II (05/11/2026): utilitários para navegar o índice da cena.
import re, pickle
R = re.compile(r'fileID: (-?\d+)(?:, guid: ([0-9a-f]+))?')
def load(p): return pickle.load(open(p, 'rb'))
def field(d, name):
    k = name + ':'
    for l in d['L']:
        t = l.lstrip()
        if t.startswith(k) and len(l) - len(t) <= 4: return t[len(k):].strip()
    return None
def fid(s):
    m = R.search(s or ''); return int(m.group(1)) if m else 0
def listrefs(d, name):
    out = []; on = False; k = '  ' + name + ':'
    for l in d['L']:
        if l.startswith(k): on = True; 
        elif on:
            if l.startswith('  - '): out.append(fid(l))
            else: break
    return out
class Cena:
    def __init__(s, docs):
        s.d = docs
        s.go_tr = {}; s.tr_go = {}; s.parent = {}; s.children = {}
        for k, d in docs.items():
            if d['t'] == 4 and not d['s']:
                g = fid(field(d, 'm_GameObject')); s.tr_go[k] = g; s.go_tr[g] = k
                p = fid(field(d, 'm_Father')); s.parent[k] = p
                s.children.setdefault(p, []).append(k)
        # prefab instances: parent transform
        s.pi_parent = {}
        for k, d in docs.items():
            if d['t'] == 1001:
                s.pi_parent[k] = fid(field(d, 'm_TransformParent'))
                s.children.setdefault(s.pi_parent[k], []).append(('PI', k))
    def name(s, go):
        d = s.d.get(go); 
        if not d: return '?'
        n = field(d, 'm_Name'); return n if n is not None else '?'
    def trname(s, tr):
        d = s.d.get(tr)
        if d and d['s']:
            pi = fid(field(d, 'm_PrefabInstance')); return '[PI %d]' % pi
        return s.name(s.tr_go.get(tr, 0))
    def path(s, tr):
        out = []
        while tr:
            out.append(s.trname(tr))
            d = s.d.get(tr)
            if d and d['s']:
                tr = s.pi_parent.get(fid(field(d, 'm_PrefabInstance')), 0)
            else:
                tr = s.parent.get(tr, 0)
        return '/'.join(reversed(out))
