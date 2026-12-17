# P01 24/11 — simulação fora do Unity (geometria do perfil × posição das rodas pelo CSV) da roda de trás na quina da plataforma.
# Perfil medido: topo 0,40 m (mundo) até a quina; degrau de baixo −0,16 m. CSV v3_bike_plataforma_degraus_xp_W_-2_lado: s e h do corpo.
# Modelo V7 (atual): roda sem chão a ≤ 0,35 m abaixo do corpo é ignorada; as duas ignoradas → bike na altura do corpo.
# Modelo V8: roda ignorada ainda é apoiada pelas quinas (amostras de −0,96R a +0,96R, base no corpo).
import math
R, ZT, ZF = 0.254, -0.408, 0.703
DECK = 0.12
def chao(x, xe): return 0.40 if x <= xe else -0.16
def folga_circulo(cx, cy, xe):
    # menor distância do círculo (centro cx,cy) à quina (xe, 0.40) e ao topo/degrau, negativa = dentro
    d = math.hypot(cx - xe, cy - 0.40) if cx > xe else cy - 0.40
    return d - R
def apoio(cx, base, xe, N=16):
    c = base + R
    for k in range(-N, N + 1):
        dx = k * R * (0.96 / N); y = chao(cx + dx, xe)
        if y <= base + 0.9 * R + (0.6 if dx < 0 else 0): c = max(c, y + math.sqrt(max(0, R * R - dx * dx)))
    dxe = xe - cx                                   # V8b: a quina exata (bissecção no jogo)
    if abs(dxe) < R and 0.40 <= base + 0.9 * R + (0.6 if dxe < 0 else 0): c = max(c, 0.40 + math.sqrt(R * R - dxe * dxe))
    return c
quadros = [(13.078, 6.355, 0.218), (13.131, 6.563, 0.125), (13.178, 6.811, -0.053)]
for xe in (6.05, 6.10, 6.15, 6.20):
    out = []
    for t, s, h in quadros:
        yb = DECK + h; xr = s + ZT
        v7 = folga_circulo(xr, yb + R, xe)                  # V7: centro da roda de trás na altura do corpo + R
        cy8 = apoio(xr, yb, xe)                            # V8: apoiada pela quina
        v8 = folga_circulo(xr, cy8, xe)
        out.append(f"t={t}: V7 {v7*1000:+.1f} mm, V8 {v8*1000:+.1f} mm")
    print(f"quina em s={xe}: " + " | ".join(out))
