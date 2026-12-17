# t14 rodada2: lê do disco (texto) os bandos de FaunaCidade/Passaros da ReeloCity.unity: nome, posição e campos do NVBoids.
import re, sys
S = r"D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63/Assets/PipaVerse/Cenas/ReeloCity.unity"
ids = sys.argv[1:]
txt = open(S, encoding="utf-8", errors="replace").read()
blocos = {}
for m in re.finditer(r"^--- !u!(\d+) &(\d+)[^\n]*\n(.*?)(?=^--- !u!)", txt, re.S | re.M):
    blocos[m.group(2)] = (m.group(1), m.group(3))
for tid in ids:
    tipo, b = blocos[tid]
    go = re.search(r"m_GameObject: \{fileID: (\d+)\}", b).group(1)
    pos = re.search(r"m_LocalPosition: (\{[^}]*\})", b).group(1)
    gb = blocos[go][1]
    nome = re.search(r"m_Name: (.*)", gb).group(1)
    comps = re.findall(r"component: \{fileID: (\d+)\}", gb)
    print(f"== {nome} pos={pos} ativo={re.search(r'm_IsActive: (\d)', gb).group(1)}")
    for c in comps:
        t, cb = blocos[c]
        if t == "114":
            linhas = [l.strip() for l in cb.splitlines() if re.match(r"\s+\w+: [-\d.{]", l) and not l.strip().startswith(("m_Object", "m_Corr", "m_Prefab", "m_GameObject", "m_EditorHide", "m_EditorClass"))]
            print("   ", " | ".join(linhas)[:900])
