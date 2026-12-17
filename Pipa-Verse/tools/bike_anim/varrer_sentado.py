import bpy, itertools
src = open(r"D:\Pipa Verse\Pipa-Verse\tools\bike_anim\pedalar_sentado_bmx.py", encoding="utf-8").read()
cab = src[:src.index("# contato da sola: para cada quadro")]
cab = cab[:cab.index("# ---- peças da BMX azul para ver")] if "# ---- peças da BMX azul para ver" in cab else cab
res = []
for y, inc, d in itertools.product((0.08, 0.14, 0.20), (45, 55, 65), (0.06, 0.08, 0.10)):
    z = 0.686 + 0.085 + d
    tr = (inc * 0.40, inc * 0.33, inc * 0.27)
    gg = {"__name__": "__var__", "bpy": bpy, "QUADRIL_G": (0.0, y, z), "INCL_TRONCO_G": tr}
    exec(compile(cab, "sentado_var", "exec"), gg)
    pior_t, min_j, erro_m = 0, 999, 0
    for fr in (0, 6, 12, 18, 24, 30):
        th, info, erros = gg["pose"](fr)
        for l in ("Left", "Right"):
            pior_t = min(pior_t, info[l][1]); min_j = min(min_j, info[l][2])
        erro_m = max(erro_m, erros["Left"], erros["Right"])
    res.append((y, inc, d, pior_t, min_j, round(erro_m * 100, 1)))
res.sort(key=lambda r: (r[3] < -18, r[5] > 0.3, -r[4]))
print("quadril_y inclinação sobe_selim | pior tornozelo | menor joelho | erro mão (cm)")
for r in res: print(r)
