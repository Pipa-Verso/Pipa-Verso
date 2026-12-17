import sys, importlib
sys.path.insert(0, r"D:\Pipa Verse\Pipa-Verse\tools\parque")
import foto_eevee as F, gerar_parque as G; importlib.reload(F)
e = [x for x in G.ESCADAS_MAO] if G.ESCADAS_MAO else []
print(F.foto("t_canto_palco", (-58, 12, 38), (-100, 62, 2)))
print(F.foto("t_alameda_perto", (-30, 40, 9), (0, 10, 0), lente=24))
print(F.foto("t_predio_escada", (-60, 145, 9), (-60, 128, 6), lente=24))
