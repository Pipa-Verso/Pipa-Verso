import sys, importlib, bpy
sys.path.insert(0, r"D:\Pipa Verse\Pipa-Verse\tools\praca_vento")
import praca_lib; importlib.reload(praca_lib)
sc = bpy.context.scene; sc.render.resolution_x = 1536; sc.render.resolution_y = 1024
cx, cy = -1.1, -8.1
f = praca_lib.foto
print(f("C1_superior", (cx, cy, 400), (cx, cy, 0), orto=338.0))
print(f("C2_sul", (-5, -200, 105), (-5, 15, 0), lente=26))
print(f("C3_norte", (0, 195, 105), (0, -15, 0), lente=26))
print(f("C4_leste", (260, -5, 105), (10, -5, 0), lente=26))
print(f("C5_oeste", (-262, -5, 105), (-10, -5, 0), lente=26))
sc.render.resolution_x = 1200; sc.render.resolution_y = 800
print(f("D1_hall_frente", (-1, 30, 3.0), (-1, 70, 5), lente=24))
print(f("D2_barracas", (108, -5, 4.0), (135, -12, 2), lente=24))
print(f("D3_quadra", (90, 30, 9.0), (110, 58, 1), lente=24))
print(f("D4_acesso_sul", (-9, -100, 2.0), (-9, -40, 2), lente=24))
print(f("D5_campao_jogador", (-40, -10, 1.7), (40, 10, 3), lente=24))
