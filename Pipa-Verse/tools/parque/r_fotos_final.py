import sys, importlib
sys.path.insert(0, r"D:\Pipa Verse\Pipa-Verse\tools\parque")
import foto_eevee as F, gerar_parque as G; importlib.reload(F)
olho = G.ax(100, 16)
for nome, pos, alvo, kw in [
    ("final_1_topo", (0, 0, 600), (0, 0, 0), dict(orto=360)),
    ("final_2_canto_palco", (-58, 12, 38), (-100, 62, 2), {}),
    ("final_3_canto_campo", (125, -60, 45), (20, 40, 0), {}),
    ("final_4_canto_bosque", (-30, -125, 32), (-95, -30, 0), {}),
    ("final_5_canto_lago", (100, -150, 30), (100, -68, 0), {}),
    ("final_6_jogador_alameda", (olho.x, olho.y, 1.6), (45, 25, 1.6), dict(lente=24)),
    ("final_7_escada_predio", (-60, 145, 9), (-60, 128, 6), dict(lente=24)),
]:
    print(F.foto(nome, pos, alvo, **kw))
