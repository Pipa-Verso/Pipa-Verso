# 28/10/2026: normal do nylon ripstop (ladrilho sem emenda de 5 cm: quadriculado de 5 mm com fio grosso + tafetá fino) e a ordem das pipas.
import numpy as np, os, re
from PIL import Image
AQUI = os.path.dirname(os.path.abspath(__file__))
SAI = "D:/Pipa Verse/Pipa-Verse/cenarios/pipa_realista/modelos_ref/tex"
N = 1024; u = (np.arange(N) + 0.5) / N
x, y = np.meshgrid(u, u)
fino = 0.5 * np.sin(2 * np.pi * x * 200) * np.sign(np.sin(2 * np.pi * y * 100)) + 0.5 * np.sin(2 * np.pi * y * 200) * np.sign(np.sin(2 * np.pi * x * 100))
grade = np.exp(-((((x * 10) % 1) - 0.5) / 0.035) ** 2 * 0) * 0
gx = np.exp(-(((x * 10 + 0.5) % 1 - 0.5) / 0.03) ** 2); gy = np.exp(-(((y * 10 + 0.5) % 1 - 0.5) / 0.03) ** 2)
h = 0.25 * fino + 1.6 * np.maximum(gx, gy)
r = np.random.default_rng(5).random((64, 64)); h += 0.3 * np.asarray(Image.fromarray((r * 255).astype(np.uint8)).resize((N, N), Image.BICUBIC)) / 255
dy, dx = np.gradient(h)
n = np.dstack((-dx * 3, dy * 3, np.ones_like(h))); n /= np.linalg.norm(n, axis=2, keepdims=True)
Image.fromarray(((n * 0.5 + 0.5) * 255 + 0.5).astype(np.uint8)).save(SAI + "/nylon_normal.png")
s = open(AQUI + "/extrair.py", encoding="utf-8").read()
nomes = re.findall(r'^pipa\("([A-Za-z_]+)"', s, re.M)
nomes = [n for n in nomes] 
for blk in re.findall(r'for n(?:, k)? in \((.*?)\):', s, re.S): nomes += re.findall(r'"([A-Za-z_]+)"', blk)
exec(open(AQUI + "/caixas.py", encoding="utf-8").read())
ordem = [n for f, l in CAIXAS.items() for n, *_ in l]
open(AQUI + "/ordem.txt", "w", encoding="utf-8").write("\n".join(ordem))
print(len(ordem), "pipas")
