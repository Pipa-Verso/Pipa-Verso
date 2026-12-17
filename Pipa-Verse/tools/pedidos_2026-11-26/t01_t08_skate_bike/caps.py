import re, collections
from ler_cena import docs, go, caminho
c = collections.Counter()
for fid,(cls,b) in docs.items():
    if cls != 136: continue
    g = re.search(r"m_GameObject: \{fileID: (-?\d+)", b).group(1); p = caminho(g)
    if "Bairro_Parque" not in p: continue
    r = re.search(r"m_Radius: ([^\n]*)", b).group(1); h = re.search(r"m_Height: ([^\n]*)", b).group(1); ce = re.search(r"m_Center: ([^\n]*)", b).group(1)
    c[(p.split("/")[-1].rsplit("_",1)[0], r, h, ce)] += 1
for k,v in c.most_common(10): print(v, k)
