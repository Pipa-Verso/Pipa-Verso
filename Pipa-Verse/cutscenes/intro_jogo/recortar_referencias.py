# 20/10/2026: referências das cutscenes de introdução que existem hoje no jogo (P.3 e Cap. 2).
# Recortes de fotos tiradas no Unity: sem HUD, sem o jogador e sem a pipa do jogador.
import os
from PIL import Image

RAIZ = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
SAIDA = os.path.join(os.path.dirname(__file__), "referencias")
CAP2 = os.path.join(RAIZ, "tools", "historia", "cap2")
ANT = os.path.join(RAIZ, "cutscenes", "intro_npcs", "referencias")

# (arquivo de saída, origem, caixa (x0, y0, x1, y1) ou None = inteira)
RECORTES = [
    ("01_estilo_do_jogo.jpg", os.path.join(ANT, "01_estilo_do_jogo.jpg"), None),
    ("02_digo.jpg",           os.path.join(ANT, "02_digo.jpg"), None),
    ("03_digo_no_jogo.jpg",   os.path.join(CAP2, "missao/fotos/completo/03_digo_bora_pro_quintal.png"), (648, 392, 760, 588)),
    ("04_bia_frente.jpg",     os.path.join(CAP2, "APROVADO_2026-10-16/cap2_jogo_A_1.6.png"), (445, 120, 648, 720)),
    ("05_bia_na_oficina.jpg", os.path.join(CAP2, "missao/fotos/completo/14_bia_aqui_e_a_oficina.png"), (470, 110, 1080, 640)),
    ("06_bruninho_rosto.jpg", os.path.join(CAP2, "APROVADO_2026-10-16/cap2_jogo_A_1.6.png"), (640, 130, 840, 345)),
    ("07_bruninho_jaqueta.jpg", os.path.join(CAP2, "missao/fotos/d25_01_bruninho.png"), (590, 140, 1180, 560)),
    ("08_vila_1.jpg",         os.path.join(CAP2, "APROVADO_2026-10-16/cap2_jogo_A_1.6.png"), (810, 130, 1120, 720)),
    ("09_vila_2_3_4.jpg",     os.path.join(CAP2, "APROVADO_2026-10-16/cap2_jogo_B_1.6.png"), (440, 150, 1060, 720)),
    ("10_frente_g131.jpg",    os.path.join(ANT, "12_vila_rua.jpg"), (0, 0, 640, 590)),
    ("11_quintal_oficina.jpg", os.path.join(CAP2, "pipa/fotos_jogo/oficina_parede.png"), (0, 160, 1280, 720)),
    # 20/10: a praça inteira vista do alto (chão de terra, escadaria, casas em volta); a linha da pipa do jogador é apagada
    ("12_pracinha.jpg",       os.path.join(RAIZ, "tools", "fotos_empinadores", "pr_pracinha_alto.png"), (0, 108, 1284, 720)),
]

def apagar_linha_ciano(im):
    """Tira a linha azul-clara da pipa do jogador: cada ponto dela recebe a cor do vizinho fora da linha (a linha é quase vertical)."""
    import numpy as np
    a = np.asarray(im).astype(int)
    r, g, b = a[..., 0], a[..., 1], a[..., 2]
    m = (b > 170) & (g > 150) & (r < 140) & (b - r > 70)
    m2 = m.copy()
    for d in (1, 2, 3):   # engrossa a máscara para levar a borda clara junto
        m2[:, d:] |= m[:, :-d]; m2[:, :-d] |= m[:, d:]
    out = a.copy()
    h, w = m2.shape
    for y, x in zip(*np.nonzero(m2)):
        for d in range(4, 30):
            esq, dir_ = x - d, x + d
            if esq >= 0 and not m2[y, esq] and dir_ < w and not m2[y, dir_]:
                out[y, x] = (a[y, esq] + a[y, dir_]) // 2
                break
    return Image.fromarray(out.astype("uint8"))

for nome, origem, caixa in RECORTES:
    im = Image.open(origem).convert("RGB")
    if caixa:
        im = im.crop(caixa)
    if nome == "12_pracinha.jpg":
        im = apagar_linha_ciano(im)
    im.save(os.path.join(SAIDA, nome), quality=92)
    print(nome, im.size)
