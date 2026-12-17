# Item 2 do Eduardo (07/10/2026): "bordas de terra do lago serrilhadas, precisam de degradê e curvas suaves". A mistura do chão
# (TerrenoMistura) vinha da cor por vértice numa malha de triângulos grandes -> degraus triangulares. Aqui: campo de distância até
# a água (lago + riacho) em grade de 0,25 m, que o shader lê por pixel (bilinear = curvas suaves) e converte em lodo/areia/terra/
# grama com transição contínua. Saída: Assets/PipaVerse/Agua/Texturas/lago_distancia.png (16 bits, d/32 m) + lago_distancia.json.
import struct, os, json, numpy as np
from PIL import Image, ImageDraw
from scipy import ndimage
PASTA = os.path.dirname(os.path.abspath(__file__)); U = os.path.join(PASTA, "unity")
OUT = os.path.join(PASTA, "..", "..", "PipaVerse-Unity63", "Assets", "PipaVerse", "Agua", "Texturas")
f = open(os.path.join(U, "agua_tris.bin"), "rb"); n = struct.unpack("<i", f.read(4))[0]; TR = []
for _ in range(n):
    k = struct.unpack("<i", f.read(4))[0]; TR.append(np.frombuffer(f.read(k * 36), np.float32).reshape(k, 3, 3))
TR = np.concatenate(TR)
X0, X1, Z0, Z1, S, DMAX = -290.0, 80.0, -500.0, -100.0, 0.25, 32.0
NX, NZ = int((X1 - X0) / S), int((Z1 - Z0) / S)
img = Image.new("L", (NX, NZ), 0); d = ImageDraw.Draw(img)
for t in TR:
    d.polygon([((p[0] - X0) / S, (p[2] - Z0) / S) for p in t], fill=1)
agua = np.array(img) > 0
dist = ndimage.distance_transform_edt(~agua) * S                     # metros até a água (0 dentro dela)
dist = ndimage.gaussian_filter(dist, 1.0)                           # tira o degrau de 25 cm da grade
q = np.clip(dist / DMAX, 0, 1)
os.makedirs(OUT, exist_ok=True)
Image.fromarray((np.flipud(q) * 65535).astype(np.uint16)).save(os.path.join(OUT, "lago_distancia.png"))   # Unity: v = 0 na última linha do PNG
json.dump({"x0": X0, "z0": Z0, "largura": X1 - X0, "profundidade": Z1 - Z0, "dmax": DMAX}, open(os.path.join(OUT, "lago_distancia.json"), "w"))
print(f"campo {NX}x{NZ} ({S} m), água {agua.mean() * 100:.1f}% da área, até {DMAX} m")
