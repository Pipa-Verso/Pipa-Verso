from base02 import *
import collections, glob
RE = U + "Assets/PipaVerse/Cenario/RedeEletrica/"
g2f = {}
for f in glob.glob(U + "Assets/**/*.meta", recursive=True):
    pass
for n in ["RE_Postes.glb","RE_Fiacao.glb","RE_Ramais.glb","RE_Linha_Transmissao.glb","RE_Subestacao.glb","RE_Tenis.glb","RE_Rabiolas.glb"]:
    g2f[guid_de(RE+n)] = n
print("prefab inst RedeEletrica:")
for k,pi in pis.items():
    if pi["guid"] in g2f:
        print(" ", g2f[pi["guid"]], "pai:", caminho(pi["pai"]), "mods", len(pi["mods"]), "removidos", len(pi["removidos"]))
# caminhos agregados com poste/fio
c = collections.Counter(); ex = {}
rx = re.compile(r"poste|fio|ramal|cabo|lumin|cruzeta|trafo", re.I)
for ti in list(trs):
    n = nome_go(ti)
    if rx.search(n):
        p = caminho(pai(ti)); k = (p, re.sub(r"\d+", "#", n)); c[k] += 1; ex.setdefault(k, n)
for (p, n), v in sorted(c.items(), key=lambda x: x[0]): print(f"{v:5d}  {p} / {n}   ex {ex[(p,n)]}")
