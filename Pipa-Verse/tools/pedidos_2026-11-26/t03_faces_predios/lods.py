# renderer fileID -> (LODGroup fileID, índice do LOD) a partir da cena (só leitura)
import re, pickle, os
import cena
CACHE = os.path.join(os.path.dirname(os.path.abspath(__file__)), "lods_cache.pkl")
def ler():
    if os.path.exists(CACHE) and os.path.getmtime(CACHE) > os.path.getmtime(cena.CENA): return pickle.load(open(CACHE, "rb"))
    txt = open(cena.CENA, encoding="utf-8", errors="replace").read()
    out = {}; grupos = {}
    for m in re.finditer(r"^--- !u!205 &(-?\d+)\nLODGroup:\n(.*?)(?=^--- )", txt, re.M | re.S):
        lg = int(m.group(1)); corpo = m.group(2)
        go = int(re.search(r"m_GameObject: \{fileID: (-?\d+)", corpo).group(1))
        on = re.search(r"m_Enabled: (\d)", corpo).group(1) == "1"
        partes = corpo.split("- screenRelativeHeight:")[1:]
        grupos[lg] = dict(go=go, on=on, n=len(partes))
        for k, p in enumerate(partes):
            for r in re.findall(r"renderer: \{fileID: (-?\d+)", p): out.setdefault(int(r), []).append((lg, k))
    pickle.dump((out, grupos), open(CACHE, "wb")); return out, grupos
if __name__ == "__main__":
    o, g = ler(); print(len(o), len(g))
