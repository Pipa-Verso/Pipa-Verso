import bpy, math
ETAPAS = []
exec(compile(open("D:/Pipa Verse/Pipa-Verse/tools/uniao/terreno_ruas.py", encoding="utf-8").read(), "terreno_ruas.py", "exec"))
exec(compile(open("D:/Pipa Verse/Pipa-Verse/tools/uniao/lago_floresta.py", encoding="utf-8").read(), "lago_floresta.py", "exec"))
exec(compile(open("D:/Pipa Verse/Pipa-Verse/tools/uniao/lago_v2.py", encoding="utf-8").read().split("def lago_v2")[0], "lago_v2_P", "exec"))
ws = []
for s in range(72):
    th = 2 * math.pi * s / 72; r = 0.9
    while r < 1.5 and altura_lago(*P(th, r)) < AGUA_Z: r += 0.002
    ws.append(r)
ws.sort(); print("linha d'agua dn: min %.3f mediana %.3f max %.3f" % (ws[0], ws[36], ws[-1]))
