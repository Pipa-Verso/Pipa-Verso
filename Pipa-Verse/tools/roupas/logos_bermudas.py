# 29/10/2026 — logos Reelo Wear das bermudas (no lugar de Nike / Jordan / Adidas, mesma cor e lugar)
import os, sys
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import logo_reelo as L
D = r"D:/Pipa Verse/Pipa-Verse/Roupas/Quebrada/logos/"
L.logo((236, 236, 236), 'coroa', 400, D + 'B_coroa_branca.png')
L.logo((24, 24, 24), 'coroa', 400, D + 'B_coroa_preta.png')
L.logo((236, 236, 232), 'linha', 400, D + 'B5_letreiro.png')
print('logos bermudas ok')
