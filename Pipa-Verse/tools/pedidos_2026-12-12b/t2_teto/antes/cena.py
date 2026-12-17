import re, sys, json, pickle
p = sys.argv[1]
objs = {}  # fileID -> (type, dict of fields raw)
cur = None; typ = None; buf = []
docs = {}
hdr = re.compile(r'^--- !u!(\d+) &(-?\d+)')
with open(p, encoding='utf-8', errors='replace') as f:
    for line in f:
        m = hdr.match(line)
        if m:
            if cur is not None: docs[cur] = (typ, buf)
            typ = int(m.group(1)); cur = m.group(2); buf = []
        else:
            if typ in (1, 4, 33, 23, 64, 1001): buf.append(line)
    if cur is not None: docs[cur] = (typ, buf)
go = {}; tr = {}; mf = {}; mr = {}; mc = {}
for fid, (t, b) in docs.items():
    s = ''.join(b)
    if t == 1:
        n = re.search(r'm_Name: (.*)', s); comps = re.findall(r'component: \{fileID: (-?\d+)\}', s)
        act = re.search(r'm_IsActive: (\d)', s)
        go[fid] = dict(name=n.group(1).strip() if n else '', comps=comps, active=act.group(1) if act else '1')
    elif t == 4:
        g = re.search(r'm_GameObject: \{fileID: (-?\d+)\}', s)
        lp = re.search(r'm_LocalPosition: \{x: ([^,]+), y: ([^,]+), z: ([^}]+)\}', s)
        lr = re.search(r'm_LocalRotation: \{x: ([^,]+), y: ([^,]+), z: ([^,]+), w: ([^}]+)\}', s)
        ls = re.search(r'm_LocalScale: \{x: ([^,]+), y: ([^,]+), z: ([^}]+)\}', s)
        fa = re.search(r'm_Father: \{fileID: (-?\d+)\}', s)
        tr[fid] = dict(go=g.group(1) if g else None, p=[float(v) for v in lp.groups()] if lp else [0,0,0],
                       r=[float(v) for v in lr.groups()] if lr else [0,0,0,1], s=[float(v) for v in ls.groups()] if ls else [1,1,1],
                       fa=fa.group(1) if fa else '0')
    elif t == 33:
        g = re.search(r'm_GameObject: \{fileID: (-?\d+)\}', s); m = re.search(r'm_Mesh: \{fileID: (-?\d+)(?:, guid: (\w+))?', s)
        mf[g.group(1)] = (m.group(1), m.group(2)) if m else None
    elif t == 23:
        g = re.search(r"m_GameObject: \{fileID: (-?\d+)\}", s)
        if not g: continue
        mats = re.findall(r'- \{fileID: (-?\d+), guid: (\w+)', s)
        en = re.search(r'm_Enabled: (\d)', s)
        mr[g.group(1)] = dict(mats=mats, en=en.group(1) if en else '1')
    elif t == 64:
        g = re.search(r'm_GameObject: \{fileID: (-?\d+)\}', s); m = re.search(r'm_Mesh: \{fileID: (-?\d+)(?:, guid: (\w+))?', s)
        en = re.search(r'm_Enabled: (\d)', s)
        mc[g.group(1)] = dict(mesh=(m.group(1), m.group(2)) if m else None, en=en.group(1) if en else '1')
pickle.dump(dict(go=go, tr=tr, mf=mf, mr=mr, mc=mc), open(sys.argv[2], 'wb'))
print(len(go), len(tr), len(mf), len(mr), len(mc))
