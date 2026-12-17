# T31 (22/11): lê as cenas Perto_* do disco e lista, para todo objeto de poste (nome ou pai com "oste"), os renderizadores e anomalias.
import re, glob, os, collections, json, sys
D = r"D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63/Assets/PipaVerse/Gerado/Cidade/Setores"
ASSETS = r"D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63/Assets"
guids = {}
def guid_path(g):
    return guids.get(g)
cab = re.compile(r"^--- !u!(\d+) &(-?\d+)( stripped)?", re.M)
res = collections.Counter(); exemplos = collections.defaultdict(list)
for f in [r"D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63/Assets/PipaVerse/Cenas/ReeloCity.unity"]:
    txt = open(f, encoding="utf-8", errors="replace").read()
    parts = cab.split(txt)
    # parts: [pre, t, id, stripped, body, t, id, ...]
    gos = {}; comps = collections.defaultdict(list); tr = {}
    for k in range(1, len(parts), 4):
        t, i, body = parts[k], parts[k+1], parts[k+3]
        if t == "1":
            m = re.search(r"m_Name: (.*)", body); gos[i] = m.group(1).strip() if m else ""
        else:
            g = re.search(r"m_GameObject: \{fileID: (-?\d+)\}", body)
            if g: comps[g.group(1)].append((t, body, i))
            if t == "4" and g:
                p = re.search(r"m_Father: \{fileID: (-?\d+)\}", body); tr[g.group(1)] = (i, p.group(1) if p else "0")
    tr2go = {v[0]: k for k, v in tr.items()}
    def caminho(go):
        n = [gos.get(go, "?")]; cur = go
        for _ in range(12):
            pai = tr.get(cur, (None, "0"))[1]
            if pai == "0" or pai not in tr2go: break
            cur = tr2go[pai]; n.append(gos.get(cur, "?"))
        return "/".join(reversed(n))
    for go, nome in gos.items():
        c = caminho(go)
        if "oste" not in c: continue
        tipos = [x[0] for x in comps[go]]
        for t, body, _ in comps[go]:
            if t == "23":
                en = re.search(r"m_Enabled: (\d)", body).group(1)
                cs = re.search(r"m_CastShadows: (\d)", body).group(1)
                mats = re.findall(r"- \{fileID: (-?\d+)(?:, guid: (\w+))?", body.split("m_Materials:")[1].split("m_Static")[0]) if "m_Materials:" in body else []
                mf = [b for tt, b, _ in comps[go] if tt == "33"]
                mesh = re.search(r"m_Mesh: \{fileID: (-?\d+)(?:, guid: (\w+))?", mf[0]).groups() if mf else None
                prob = []
                if en != "1": prob.append("render_desligado")
                if cs == "3": prob.append("so_sombra")
                if not mats or any(m[0] == "0" for m in mats): prob.append("sem_material")
                if mesh is None or mesh[0] == "0": prob.append("sem_malha")
                lay = re.search(r"m_Layer: (\d+)", [b for tt,b,_ in [("1",None,None)] if b] and "" or "")
                key = ",".join(prob) or "ok"
                res[key] += 1
                if prob and len(exemplos[key]) < 30: exemplos[key].append(os.path.basename(f) + " :: " + c)
print(res)
for k, v in exemplos.items(): print(k); [print("   ", x) for x in v]
