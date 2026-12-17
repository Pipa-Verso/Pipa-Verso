import os as _os
AQUI = _os.path.dirname(_os.path.abspath(__file__))
DADOS = _os.path.join(AQUI, 'dados'); _os.makedirs(DADOS, exist_ok=True)
import re, json, sys, math, collections
p = sys.argv[1] if len(sys.argv) > 1 else _os.path.join(AQUI, "..", "..", "..", "PipaVerse-Unity63", "Assets", "PipaVerse", "Cenas", "ReeloCity.unity")
out = sys.argv[2] if len(sys.argv) > 2 else _os.path.join(DADOS, "cena.json")
objs = {}  # fileID -> (type, dict of interesting fields)
cur = None
hdr = re.compile(r'^--- !u!(\d+) &(-?\d+)')
go_name = {}; go_act = {}; go_comps = collections.defaultdict(list)
tr = {}  # transform id -> dict(go, father, pos, rot, scale)
pi = {}  # prefab instance id -> dict(parent, mods)
stripped_go = {}
typ = None; fid = None; buf = {}
def flush():
    global typ, fid, buf
    if typ is None: return
    if typ == '1':
        go_name[fid] = buf.get('m_Name', ''); go_act[fid] = buf.get('act', True)
        go_comps[fid]  # ensure
    elif typ in ('4', '224'):
        tr[fid] = buf
    elif typ == '1001':
        pi[fid] = buf
    else:
        g = buf.get('m_GameObject')
        if g: go_comps[g].append(typ)
    typ = None; buf = {}
rx_go = re.compile(r'm_GameObject: \{fileID: (-?\d+)')
rx_f = re.compile(r'm_Father: \{fileID: (-?\d+)')
rx_v = re.compile(r'\{x: ([-\d.eE]+), y: ([-\d.eE]+), z: ([-\d.eE]+)(?:, w: ([-\d.eE]+))?\}')
mods_mode = False; curmod = {}
with open(p, encoding='utf-8', errors='replace') as f:
    for line in f:
        m = hdr.match(line)
        if m:
            flush(); typ = m.group(1); fid = m.group(2); buf = {}; mods_mode = False
            if 'stripped' in line: buf['stripped'] = True
            continue
        if typ is None: continue
        s = line.strip()
        if typ == '1':
            if s.startswith('m_Name:'): buf['m_Name'] = s[7:].strip()
            elif s.startswith('m_IsActive:'): buf['act'] = s.endswith('1')
        elif typ in ('4', '224'):
            if s.startswith('m_GameObject:'): buf['go'] = rx_go.search(s).group(1)
            elif s.startswith('m_Father:'): buf['father'] = rx_f.search(s).group(1)
            elif s.startswith('m_LocalPosition:'): buf['pos'] = [float(x) for x in rx_v.search(s).groups()[:3]]
            elif s.startswith('m_LocalRotation:'): buf['rot'] = [float(x) for x in rx_v.search(s).groups()]
            elif s.startswith('m_LocalScale:'): buf['scl'] = [float(x) for x in rx_v.search(s).groups()[:3]]
            elif s.startswith('m_PrefabInstance:'): buf['pi'] = re.search(r'fileID: (-?\d+)', s).group(1)
        elif typ == '1001':
            if s.startswith('m_TransformParent:'): buf['parent'] = re.search(r'fileID: (-?\d+)', s).group(1)
            elif s.startswith('- target:'): curmod = {}; buf.setdefault('mods', []).append(curmod)
            elif s.startswith('propertyPath:'): curmod['path'] = s[13:].strip()
            elif s.startswith('value:'): curmod['value'] = s[6:].strip()
            elif s.startswith('m_SourcePrefab:'):
                g = re.search(r'guid: ([0-9a-f]+)', s); buf['guid'] = g.group(1) if g else ''
        else:
            if s.startswith('m_GameObject:'):
                mm = rx_go.search(s)
                if mm: buf['m_GameObject'] = mm.group(1)
    flush()
