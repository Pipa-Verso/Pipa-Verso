import sys, importlib, bpy
sys.path.insert(0, r"D:\Pipa Verse\Pipa-Verse\tools\praca_vento")
import praca_lib; importlib.reload(praca_lib)
sc = bpy.context.scene; sc.render.resolution_x = 1536; sc.render.resolution_y = 1024
cx, cy = -1.1, -8.1
print(praca_lib.foto("1_topo", (cx, cy, 400), (cx, cy, 0), orto=338.0))
print(praca_lib.foto("2_sul_alto", (-5, -215, 120), (-5, 10, 0), lente=28))
print(praca_lib.foto("3_sudoeste", (-200, -190, 95), (-20, -10, 0), lente=28))
print(praca_lib.foto("4_leste", (240, -40, 80), (20, 0, 0), lente=28))
sc.render.resolution_x = 1200; sc.render.resolution_y = 800
print(praca_lib.foto("5_perto_sul", (-30, -95, 9), (-30, -55, 2), lente=24))
print(praca_lib.foto("6_perto_skate", (-80, 20, 22), (-108, 58, 0), lente=24))
