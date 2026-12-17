# P01 25/11 ~14:10 — simulação 2D da ENTRADA no bowl (drop-in pelo lábio), onde o shape entrou 7,8 mm na vaga das 13:55
# (p01s2_skate_bowl_xp_vel_5_lado: t=12,557 s −0,06 h 0,168, 1º quadro em modo rampa). Geometria exata do gerador (sim_v8_bowl_skate.py).
# Pose: roda de trás no deck (z = 0) a x_tras, shape inclinado de nariz para baixo (ângulo a) entrando no bowl. Compara a conferência do
# baixo do shape do Assentar de hoje (17 raios de cima, RampaSuperficie.Assentar baixoTabua) com a varredura exata (BoxCast por trecho).
import math, importlib.util
spec = importlib.util.spec_from_file_location("b", r"D:\Pipa Verse\Pipa-Verse\tools\pedidos_2026-11-23\p01_skate_rampa\sim_v8_bowl_skate.py")
full = open(spec.origin, encoding="utf8").read()
src = full.split("# No quadro em que passa")[0]
i = full.index("def trechos"); j = full.index(chr(10) + "pior = 0.0", i)
g = {}; exec(src + chr(10) + full[i:j], g)
MEIO, XL = g["MEIO"], g["XL"]
P = g["P"]
def chao(x):   # altura da superfície do bowl em x (deck para fora do lábio)
    if x >= XL: return 0.0
    for (a0, a1) in zip(P[:-1], P[1:]):
        if a0[0] <= x <= a1[0]: return a0[1] + (a1[1] - a0[1]) * (x - a0[0]) / max(1e-9, a1[0] - a0[0])
    return P[0][1]
def pose(xt, a):
    # entrando: vem do deck (x > XL) para dentro do bowl (−x), nariz para baixo de a; roda de trás no deck, roda da frente sobre a superfície
    fw = (-math.cos(a), -math.sin(a)); up = (-math.sin(a), math.cos(a))
    base = (xt + fw[0] * MEIO, fw[1] * MEIO)
    fr = (base[0] + fw[0] * MEIO, base[1] + fw[1] * MEIO)
    if fr[1] < chao(fr[0]) - 0.001: return None          # roda da frente dentro da parede: pose que o Assentar não dá
    return base, up, fw
def levantar(base, up, fw, passo, exato):
    for _ in range(4):
        s = g["dentro_exato"](base, up, fw) if exato else g["dentro"](base, up, fw, passo)
        if s <= 0.0005: break
        base = (base[0] + up[0] * (s + 0.0005), base[1] + up[1] * (s + 0.0005))
    return base
pior17 = pior_ex = pior0 = 0.0; onde = None
for i in range(0, 41):
    xt = XL + i * 0.015
    for k in range(0, 41, 2):
        a = math.radians(k)
        ps = pose(xt, a)
        if ps is None: continue
        base, up, fw = ps; n_ok = globals().get("n_ok", 0) + 1; globals()["n_ok"] = n_ok
        d0 = g["dentro"](base, up, fw, 80); pior0 = max(pior0, d0)
        b17 = levantar(base, up, fw, 8, False); d17 = g["dentro"](b17, up, fw, 160)
        bex = levantar(base, up, fw, 8, True); dex = g["dentro"](bex, up, fw, 160)
        if d17 > pior17: pior17 = d17; onde = (xt, k)
        pior_ex = max(pior_ex, dex)
print(f"entrada no bowl, {n_ok} poses possíveis (roda de trás no deck de x {XL:.2f} a {XL+0.60:.2f}, nariz para baixo 0–40°, roda da frente fora da malha):")
print(f"  sem conferir o shape: pior {pior0*1000:.1f} mm")
print(f"  conferência de hoje (17 raios, como RampaSuperficie.Assentar): pior {pior17*1000:.1f} mm (roda de trás em x={onde[0]:.3f}, {onde[1]}°)")
print(f"  varredura exata (BoxCast por trecho): pior {pior_ex*1000:.1f} mm")
