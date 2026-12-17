# t23: para cada material suspeito (varredura_antes.txt) conta referências na cena ReeloCity.unity e nos prefabs do Cenario.
import re, io, os, sys, glob
A = r"D:\Pipa Verse\Pipa-Verse\PipaVerse-Unity63\Assets"
linhas = [l.rstrip("\n").split("\t") for l in io.open(sys.argv[1], encoding="utf-8") if "\t" in l]
g2 = {}
for l in linhas:
    p = os.path.join(A, l[-1].replace("/", os.sep)) + ".meta"
    g = re.search(r"guid: ([0-9a-f]{32})", io.open(p, encoding="utf-8").read()).group(1); g2[g] = l
cnt = {g: 0 for g in g2}; pf = {g: 0 for g in g2}
pat = re.compile(r"guid: ([0-9a-f]{32})")
with io.open(os.path.join(A, r"PipaVerse\Cenas\ReeloCity.unity"), encoding="utf-8", errors="replace") as f:
    for ln in f:
        if "guid:" in ln:
            for g in pat.findall(ln):
                if g in cnt: cnt[g] += 1
for p in glob.glob(os.path.join(A, "PipaVerse", "**", "*.prefab"), recursive=True):
    t = io.open(p, encoding="utf-8", errors="replace").read()
    for g in set(pat.findall(t)):
        if g in pf: pf[g] += 1
for g, l in sorted(g2.items(), key=lambda x: x[1][-1]):
    print("cena=%d\tprefab=%d\t%s" % (cnt[g], pf[g], "\t".join(l)))
