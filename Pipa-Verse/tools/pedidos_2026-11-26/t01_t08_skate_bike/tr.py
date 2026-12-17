import sys, re
from ler_cena import docs, go, nome, caminho, trgo, tr
for alvo in sys.argv[1:]:
    for g,b in go.items():
        if re.search(r"m_Name: "+alvo+r"\n", b+"\n"):
            t = trgo.get(g); print("==", caminho(g))
            while t and t != "0":
                tb = docs[t][1]
                print("   ", nome(tr[t][0]), re.search(r"m_LocalPosition: ([^\n]*)", tb).group(1), re.search(r"m_LocalRotation: ([^\n]*)", tb).group(1), re.search(r"m_LocalScale: ([^\n]*)", tb).group(1))
                t = tr[t][1]
            for c in re.findall(r"component: \{fileID: (-?\d+)\}", b):
                cls, cb = docs.get(c,(0,""))
                m = re.search(r"m_Mesh: ([^\n]*)", cb)
                if m: print("    cls", cls, m.group(1))
