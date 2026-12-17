from PIL import Image, ImageChops
p = "D:/Pipa Verse/Pipa-Verse/production/qa/evidence/pedidos_2026-11-23/p01c_remada/"
a = Image.open(p + "janela_blender_parada.png").convert("RGB"); b = Image.open(p + "janela_teste_abrir_para_aprovar.png").convert("RGB")
print(a.size, b.size)
if a.size == b.size:
    d = ImageChops.difference(a, b).convert("L"); m = d.point(lambda v: 255 if v > 12 else 0); n = sum(1 for v in m.getdata() if v)
    print("pixels diferentes:", n, "de", a.size[0] * a.size[1], "| caixa:", m.getbbox())
