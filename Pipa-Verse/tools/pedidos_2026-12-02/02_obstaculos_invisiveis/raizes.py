# Raízes desligadas (objeto com m_IsActive 0 cujo pai está ligado) que contêm colisor ligado (não-gatilho) na subárvore.
# Uso: python raizes.py indice.pkl saida.tsv
import sys, collections
sys.path.insert(0, "D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-12-01/10_colisao_fantasma/scripts")
import base
base.carregar(sys.argv[1]); from base import *
def raiz_desligada(tid):
    r = None
    while tid and tid != "0" and tid in TR:
        t = TR[tid]
        if t["stripped"]: break
        g = GO.get(t["go"])
        if g and g["ativo"] == "0": r = tid
        tid = t["pai"]
    return r
R = collections.defaultdict(list)
for c in COL:
    if c["en"] != "1" or c["trig"] == "1": continue
    tid = GO2TR.get(c["go"])
    if not tid: continue
    r = raiz_desligada(tid)
    if r: R[r].append(c)
with open(sys.argv[2], "w", encoding="utf-8") as h:
    for r, cs in sorted(R.items(), key=lambda a: caminho(a[0])):
        p = mundo(r)[0]
        h.write("%s\t%s\t%d\tx %.1f z %.1f\n" % (TR[r]["go"], caminho(r), len(cs), p[0], p[2]))
print(len(R), "raízes,", sum(len(v) for v in R.values()), "colisores")
