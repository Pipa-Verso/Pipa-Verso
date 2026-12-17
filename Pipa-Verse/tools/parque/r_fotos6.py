import sys, importlib, bpy
sys.path.insert(0, r"D:\Pipa Verse\Pipa-Verse\tools\parque")
import gerar_parque as G
from mathutils import Vector
olho = G.ax(100, 16)
for nome, pos, alvo, kw in [
    ("1_topo", (0, 0, 600), (0, 0, 0), dict(orto=360)),
    ("2_canto_palco", (-58, 12, 38), (-100, 62, 2), dict(lente=28)),
    ("3_canto_campo", (125, -60, 45), (20, 40, 0), dict(lente=28)),
    ("4_canto_bosque", (-30, -125, 32), (-95, -30, 0), dict(lente=28)),
    ("5_canto_lago", (100, -150, 30), (100, -68, 0), dict(lente=28)),
    ("6_jogador_alameda", (olho.x, olho.y, 1.6), (45, 25, 1.6), dict(lente=24)),
]:
    print(G.foto(nome, pos, alvo, **kw))
