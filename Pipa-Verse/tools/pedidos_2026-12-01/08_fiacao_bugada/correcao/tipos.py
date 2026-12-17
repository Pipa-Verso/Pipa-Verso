# L08 correção (02/12): só leitura — de que tipo são as malhas da cena (para decidir ramais pela malha, do disco)
import sys, os, collections
sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-12-01/02_postes_duplicados")
import base02 as B
A = "D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63/Assets"
gs = {g for (_, g) in B.mf.values() if g} | {p["guid"] for p in B.pis.values() if p["guid"]}
g2f = {}
for r, _, fs in os.walk(A):
    for a in fs:
        if a.endswith(".meta"):
            try:
                with open(os.path.join(r, a), encoding="utf-8", errors="replace") as f:
                    for ln in f:
                        if ln.startswith("guid:"):
                            g = ln.split()[1]
                            if g in gs: g2f[g] = os.path.join(r, a[:-5]).replace("\\", "/")
                            break
            except Exception: pass
import pickle; pickle.dump(g2f, open("g2f.pkl", "wb"))
c = collections.Counter(os.path.splitext(g2f.get(g, "?"))[1].lower() for (_, g) in B.mf.values())
print("MeshFilter por tipo:", c)
c2 = collections.Counter(os.path.splitext(g2f.get(p["guid"], "?"))[1].lower() for p in B.pis.values())
print("PrefabInstance por tipo:", c2)
