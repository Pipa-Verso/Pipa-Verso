# Lista os colisores de uma cena YAML do Unity (tipo, camada, objeto, malha/tamanho).
import re, sys
def f(rx, b):
    m = re.search(rx, b); return m.group(1) if m else ""
txt = open(sys.argv[1], encoding="utf-8", errors="replace").read()
docs = {m.group(2): (int(m.group(1)), m.group(3)) for m in re.finditer(r"--- !u!(\d+) &(-?\d+)[^\n]*\n(.*?)(?=\n--- !u!|\Z)", txt, re.S)}
gon = {k: f(r"m_Name: ([^\n]*)", b) for k, (c, b) in docs.items() if c == 1}
gol = {k: f(r"m_Layer: ([^\n]*)", b) for k, (c, b) in docs.items() if c == 1}
for k, (c, b) in docs.items():
    if c in (64, 65, 136, 135):
        g = f(r"m_GameObject: \{fileID: (-?\d+)", b)
        print(c, "layer", gol.get(g), gon.get(g, "(prefab " + g + ")"), f(r"m_Mesh: ([^\n]*)", b) or f(r"m_Size: ([^\n]*)", b) or f(r"m_Radius: ([^\n]*)", b), "en", f(r"m_Enabled: ([^\n]*)", b))
