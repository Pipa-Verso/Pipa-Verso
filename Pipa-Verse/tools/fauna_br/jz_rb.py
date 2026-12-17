CAB_D = globals().get("CAB_D", (-30, -8, 0))
exec(open(r"D:\Pipa Verse\Pipa-Verse\tools\fauna_br\jg_deitar.py", encoding="utf-8").read())
PRM.update(SD=0.2723, HD=0.19, EH=0.0747, JZ=0.0618)
res = []
for rb in range(-40, 41, 8):
    PRM["RB"] = rb; pose(1, 1, (1, 1), (0, 0), CAB_DEIT, 0, 1); res.append((rb, round(malha_min(RABO) * 1000)))
print("rabo: RB → mín (mm)", res)
