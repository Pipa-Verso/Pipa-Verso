import bpy, time, os
import numpy as np
t0 = time.time(); ETAPAS = []
exec(compile(open("D:/Pipa Verse/Pipa-Verse/tools/uniao/terreno_ruas.py", encoding="utf-8").read(), "terreno_ruas.py", "exec"))
exec(compile(open("D:/Pipa Verse/Pipa-Verse/tools/uniao/lago_floresta.py", encoding="utf-8").read(), "lago_floresta.py", "exec"))
HGRID = np.load(os.path.join(RAIZ, "tools", "uniao", "terreno_altura.npy"))
exec(compile(open("D:/Pipa Verse/Pipa-Verse/tools/lago/lago_v3.py", encoding="utf-8").read(), "lago_v3.py", "exec"))
print("(%.0fs)" % (time.time() - t0))