# prefab instance names/pos
for k, b in pi.items():
    d = {}
    for md in b.get('mods', []):
        if 'path' in md and md['path'] in ('m_Name', 'm_LocalPosition.x', 'm_LocalPosition.y', 'm_LocalPosition.z',
            'm_LocalRotation.x','m_LocalRotation.y','m_LocalRotation.z','m_LocalRotation.w','m_LocalScale.x','m_LocalScale.y','m_LocalScale.z','m_IsActive'):
            d.setdefault(md['path'], md.get('value'))
    b['d'] = d
# Build nodes: transforms (non-stripped) + prefab instances as nodes
nodes = {}
for t, b in tr.items():
    if b.get('stripped'): continue
    nodes[t] = dict(name=go_name.get(b.get('go'), '?'), father=b.get('father', '0'), pos=b.get('pos', [0,0,0]), rot=b.get('rot', [0,0,0,1]), scl=b.get('scl', [1,1,1]), comps=go_comps.get(b.get('go'), []), kind='go', act=go_act.get(b.get('go'), True))
for k, b in pi.items():
    d = b['d']
    def g(n, df):
        try: return float(d.get(n, df))
        except: return df
    nodes['P' + k] = dict(name=d.get('m_Name', 'prefab:' + b.get('guid', '')[:8]), father=b.get('parent', '0'),
        pos=[g('m_LocalPosition.x',0), g('m_LocalPosition.y',0), g('m_LocalPosition.z',0)],
        rot=[g('m_LocalRotation.x',0), g('m_LocalRotation.y',0), g('m_LocalRotation.z',0), g('m_LocalRotation.w',1)],
        scl=[g('m_LocalScale.x',1), g('m_LocalScale.y',1), g('m_LocalScale.z',1)], comps=['prefab'], kind='prefab', guid=b.get('guid'), act=(d.get('m_IsActive','1')!='0'))
# stripped transforms of prefabs: map stripped transform id -> prefab node so children attach
strip2p = {t: 'P' + b['pi'] for t, b in tr.items() if b.get('stripped') and b.get('pi')}
for n in nodes.values():
    if n['father'] in strip2p: n['father'] = strip2p[n['father']]
def qmul(a, b):
    ax, ay, az, aw = a; bx, by, bz, bw = b
    return [aw*bx+ax*bw+ay*bz-az*by, aw*by-ax*bz+ay*bw+az*bx, aw*bz+ax*by-ay*bx+az*bw, aw*bw-ax*bx-ay*by-az*bz]
def qrot(q, v):
    x, y, z, w = q; vx, vy, vz = v
    tx = 2*(y*vz - z*vy); ty = 2*(z*vx - x*vz); tz = 2*(x*vy - y*vx)
    return [vx + w*tx + (y*tz - z*ty), vy + w*ty + (z*tx - x*tz), vz + w*tz + (x*ty - y*tx)]
sys.setrecursionlimit(100000)
W = {}
def world(k):
    if k in W: return W[k]
    n = nodes[k]; f = n['father']
    if f in nodes:
        fp, fr, fs = world(f)
        lp = [n['pos'][i]*fs[i] for i in range(3)]
        rp = qrot(fr, lp); wp = [fp[i]+rp[i] for i in range(3)]
        wr = qmul(fr, n['rot']); ws = [fs[i]*n['scl'][i] for i in range(3)]
    else:
        wp, wr, ws = n['pos'], n['rot'], n['scl']
    W[k] = (wp, wr, ws); return W[k]
kids = collections.defaultdict(list)
for k, n in nodes.items():
    kids[n['father'] if n['father'] in nodes else 'ROOT'].append(k)
res = []
for k, n in nodes.items():
    wp, wr, ws = world(k)
    yaw = math.degrees(math.atan2(2*(wr[3]*wr[1]+wr[0]*wr[2]), 1-2*(wr[1]**2+wr[0]**2)))
    res.append(dict(id=k, name=n['name'], father=n['father'] if n['father'] in nodes else None, pos=[round(x,2) for x in wp], yaw=round(yaw,1), comps=n['comps'], act=n.get('act',True), n_kids=len(kids.get(k, []))))
json.dump(res, open(out, 'w', encoding='utf-8'), ensure_ascii=False)
print('nodes', len(nodes), 'roots', len(kids['ROOT']))
