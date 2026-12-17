import pickle, re, glob, collections, os
d = pickle.load(open(r"D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-11-23/p05_postes_fios/setores_rede.pkl", "rb"))
rx = re.compile(r"^(Fios_|Ramal_)")
objs = [o for o in d if o["cena"].startswith("Perto") and o["raiz_fio"] and rx.match(o["raiz_fio"]) and o["malha"]]
gs = {o["malha"][1] for o in objs}
U = "D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63/Assets/"; g2f = {}
for m in glob.glob(U + "**/*.meta", recursive=True):
    try:
        with open(m, encoding="utf-8", errors="replace") as f:
            for l in f:
                if l.startswith("guid:"):
                    if l.split()[1] in gs: g2f[l.split()[1]] = m[:-5].replace("\\", "/")
                    break
    except Exception: pass
pickle.dump(g2f, open("g2f.pkl", "wb"))
c = collections.Counter(os.path.splitext(g2f.get(o["malha"][1], "?"))[1] for o in objs); print(len(objs), c, len(gs), len(g2f))
