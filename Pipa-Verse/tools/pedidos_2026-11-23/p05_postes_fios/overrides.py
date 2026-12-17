# P05: extrai da cena (texto YAML) os overrides dos prefabs RE_Postes/RE_Fiacao/RE_Ramais (posição, rotação, malha, removidos, ativo).
import re, sys, json
G = {"fabb3ce22bb2b2c4486eca92b9183280": "Fiacao", "964882309920d024488b00dddc25ffc4": "Postes", "015be1aed4f3ae246ad82f2ca8bdf0b1": "Ramais"}
def extrair(texto):
    out = {}
    for bloco in re.split(r"\n(?=--- !u!)", texto):
        if not bloco.startswith("--- !u!1001 "): continue
        m = re.search(r"m_SourcePrefab: \{fileID: -?\d+, guid: (\w+)", bloco)
        if not m or m.group(1) not in G: continue
        nome = G[m.group(1)]; d = {"pos": {}, "rot": {}, "mesh": {}, "ativo": {}, "outros": {}, "removidos": []}
        for t, g, pp, val, ref in re.findall(r"- target: \{fileID: (-?\d+), guid: (\w+), type: \d+\}\n\s+propertyPath: (.*)\n\s+value: (.*)\n\s+objectReference: (.*)", bloco):
            if pp.startswith("m_LocalPosition."): d["pos"].setdefault(t, {})[pp[-1]] = float(val)
            elif pp.startswith("m_LocalRotation."): d["rot"].setdefault(t, {})[pp[-1]] = float(val)
            elif pp == "m_Mesh": d["mesh"][t] = ref.strip()
            elif pp == "m_IsActive": d["ativo"][t] = val.strip()
            elif pp in ("m_StaticEditorFlags", "'m_Materials.Array.data[0]'", "m_LocalEulerAnglesHint.x", "m_LocalEulerAnglesHint.y", "m_LocalEulerAnglesHint.z"): pass
            else: d["outros"].setdefault(pp, 0); d["outros"][pp] += 1
        rm = re.search(r"m_RemovedGameObjects:\n((?:\s+- \{.*\}\n)*)", bloco + "\n")
        if rm: d["removidos"] = re.findall(r"fileID: (-?\d+)", rm.group(1))
        out[nome] = d
    return out
if __name__ == "__main__":
    tx = open(sys.argv[1], encoding="utf-8", errors="replace").read()
    o = extrair(tx); json.dump(o, open(sys.argv[2], "w"), indent=0)
    for k, d in o.items(): print(k, "pos", len(d["pos"]), "rot", len(d["rot"]), "mesh", len(d["mesh"]), "ativo", len(d["ativo"]), "removidos", len(d["removidos"]), "outros", d["outros"])
