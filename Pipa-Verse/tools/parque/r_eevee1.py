import sys, importlib, time
sys.path.insert(0, r"D:\Pipa Verse\Pipa-Verse\tools\parque")
import foto_eevee as F; importlib.reload(F)
t = time.time()
print(F.foto("t_canto_palco", (-58, 12, 38), (-100, 62, 2)), round(time.time() - t, 1), "s")
