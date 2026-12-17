# [19/10/2026] Nova seleção só com cara de prédio brasileiro: dos 96 aprovados ficam os de concreto/reboco/pastilha com sacada
# e térreo comercial; saem tijolo americano/inglês, soviéticos, asiáticos, Haussmann/barroco e maquetes brancas sem textura.
# Entram os texturizados da busca em português/espanhol. Saída: br_selecao.json + SELECAO_BR_N.jpg (miniaturas maiores).
import json, os
from PIL import Image, ImageDraw, ImageFont
D = os.path.dirname(os.path.abspath(__file__))
VELHOS = [0, 3, 15, 23, 35, 52, 53, 55, 60, 68, 70, 71, 72, 73, 74, 81, 83, 93, 95, 96, 99, 100, 109, 111, 117, 118,
          122, 127, 130, 131, 135, 137, 156, 158, 163, 167, 178, 186, 187, 190, 203, 211, 248, 257]
NOVOS = [49, 58, 75, 88, 116, 143, 154, 156, 261, 262, 263, 356]
esc = {x["n"]: x for x in json.load(open(os.path.join(D, "escolhidos.json"), encoding="utf8"))}
br = {x["n"]: x for x in json.load(open(os.path.join(D, "br_filtrados.json"), encoding="utf8"))}
sel = [dict(esc[n], rot=str(n), pasta="thumbs") for n in VELHOS] + [dict(br[n], rot="B" + str(n), pasta="thumbs_br") for n in NOVOS]
json.dump(sel, open(os.path.join(D, "br_selecao.json"), "w", encoding="utf8"), ensure_ascii=False, indent=1)
W, H, CO, POR = 320, 180, 6, 36; fonte = ImageFont.truetype("arialbd.ttf", 16)
for k in range(0, len(sel), POR):
    lote = sel[k:k + POR]; lin = (len(lote) + CO - 1) // CO
    img = Image.new("RGB", (CO * (W + 4), lin * (H + 24)), "white"); dr = ImageDraw.Draw(img)
    for i, x in enumerate(lote):
        X, Y = (i % CO) * (W + 4), (i // CO) * (H + 24)
        try: t = Image.open(os.path.join(D, x["pasta"], x["uid"] + ".jpg")).convert("RGB"); t.thumbnail((W, H)); img.paste(t, (X + (W - t.width) // 2, Y))
        except Exception: pass
        dr.text((X + 2, Y + H + 3), f"{x['rot']}  {x['nome'][:26]}", fill="black", font=fonte)
    img.save(os.path.join(D, f"SELECAO_BR_{k // POR + 1}.jpg"), quality=88)
print(len(sel), "prédios")

