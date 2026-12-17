import sys, re
sys.argv=[sys.argv[0]]+sys.argv[1:]
from ler_cena import docs, go, nome, caminho, trgo, tr
alvo = sys.argv[1]
for g,b in go.items():
    if re.search(r"m_Name: "+alvo+r"\n", b+"\n"):
        print("GO", g, caminho(g)); print(b[:600])
        for c in re.findall(r"component: \{fileID: (-?\d+)\}", b):
            cls, cb = docs.get(c,(0,""))
            print("--- cls", cls, c); print(cb[:900])
