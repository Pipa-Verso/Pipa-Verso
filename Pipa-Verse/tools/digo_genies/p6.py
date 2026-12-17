import sys, importlib; sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/digo_genies")
import sobrepor; importlib.reload(sobrepor)
for v in ('frente', 'lado2', '34'): sobrepor.par('s0_' + v, v)
