# Item 8 — SÓ LEITURA. Mostra a hierarquia de um poste RE numa cena de setor da build (filhos, renderizadores, LODGroups, malhas).
import re, sys, glob, os
SC = r"D:/Pipa Verse/PipaVerse-Web/Assets/WebGerado/Setores/Cenas"
alvo = sys.argv[1] if len(sys.argv) > 1 else "Poste_RE_0380"
for f in sorted(glob.glob(os.path.join(SC, "Perto_*.unity"))):
    t = open(f, encoding="utf-8", errors="replace").read()
    if f"m_Name: {alvo}\n" not in t: continue
    docs = {}
    for d in t.split("\n--- "):
        m = re.match(r"!u!(\d+) &(-?\d+)", d)
        if m: docs[m.group(2)] = (m.group(1), d)
    go_name = {i: re.search(r"m_Name: (.*)", d).group(1) for i, (c, d) in docs.items() if c == "1"}
    comp_go = {}
    for i, (c, d) in docs.items():
        g = re.search(r"m_GameObject: \{fileID: (-?\d+)", d)
        if g: comp_go[i] = (c, g.group(1))
    tr_of = {g: i for i, (c, g) in comp_go.items() if c == "4"}
    root = [i for i, n in go_name.items() if n == alvo][0]
    def filhos(goid):
        d = docs[tr_of[goid]][1]
        return [comp_go[x][1] for x in re.findall(r"- \{fileID: (-?\d+)\}", d.split("m_Children:")[1].split("m_Father")[0]) if x in comp_go]
    def comps(goid):
        return [(c, i) for i, (c, g) in comp_go.items() if g == goid]
    def show(goid, ind=0):
        cs = comps(goid); desc = []
        for c, i in cs:
            d = docs[i][1]
            if c == "23":
                mats = re.findall(r"guid: ([0-9a-f]+)", d.split("m_Materials:")[1].split("m_StaticBatchInfo")[0]) if "m_Materials:" in d else []
                desc.append(f"MeshRenderer&{i} en={re.search(r'm_Enabled: (\d)', d).group(1)}")
            elif c == "33": desc.append("MeshFilter " + (re.search(r"m_Mesh: (\{[^}]*\})", d).group(1)))
            elif c == "205": desc.append("LODGroup size=" + re.search(r"m_Size: ([\d.]+)", d).group(1) + " h=" + str(re.findall(r"screenRelativeHeight: ([\d.]+)", d)) + " rends=" + str(re.findall(r"renderer: \{fileID: (-?\d+)\}", d)))
            elif c == "4":
                desc.append("pos " + re.search(r"m_LocalPosition: (\{[^}]*\})", d).group(1) + " esc " + re.search(r"m_LocalScale: (\{[^}]*\})", d).group(1))
            elif c not in ("4",): desc.append(f"comp {c}")
        print("  " * ind + go_name[goid] + " | " + " ; ".join(desc))
        for ch in filhos(goid): show(ch, ind + 1)
    print("cena", os.path.basename(f)); show(root); break
