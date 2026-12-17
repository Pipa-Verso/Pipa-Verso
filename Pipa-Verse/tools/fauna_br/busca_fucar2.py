import bpy, itertools
src = open(r"D:\Pipa Verse\Pipa-Verse\tools\fauna_br\fucar_quati.py", encoding="utf-8").read()
exec(src.split("lo, hi = 0.0, 1.0")[0])
OBJ_D = "Quati"
exec(open(r"D:\Pipa Verse\Pipa-Verse\tools\fauna_br\distorcao.py", encoding="utf-8").read().replace('if __name__ == "__fila__"', 'if False'))
arm.animation_data.action = None; res = []
for l_, t_, n_, h_ in itertools.product((0, 4), (0, 4, 8), (-50, -60, -70, -80), (-80, -95, -110)):
    PRM.update(l=l_, t=t_, n=n_, h=h_); pose(1.0, 1.0); bz = boca_z()
    d1 = distorcao(("escapula", "braco", "antebraco", "mao", "dedosf")); d2 = distorcao(("pescoco", "cabeca"))
    c = d1["esmagadas<0.6"] + d1["esticadas>1.5"] + d2["esmagadas<0.6"] + d2["esticadas>1.5"]
    res.append((round(bz * 1000), c, l_, t_, n_, h_, f"frente {d1['esmagadas<0.6']}/{d1['esticadas>1.5']} cabeça {d2['esmagadas<0.6']}/{d2['esticadas>1.5']}"))
for lim in (20, 35, 50):
    ok = sorted([r for r in res if r[0] <= lim], key=lambda r: r[1])[:2]
    for r in ok: print(f"focinho ≤{lim} mm: focinho %d mm | ruins %d | lombar %d tórax %d pescoço %d cabeça %d | %s" % r)
