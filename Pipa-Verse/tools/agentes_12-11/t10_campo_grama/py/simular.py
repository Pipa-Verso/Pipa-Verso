# t10: simula (só albedo, vista de cima) o ChaoNatural.hlsl para calibrar cores/limiares antes do Unity.
import numpy as np, json, sys
from PIL import Image
T = "D:/Pipa Verse/Pipa-Verse/tools/agentes_12-11/t10_campo_grama/texturas/"
G5 = "D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63/Assets/PipaVerse/Cenario/ReeloCity/Texturas/GramaCampao/Grass005_Cor.jpg"
def srgb2lin(c): return np.where(c <= 0.04045, c / 12.92, ((c + 0.055) / 1.055) ** 2.4)
def lin2srgb(c): c = np.clip(c, 0, 1); return np.where(c <= 0.0031308, c * 12.92, 1.055 * c ** (1 / 2.4) - 0.055)
def carrega(p, srgb=True):
    a = np.asarray(Image.open(p).convert("RGBA" if p.endswith("Ruido.png") else "RGB")).astype(np.float32) / 255
    return srgb2lin(a) if srgb else a
class Tex:
    def __init__(s, a): s.mips = [a]
    def nivel(s, n):
        while len(s.mips) <= n:
            a = s.mips[-1]; h = a.shape[0] // 2
            s.mips.append(a[:2*h, :2*h].reshape(h, 2, h, 2, -1).mean((1, 3)))
        return s.mips[n]
    def amostra(s, u, v, ps_uv):  # ps_uv = tamanho do pixel em UV
        n = int(max(0, np.floor(np.log2(max(ps_uv * s.mips[0].shape[0], 1e-6)))))
        n = min(n, 10); a = s.nivel(n); N = a.shape[0]
        x = (u % 1) * N - 0.5; y = (v % 1) * N - 0.5
        x0 = np.floor(x).astype(int); y0 = np.floor(y).astype(int); fx = (x - x0)[..., None]; fy = (y - y0)[..., None]
        x0 %= N; y0 %= N; x1 = (x0 + 1) % N; y1 = (y0 + 1) % N
        return (a[y0, x0] * (1 - fx) + a[y0, x1] * fx) * (1 - fy) + (a[y1, x0] * (1 - fx) + a[y1, x1] * fx) * fy
def rot(px, pz, a): c, s = np.cos(a), np.sin(a); return c * px - s * pz, s * px + c * pz
def ss(a, b, x): t = np.clip((x - a) / (b - a), 0, 1); return t * t * (3 - 2 * t)
def lum(c): return c[..., 0] * 0.3 + c[..., 1] * 0.59 + c[..., 2] * 0.11

texs = {"A": Tex(carrega(G5)), "B": Tex(carrega(T + "ChaoN_GramaB_Cor.jpg")), "Tr": Tex(carrega(T + "ChaoN_Transicao_Cor.jpg")),
        "Te": Tex(carrega(T + "ChaoN_Terra_Cor.jpg")), "R": Tex(carrega(T + "ChaoN_Ruido.png", False))}
def V(c): return np.array(c[:3], np.float32)

def render(P, x0, z0, larg, px, modo):
    ps = larg / px
    xs = x0 + (np.arange(px) + 0.5) * ps; zs = z0 + (np.arange(px) + 0.5) * ps
    X, Z = np.meshgrid(xs, zs[::-1])
    S = lambda k, u, v, esc: texs[k].amostra(u, v, ps / esc)
    rx, rz = rot(X, Z, 0.61)
    r1 = S("R", X / P["MacroM"], Z / P["MacroM"], P["MacroM"]); r2 = S("R", rx / P["MesoM"] + .37, rz / P["MesoM"] + .37, P["MesoM"])
    if modo == "grama":
        gm = P["GramaM"]
        a1 = S("A", X / gm, Z / gm, gm); qx, qz = rot(X, Z, 1.13); a2 = S("A", qx / (gm * 2.7) + .5, qz / (gm * 2.7) + .5, gm * 2.7)
        g = (a1 + (a2 - a1) * (np.clip((r2[..., 3] - .3) * 1.6, 0, 1) * .6)[..., None]) * V(P["TintaA"])
        qx, qz = rot(X, Z, 2.3); b = S("B", qx / (gm * 1.2), qz / (gm * 1.2), gm * 1.2) * V(P["TintaB"])
        mB = ss(.36, .64, r1[..., 1] * .55 + r2[..., 0] * .45)
        g = g + (b - g) * (mB * P["MisturaB"])[..., None]
        seco = ss(P["SecoLimiar"], P["SecoLimiar"] + .25, r1[..., 0] * .6 + r2[..., 1] * .4) * P["SecoForca"]
        g *= 1 + (np.array([1.16, 1.03, .62]) - 1) * seco[..., None]
        g *= (1 - P["VarBrilho"] + 2 * P["VarBrilho"] * (r2[..., 2] * .5 + r1[..., 3] * .5))[..., None]
        tr = S("Tr", X / P["TransM"], Z / P["TransM"], P["TransM"]) * V(P["TintaTrans"])
        m = r1[..., 2] * .6 + r2[..., 3] * .4 + (lum(tr) - .15) * .5
        gasto = ss(P["GastoLimiar"] - .08, P["GastoLimiar"] + .08, m) * P["GastoForca"]
        c = g + (tr - g) * gasto[..., None]; frac = float(gasto.mean())
    else:
        tm = P["TerraM"]
        t1 = S("Te", X / tm, Z / tm, tm); qx, qz = rot(X, Z, .87); t2 = S("Te", qx / (tm * 3.1) + .21, qz / (tm * 3.1) + .21, tm * 3.1)
        t = t1 + (t2 - t1) * (np.clip((r2[..., 3] - .3) * 1.6, 0, 1) * .5)[..., None]
        k = np.clip(r1[..., 0] * .6 + r2[..., 1] * .4, 0, 1)[..., None]
        t *= V(P["TerraEscura"]) + (V(P["TerraClara"]) - V(P["TerraEscura"])) * k
        tr = S("Tr", X / P["TransM"] + .43, Z / P["TransM"] + .43, P["TransM"]) * V(P["TintaTrans"])
        m = r1[..., 2] * .6 + r2[..., 2] * .4 + (lum(tr) - .15) * .5
        inv = ss(P["InvasaoLimiar"] - .08, P["InvasaoLimiar"] + .08, m)
        c = t + (tr - t) * inv[..., None]; frac = float(inv.mean())
    return c, frac

if __name__ == "__main__":
    P = json.load(open(sys.argv[1], encoding="utf-8")); saida = sys.argv[2]
    linhas = []
    for modo in ("grama", "terra"):
        Q = dict(P["comum"]); Q.update(P[modo]); ims = []
        for larg in (200, 40, 6):
            c, frac = render(Q, 771 - larg / 2, 40 - larg / 2, larg, 512, modo); ims.append(c)
        med = ims[0].reshape(-1, 3).mean(0)
        print(modo, "fração", "gasto" if modo == "grama" else "capim", round(frac, 3), "média linear", med.round(3), "sRGB", (lin2srgb(med) * 255).round())
        linhas.append(np.concatenate(ims, 1))
    img = np.concatenate(linhas, 0)
    Image.fromarray((lin2srgb(img) * 255).astype(np.uint8)).save(saida)
