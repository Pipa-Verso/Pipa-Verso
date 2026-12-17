# Lê a cena (YAML) fora do Unity e lista os colisores sob um objeto (nome, camada, tipo, malha, posição).
import re, sys, pickle, os
CENA = r"D:\Pipa Verse\Pipa-Verse\PipaVerse-Unity63\Assets\PipaVerse\Cenas\ReeloCity.unity"
CACHE = os.path.join(os.environ.get("TEMP", "."), "t01_cena.pkl")
def carregar():
    if os.path.exists(CACHE) and os.path.getmtime(CACHE) > os.path.getmtime(CENA):
        return pickle.load(open(CACHE, "rb"))
    txt = open(CENA, "r", encoding="utf-8", errors="replace").read()
    docs = {}
    for m in re.finditer(r"--- !u!(\d+) &(-?\d+)[^\n]*\n(.*?)(?=\n--- !u!|\Z)", txt, re.S):
        docs[m.group(2)] = (int(m.group(1)), m.group(3))
    pickle.dump(docs, open(CACHE, "wb"))
    return docs
docs = carregar()
def campo(b, k):
    m = re.search(r"\n\s*" + k + r": ([^\n]*)", "\n" + b); return m.group(1).strip() if m else None
go = {}; tr = {}; trgo = {}
for fid, (cls, b) in docs.items():
    if cls == 1: go[fid] = b
    elif cls in (4, 224):
        g = re.search(r"m_GameObject: \{fileID: (-?\d+)", b); p = re.search(r"m_Father: \{fileID: (-?\d+)", b)
        tr[fid] = (g.group(1) if g else None, p.group(1) if p else "0"); 
        if g: trgo[g.group(1)] = fid
def nome(g): return campo(go.get(g, ""), "m_Name")
def caminho(g):
    s = []; t = trgo.get(g)
    while t and t != "0" and t in tr:
        s.append(nome(tr[t][0]) or "?"); t = tr[t][1]
    return "/".join(reversed(s))
if __name__ == "__main__":
    filtro = sys.argv[1] if len(sys.argv) > 1 else "grama"
    for fid, (cls, b) in docs.items():
        if cls not in (64, 65, 135, 136, 154): continue
        g = re.search(r"m_GameObject: \{fileID: (-?\d+)", b); g = g.group(1) if g else None
        c = caminho(g)
        if not re.search(filtro, c, re.I): continue
        tipo = {64: "Mesh", 65: "Box", 135: "Sphere", 136: "Capsule", 154: "Terrain"}[cls]
        print(tipo, "en=" + str(campo(b, "m_Enabled")), "layer=" + str(campo(go.get(g, ""), "m_Layer")), "trig=" + str(campo(b, "m_IsTrigger")), "mesh=" + str(campo(b, "m_Mesh")), "|", c)
