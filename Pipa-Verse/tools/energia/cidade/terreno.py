# [19/10/2026] Lê a malha do terreno da cidade (Chao_grama_cidade_rebaixado.asset) do disco e a posição do objeto na cena
# -> terreno.npz (vértices no mundo em X/Y/Z Blender = x/z/y Unity, triângulos) para assentar torres e subestação.
import re, numpy as np, os, json
A = r"D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63/Assets/PipaVerse/Cenario/ReeloCity/MalhaViaria/Chao_grama_cidade_rebaixado_142246.asset"
CENA = r"D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63/Assets/PipaVerse/Cenas/ReeloCity.unity"
GUID = "0261310e3e6cf1c48aefa5c51c988e23"   # a que a cena usa (ReeloCityBairros/Chao_grama_cidade, transform identidade)
s = open(A, encoding="utf-8").read()
n = int(re.search(r"m_VertexCount: (\d+)", s).group(1)); ds = int(re.search(r"m_DataSize: (\d+)", s).group(1))
vb = bytes.fromhex(re.search(r"_typelessdata: ([0-9a-f]+)", s).group(1))
ib = bytes.fromhex(re.search(r"m_IndexBuffer: ([0-9a-f]+)", s).group(1))
fmt = int(re.search(r"m_IndexFormat: (\d+)", s).group(1))
st = ds // n
V = np.frombuffer(vb, dtype=np.float32).reshape(n, st // 4)[:, :3].copy()
I = np.frombuffer(ib, dtype=np.uint32 if fmt == 1 else np.uint16).reshape(-1, 3)
W = np.stack([V[:, 0], V[:, 2], V[:, 1]], 1)
np.savez(os.path.join(os.path.dirname(os.path.abspath(__file__)), "terreno.npz"), v=W, t=I)
print(n, "vértices", len(I), "triângulos; x", W[:, 0].min(), W[:, 0].max(), "y", W[:, 1].min(), W[:, 1].max(), "z", W[:, 2].min(), W[:, 2].max())
for x, y in [(1072, 236), (1170, 270), (1290, 310), (1420, 360), (1560, 420), (1050, 236), (1100, 236), (1040, 300), (1040, 100), (1060, 450)]:
    d = np.hypot(W[:, 0] - x, W[:, 1] - y); j = np.argsort(d)[:4]; print((x, y), "z≈", W[j, 2].round(1), "dist", d[j].round(1))
