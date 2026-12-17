# Lê ReeloCity.unity do disco (sem Unity) e grava índice: id do GO, nome, ativo, pai, posição/rotação/escala mundo, componentes
import re, sys, json, math, pickle
P = r"D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63/Assets/PipaVerse/Cenas/ReeloCity.unity"
gos = {}; trs = {}; comp_go = {}; mf = {}; mr = {}
cur = None; kind = None; d = None
hdr = re.compile(r"^--- !u!(\d+) &(-?\d+)")
def flush():
    if d is None: return
    if kind == 1: gos[cid] = d
    elif kind in (4, 224): trs[cid] = d
    elif kind == 33: mf[cid] = d
    elif kind == 23: mr[cid] = d
    if 'go' in d: comp_go[cid] = (kind, d['go'])
with open(P, encoding='utf-8', errors='replace') as f:
    cid = None
    for line in f:
        m = hdr.match(line)
        if m:
            flush(); kind = int(m.group(1)); cid = m.group(2); d = {}; continue
        if d is None: continue
        s = line.strip()
        if s.startswith('m_GameObject:'): d['go'] = re.search(r'fileID: (-?\d+)', s).group(1)
        elif s.startswith('m_Name:'): d['name'] = s[7:].strip()
        elif s.startswith('m_IsActive:'): d['act'] = s.endswith('1')
        elif s.startswith('m_Father:'): d['pai'] = re.search(r'fileID: (-?\d+)', s).group(1)
        elif s.startswith('m_LocalPosition:'): d['p'] = [float(x) for x in re.findall(r'[xyz]: (-?[\d.eE+-]+)', s)]
        elif s.startswith('m_LocalRotation:'): d['r'] = [float(x) for x in re.findall(r'[xyzw]: (-?[\d.eE+-]+)', s)]
        elif s.startswith('m_LocalScale:'): d['s'] = [float(x) for x in re.findall(r'[xyz]: (-?[\d.eE+-]+)', s)]
        elif s.startswith('m_Mesh:'): d['mesh'] = s[7:].strip()
        elif s.startswith('m_CastShadows:'): d['cast'] = s.split(':')[1].strip()
        elif s.startswith('m_Enabled:'): d['en'] = s.endswith('1')
    flush()
pickle.dump((gos, trs, comp_go, mf, mr), open(sys.argv[1], 'wb'))
print(len(gos), len(trs), len(mf), len(mr))
