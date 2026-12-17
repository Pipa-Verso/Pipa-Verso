# Item 15: le a cena ReeloCity.unity (texto) e lista hierarquia/posicao mundial (so leitura).
import re, sys, pickle, os
import numpy as np
CENA = r"D:\Pipa Verse\Pipa-Verse\PipaVerse-Unity63\Assets\PipaVerse\Cenas\ReeloCity.unity"
CACHE = os.path.join(os.environ.get("TEMP","."), "item15_cena.pkl")
def parse():
    objs = {}; cur=None
    hdr = re.compile(r'^--- !u!(\d+) &(-?\d+)')
    with open(CENA, encoding='utf-8', errors='replace') as f:
        for line in f:
            m = hdr.match(line)
            if m:
                cur = {'t': int(m.group(1)), 'comps': [], 'children': []}; objs[int(m.group(2))] = cur; mode=None; continue
            if cur is None: continue
            s = line.strip()
            if s.startswith('m_Name:'): cur['name']=s[7:].strip()
            elif s.startswith('m_GameObject:'): cur['go']=int(re.search(r'fileID: (-?\d+)',s).group(1))
            elif s.startswith('m_Father:'): cur['father']=int(re.search(r'fileID: (-?\d+)',s).group(1))
            elif s.startswith('m_LocalPosition:'): cur['pos']=[float(x) for x in re.findall(r'[xyz]: (-?[\d.eE+-]+)',s)]
            elif s.startswith('m_LocalRotation:'): cur['rot']=[float(x) for x in re.findall(r'[xyzw]: (-?[\d.eE+-]+)',s)]
            elif s.startswith('m_LocalScale:'): cur['scl']=[float(x) for x in re.findall(r'[xyz]: (-?[\d.eE+-]+)',s)]
            elif s.startswith('- component:'): cur['comps'].append(int(re.search(r'fileID: (-?\d+)',s).group(1)))
            elif s.startswith('m_Mesh:'): cur['mesh']=s
            elif s.startswith('m_PrefabInstance:'): cur['pi']=int(re.search(r'fileID: (-?\d+)',s).group(1))
    return objs
if os.path.exists(CACHE) and os.path.getmtime(CACHE) > os.path.getmtime(CENA):
    objs = pickle.load(open(CACHE,'rb'))
else:
    objs = parse(); pickle.dump(objs, open(CACHE,'wb'))
tr = {i:o for i,o in objs.items() if o['t'] in (4,224) and 'go' in o}
go2tr = {o['go']:i for i,o in tr.items()}
def qm(q):
    x,y,z,w=q; return np.array([[1-2*(y*y+z*z),2*(x*y-z*w),2*(x*z+y*w)],[2*(x*y+z*w),1-2*(x*x+z*z),2*(y*z-x*w)],[2*(x*z-y*w),2*(y*z+x*w),1-2*(x*x+y*y)]])
memo={}
def world(t):
    if t in memo: return memo[t]
    o=tr[t]; M=np.eye(4)
    M[:3,:3]=qm(o.get('rot',[0,0,0,1]))*np.array(o.get('scl',[1,1,1])); M[:3,3]=o.get('pos',[0,0,0])
    f=o.get('father',0)
    if f and f in tr: M=world(f)@M
    memo[t]=M; return M
def name(t): return objs.get(tr[t]['go'],{}).get('name','?')
def path(t):
    p=[]
    while t and t in tr: p.append(name(t)); t=tr[t].get('father',0)
    return '/'.join(reversed(p))
