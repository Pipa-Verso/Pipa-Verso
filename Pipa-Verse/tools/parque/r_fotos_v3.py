import sys, importlib
sys.path.insert(0, r"D:\Pipa Verse\Pipa-Verse\tools\parque")
import foto_eevee as F, gerar_parque as G; importlib.reload(F)
olho = G.ax(100, 16)
for nome, pos, alvo, kw in [
    ("v3_1_topo", (0, 0, 600), (0, 0, 0), dict(orto=360)),
    ("v3_2_canto_palco", (-58, 12, 38), (-100, 62, 2), {}),
    ("v3_3_canto_campo", (125, -60, 45), (20, 40, 0), {}),
    ("v3_4_canto_bosque", (-30, -125, 32), (-95, -30, 0), {}),
    ("v3_5_canto_lago", (100, -150, 30), (100, -68, 0), {}),
    ("v3_6_jogador_alameda", (olho.x, olho.y, 1.6), (45, 25, 1.6), dict(lente=24)),
    ("v3_7_predios_frente", (0, 60, 14), (0, 140, 8), dict(lente=24)),
    ("v3_8_bosque_perto", (-75, -45, 6), (-95, -20, 3), dict(lente=24)),
]:
    print(F.foto(nome, pos, alvo, **kw))
