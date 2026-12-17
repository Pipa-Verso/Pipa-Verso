# Monta a comparação lado a lado: coluna da pose-chave do GTA IV (ficha img/luta) | nossas fotos (lado e frente) do mesmo instante.
# Uso: python -I lado_a_lado.py ACAO saida.png "ref1.png:col:nosso_quadro:rotulo" ...
#   col = coluna (0..5) do painel na imagem da ficha; nosso_quadro = quadro da nossa ação.
import sys
from PIL import Image, ImageDraw, ImageFont
FOT = "D:/Pipa Verse/Pipa-Verse/tools/animacao/reacao_golpe/fotos"
REF = r"D:\Pipa Verse\referencia\gta4_anim\img\luta"
acao, saida = sys.argv[1], sys.argv[2]
X0 = [55, 221, 387, 553, 719, 886]; LARG = 158
try: fonte = ImageFont.truetype("arial.ttf", 22)
except OSError: fonte = ImageFont.load_default()
linhas = []
for item in sys.argv[3:]:
    ref, col, q, rot = item.split(":", 3); col = int(col); q = int(q)
    im = Image.open(REF + "\\" + ref).convert("RGB")
    X0 = [55, 220, 386, 551, 717, 882, 1048] if im.width > 1100 else [55, 221, 387, 553, 719, 886]
    if col >= len(X0): X0 = [55 + round(i * 165.6) for i in range(col + 1)]   # fichas com 8+ painéis (16/10)
    gta = im.crop((X0[col] - 2, 52, X0[col] + LARG + 2, 437)).resize((2 * (LARG + 4), 2 * 385))
    fotos = [Image.open(f"{FOT}\\{acao}_{q:03d}_{v}.png").convert("RGB").resize((385 * 2 * 560 // 560, 770)) for v in ("lado", "frente")]
    lin = Image.new("RGB", (gta.width + sum(f.width for f in fotos) + 40, 830), "white")
    d = ImageDraw.Draw(lin)
    d.text((10, 8), f"GTA IV — {ref.replace('.png', '')} col {col}", fill="black", font=fonte)
    d.text((gta.width + 30, 8), f"Pipa Verse — {acao} q{q}  ({rot})", fill="black", font=fonte)
    lin.paste(gta, (10, 50)); x = gta.width + 30
    for f in fotos: lin.paste(f, (x, 50)); x += f.width
    linhas.append(lin)
tot = Image.new("RGB", (max(l.width for l in linhas), sum(l.height for l in linhas)), "white")
y = 0
for l in linhas: tot.paste(l, (0, y)); y += l.height
tot.save(saida); print(saida, tot.size)
