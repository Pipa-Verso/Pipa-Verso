import re
from base02 import *
for ti in trs:
    n = nome_go(ti)
    if re.search(r"(?i)quadra|basquet|cesta|tabela", n):
        c = caminho(ti)
        if c.count("/")>4: continue
        W = mundo(ti); print(f"{W[0,3]:8.1f} {W[2,3]:8.1f}  {c}  ativo={ativo(ti)}")
