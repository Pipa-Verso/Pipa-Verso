# t21 (12/11/2026): lê ReeloCity.unity do DISCO (só leitura) e lista renderers com materiais de asfalto/rua
import re, sys, os, glob, json
A = "D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63/Assets"
CENA = A + "/PipaVerse/Cenas/ReeloCity.unity"
pat = re.compile(sys.argv[1] if len(sys.argv) > 1 else r"asfalt|asphalt|Rua_", re.I)
guid2mat = {}
for m in glob.glob(A + "/**/*.mat", recursive=True):
    if not pat.search(os.path.basename(m)): continue
    try:
        g = re.search(r"guid: (\w+)", open(m + ".meta", encoding="utf-8").read()).group(1); guid2mat[g] = m.replace(A + "/", "")
    except Exception: pass
docs = {}; cur = None; buf = []
with open(CENA, encoding="utf-8", errors="replace") as f:
    for line in f:
        if line.startswith("--- !u!"):
            if cur: docs[cur[1]] = (cur[0], "".join(buf))
            mm = re.match(r"--- !u!(\d+) &(-?\d+)", line); cur = (int(mm.group(1)), mm.group(2)); buf = []
        else: buf.append(line)
    if cur: docs[cur[1]] = (cur[0], "".join(buf))
name = {}; tr_of_go = {}; parent = {}; lpos = {}
for fid, (t, s) in docs.items():
    if t == 1:
        m = re.search(r"m_Name: (.*)", s); name[fid] = m.group(1).strip() if m else "?"
    elif t == 4:
        g = re.search(r"m_GameObject: \{fileID: (-?\d+)", s); p = re.search(r"m_Father: \{fileID: (-?\d+)", s)
        lp = re.search(r"m_LocalPosition: \{x: ([^,]+), y: ([^,]+), z: ([^}]+)\}", s)
        if g: tr_of_go[g.group(1)] = fid
        parent[fid] = p.group(1) if p else "0"; lpos[fid] = tuple(float(x) for x in lp.groups()) if lp else (0, 0, 0)
go_of_tr = {v: k for k, v in tr_of_go.items()}
def caminho(tr):
    s = []; n = 0
    while tr and tr != "0" and n < 40:
        s.append(name.get(go_of_tr.get(tr, ""), "?")); tr = parent.get(tr, "0"); n += 1
    return "/".join(reversed(s))
out = []
for fid, (t, s) in docs.items():
    if t != 23: continue
    gs = re.findall(r"- \{fileID: \d+, guid: (\w+)", s.split("m_Materials:")[1].split("m_")[0]) if "m_Materials:" in s else []
    hit = [guid2mat[g] for g in gs if g in guid2mat]
    if not hit: continue
    g = re.search(r"m_GameObject: \{fileID: (-?\d+)", s).group(1)
    en = re.search(r"m_Enabled: (\d)", s).group(1)
    tr = tr_of_go.get(g)
    out.append((caminho(tr), lpos.get(tr), en, [os.path.basename(h) for h in hit], g))
for o in sorted(out): print(o)
print("total", len(out), file=sys.stderr)
