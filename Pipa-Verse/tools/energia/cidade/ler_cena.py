# [19/10/2026] Rede elétrica — lê ReeloCity.unity do disco (sem abrir o Unity) e exporta
# postes/fios/ramais/semáforos com posição de mundo -> cena_energia.json
import re, json, sys, math
CENA = r"D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63/Assets/PipaVerse/Cenas/ReeloCity.unity"
SAIDA = r"D:/Pipa Verse/Pipa-Verse/tools/energia/cidade/cena_energia.json"
docs = {}
cab = re.compile(r"^--- !u!(\d+) &(-?\d+)( stripped)?")
cur = None
with open(CENA, encoding="utf-8", errors="replace") as f:
    for ln in f:
        m = cab.match(ln)
        if m:
            cur = {"t": int(m.group(1)), "s": bool(m.group(3)), "l": []}; docs[m.group(2)] = cur; continue
        if cur is not None: cur["l"].append(ln)
def campo(d, nome):
    for ln in d["l"]:
        s = ln.strip()
        if s.startswith(nome + ":"): return s[len(nome)+1:].strip()
    return None
def vec(s):
    return {k: float(v) for k, v in re.findall(r"(\w+): (-?[\d.eE+-]+)", s)}
gos, trs = {}, {}
for i, d in docs.items():
    if d["t"] == 1 and not d["s"]:
        comps = [re.search(r"fileID: (-?\d+)", ln).group(1) for ln in d["l"] if "component: {fileID:" in ln]
        gos[i] = {"nome": campo(d, "m_Name"), "ativo": campo(d, "m_IsActive") == "1", "comps": comps}
    elif d["t"] == 4 and not d["s"]:
        p = vec(campo(d, "m_LocalPosition")); r = vec(campo(d, "m_LocalRotation")); sc = vec(campo(d, "m_LocalScale"))
        pai = re.search(r"fileID: (-?\d+)", campo(d, "m_Father")).group(1)
        go = re.search(r"fileID: (-?\d+)", campo(d, "m_GameObject")).group(1)
        trs[i] = {"p": p, "r": r, "s": sc, "pai": pai, "go": go}
def qmul(a, b):
    return {"w": a["w"]*b["w"]-a["x"]*b["x"]-a["y"]*b["y"]-a["z"]*b["z"],
            "x": a["w"]*b["x"]+a["x"]*b["w"]+a["y"]*b["z"]-a["z"]*b["y"],
            "y": a["w"]*b["y"]-a["x"]*b["z"]+a["y"]*b["w"]+a["z"]*b["x"],
            "z": a["w"]*b["z"]+a["x"]*b["y"]-a["y"]*b["x"]+a["z"]*b["w"]}
def qrot(q, v):
    u = (q["x"], q["y"], q["z"]); w = q["w"]
    c1 = (u[1]*v[2]-u[2]*v[1], u[2]*v[0]-u[0]*v[2], u[0]*v[1]-u[1]*v[0])
    t = tuple(2*c for c in c1)
    c2 = (u[1]*t[2]-u[2]*t[1], u[2]*t[0]-u[0]*t[2], u[0]*t[1]-u[1]*t[0])
    return tuple(v[k] + w*t[k] + c2[k] for k in range(3))
memo = {}
def mundo(ti):
    if ti in memo: return memo[ti]
    t = trs.get(ti)
    if t is None: return ((0,0,0), {"x":0,"y":0,"z":0,"w":1}, (1,1,1), [], True)
    pp, pr, ps, cam, at = mundo(t["pai"]) if t["pai"] != "0" else ((0,0,0), {"x":0,"y":0,"z":0,"w":1}, (1,1,1), [], True)
    lp = (t["p"]["x"]*ps[0], t["p"]["y"]*ps[1], t["p"]["z"]*ps[2])
    rp = qrot(pr, lp)
    g = gos.get(t["go"], {"nome": "?", "ativo": True})
    res = ((pp[0]+rp[0], pp[1]+rp[1], pp[2]+rp[2]), qmul(pr, t["r"]), (ps[0]*t["s"]["x"], ps[1]*t["s"]["y"], ps[2]*t["s"]["z"]), cam + [g["nome"]], at and g["ativo"])
    memo[ti] = res; return res
# malha de cada GO (MeshFilter) -> guid/fileID
mf = {}
for i, d in docs.items():
    if d["t"] == 33 and not d["s"]:
        go = re.search(r"fileID: (-?\d+)", campo(d, "m_GameObject")).group(1)
        m = re.search(r"fileID: (-?\d+)(?:, guid: (\w+))?", campo(d, "m_Mesh"))
        mf[go] = [m.group(1), m.group(2)]
alvo = re.compile(r"poste|fio|ramal|trafo|energia|fiacao|semaf|lumin|cruz", re.I)
out = []
for ti, t in trs.items():
    g = gos.get(t["go"])
    if not g or not g["nome"] or not alvo.search(g["nome"]) or re.search(r"poster|meio_fio|bandeirola", g["nome"], re.I): continue
    p, r, s, cam, at = mundo(ti)
    out.append({"nome": g["nome"], "caminho": "/".join(cam[:-1][-4:]), "x": round(p[0],2), "y": round(p[1],2), "z": round(p[2],2),
                "ativo": at, "malha": mf.get(t["go"]), "rot": [round(r[k],4) for k in "xyzw"], "esc": [round(v,3) for v in s]})
json.dump(out, open(SAIDA, "w", encoding="utf-8"), ensure_ascii=False, indent=0)
print(len(docs), "docs", len(out), "objetos de energia")
from collections import Counter
c = Counter((re.sub(r"[\d_.]+$", "", o["nome"]), o["caminho"].split("/")[0] if o["caminho"] else "-", o["ativo"]) for o in out)
for k, v in c.most_common(60): print(v, k)
