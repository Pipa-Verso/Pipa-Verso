# P01 25/11 — simulação 2D (fora do Unity) do shape do skate no VERT do lábio do bowl (caso 12: v3_skate_bowl_xp_velP_6_lado, shape 6,3 mm
# em t=14,75 e 14,85 s, s 16,62, h −0,18, rampa = 1). Geometria EXATA do gerador (tools/praca_vento/gerar_praca.py):
#   BOWL raio 6,2 m, esticado ×1,35 em X (o teste corre em X); perfil de revolução: fundo plano + transição de raio 2,0 (11 pontos) +
#   0,10 m vertical; coping = caixas 0,07 (radial) × 0,06 (altura) centradas no raio, de zd−0,06 a zd (sai 3,5 cm para dentro do bowl).
#   Alturas relativas ao deck (zd = 0); fundo zb = −2,10. h do CSV = altura do corpo em relação ao deck (no fundo: −2,10 + 0,119 = −1,98 ✓).
# Skate (Skateboard.cs / Skate.cs): AlturaShape 0,119; EntreEixos 0,44 (meio 0,22); baixo do shape a 3 cm do plano das rodas; nose/tail até
#   20 cm além dos eixos com kick de 20° (0,364) depois de 5 cm além do eixo. Vert (Skate.AtualizarRampa): corpo em lipRaiz + up·rH e
#   rotSolo = RotVert(lipT, lipN, 0, rH): up = Slerp(nLip, Y, SmoothStep(rH/0,6)), frente = lipT projetado em up.
# Mede como o teste (ShapeDentro): 17 pontos × 3 linhas, raio de cima (q + up·0,25) para −up, 0,25 m; dentro = 0,25 − distância.
import math
R, ESX, RT, VERT = 6.2, 1.35, 2.0, 0.10
ZB = -(RT + VERT)
AS, MEIO, BAIXO = 0.119, 0.22, 0.03
XL = R * ESX                                                   # parede vertical / centro do coping (8,37 m do centro)
P = [((R - RT + RT * math.sin(math.pi / 2 * i / 10)) * ESX, ZB + RT - RT * math.cos(math.pi / 2 * i / 10)) for i in range(11)] + [(XL, 0.0)]
SEG = [(P[i], P[i + 1]) for i in range(len(P) - 1)] + [((-1.0, ZB), P[0]), ((XL, 0.0), (XL + 3.0, 0.0))]
C0, C1 = XL - 0.035, XL + 0.035
SEG += [((C0, -0.06), (C1, -0.06)), ((C0, -0.06), (C0, 0.0)), ((C0, 0.0), (C1, 0.0))]   # coping (baixo, face de dentro, topo)

# normal de cada segmento para o lado livre (o MeshCollider do Unity não acerta face por trás: raio de dentro do sólido não vê a face)
NORM = []
for (a, b) in SEG:
    ex, ez = b[0] - a[0], b[1] - a[1]; L = math.hypot(ex, ez); n = (-ez / L, ex / L)
    NORM.append(n)
NORM[-1] = (0, 1); NORM[-2] = (-1, 0); NORM[-3] = (0, -1)          # coping: topo, face de dentro, baixo
NORM[len(P) - 1 + 1] = (0, 1)                                       # deck
NORM[len(P) - 1] = (0, 1)                                           # fundo
for i in range(len(P) - 1):                                          # transição e parede: normal para dentro do bowl (−x, +z)
    n = NORM[i]; NORM[i] = n if n[1] >= 0 and n[0] <= 0 else (-n[0], -n[1])
FACES = True
def ray(o, d, L):
    best = None
    for (a, b), nf in zip(SEG, NORM):
        if FACES and d[0] * nf[0] + d[1] * nf[1] >= 0: continue
        ex, ez = b[0] - a[0], b[1] - a[1]; den = d[0] * ez - d[1] * ex
        if abs(den) < 1e-12: continue
        t = ((a[0] - o[0]) * ez - (a[1] - o[1]) * ex) / den; s = ((a[0] - o[0]) * d[1] - (a[1] - o[1]) * d[0]) / den
        if 1e-9 < t <= L and 0 <= s <= 1 and (best is None or t < best): best = t
    return best

def superficie_por_x(xc):
    """ponto da transição e normal (para dentro do bowl) com o corpo em x = xc (corpo = ponto + n·AS)"""
    melhor = None
    for (a, b) in SEG[:10]:
        ex, ez = b[0] - a[0], b[1] - a[1]; L = math.hypot(ex, ez); n = (-ez / L, ex / L)          # normal para dentro (−x, +z)
        if n[1] < 0: n = (-n[0], -n[1])
        for k in range(101):
            p = (a[0] + ex * k / 100, a[1] + ez * k / 100); xb = p[0] + n[0] * AS
            if melhor is None or abs(xb - xc) < melhor[0]: melhor = (abs(xb - xc), p, n, (ex / L, ez / L))
    return melhor[1], melhor[2], melhor[3]

def smooth(x): x = max(0.0, min(1.0, x)); return x * x * (3 - 2 * x)

def pose(xc, h, hlip, nlip, tlip):
    rH = h - hlip; w = smooth(rH / 0.6)
    up = (nlip[0] * (1 - w), nlip[1] * (1 - w) + w); n = math.hypot(*up); up = (up[0] / n, up[1] / n)   # Slerp ≈ nlerp (ângulos < 90°)
    fw = (tlip[0] - up[0] * (tlip[0] * up[0] + tlip[1] * up[1]), tlip[1] - up[1] * (tlip[0] * up[0] + tlip[1] * up[1])); n = math.hypot(*fw)
    fw = (fw[0] / n, fw[1] / n) if n > 1e-6 else (1.0, 0.0)
    base = (xc - up[0] * AS, h - up[1] * AS)
    return base, up, fw

def pontos_shape(base, up, fw, k_passo=8):
    pts = []
    for k in range(-k_passo, k_passo + 1):
        z = k * (MEIO + 0.2) / k_passo; alem = max(0.0, abs(z) - MEIO - 0.05)
        pts.append((base[0] + fw[0] * z + up[0] * (BAIXO + alem * 0.364), base[1] + fw[1] * z + up[1] * (BAIXO + alem * 0.364)))
    return pts

def dentro(base, up, fw, k_passo=8):
    pior = 0.0
    for q in pontos_shape(base, up, fw, k_passo):
        o = (q[0] + up[0] * 0.25, q[1] + up[1] * 0.25); t = ray(o, (-up[0], -up[1]), 0.25)
        if t is not None: pior = max(pior, 0.25 - t)
    return pior

V8_PASSADAS = 1
V8_PASSO = 8                                                  # 8 = 17 pontos (aplicar_v8.py); 32 = 65 pontos (aplicar_v8e.py)
def v8(base, up, fw):
    # TirarRodasDaMalha(baixoTabua 0,03): (rodas: raio 2,2 cm, ficam a ≥ 3 cm do baixo do shape — não mudam aqui) + baixo do shape em 17
    # pontos: sobe pelo up o que o pior entrou (+0,5 mm). V8d não muda o shape (o leque fino é das rodas).
    for _ in range(V8_PASSADAS):                                  # V8e: repete enquanto achar (subir pode criar contato novo)
        s = dentro(base, up, fw, V8_PASSO)
        if s <= 0.0005: break
        base = (base[0] + up[0] * (s + 0.0005), base[1] + up[1] * (s + 0.0005))
    return base

def superficie_por_h(hc):
    """ponto da transição/parede e normal com o corpo na altura hc (corpo = ponto + n·AS)"""
    melhor = None
    for (a, b), nf in zip(SEG[:len(P) - 1], NORM[:len(P) - 1]):
        ex, ez = b[0] - a[0], b[1] - a[1]; L = math.hypot(ex, ez)
        for k in range(201):
            p = (a[0] + ex * k / 200, a[1] + ez * k / 200); hb = p[1] + nf[1] * AS
            if melhor is None or abs(hb - hc) < melhor[0]: melhor = (abs(hb - hc), p, nf, (ex / L, ez / L))
    return melhor[1], melhor[2], melhor[3]

# No quadro em que passa do lábio (r == 1) o Skate guarda lipRaiz = posição do corpo e NÃO muda a rotação (fica a do Assentar na parede);
# os dois quadros com o shape dentro (14,745 e 14,850) têm a MESMA posição (s 16,622, h −0,176): é o corpo parado no lábio, rH = 0.
# O x do corpo vem da altura (a origem de s do teste tem ~3 cm de diferença; pela altura a posição é exata na parede).
plip, nlip, tlip = superficie_por_h(-0.176)
XC = plip[0] + nlip[0] * AS
print(f"lábio: corpo ({XC:.3f}, -0.176), ponto da parede ({plip[0]:.3f}, {plip[1]:.3f}), normal ({nlip[0]:.3f}, {nlip[1]:.3f}); coping de x {C0:.3f} a {C1:.3f}, z −0,060 a 0")
for t_, rH in ((14.745, 0.0), (14.850, 0.0)):
    base, up, fw = pose(XC, -0.176 + rH, -0.176, nlip, tlip)
    v3 = dentro(base, up, fw, 8); fino = dentro(base, up, fw, 80)
    b8 = v8(base, up, fw); d8 = dentro(b8, up, fw, 80)
    V8_PASSO = 32; V8_PASSADAS = 4; d8e = dentro(v8(base, up, fw), up, fw, 80); V8_PASSO = 8; V8_PASSADAS = 1
    print(f"t={t_}: V3 (vert sem conferir o shape) shape dentro {v3*1000:.1f} mm (17 pontos, como o teste) / {fino*1000:.1f} mm (161 pontos); V8 (17 pontos) → {d8*1000:.1f} mm; V8e (65 pontos, até 4 passadas) → {d8e*1000:.1f} mm")
# janela: lábio em qualquer altura da parede de −0,40 a −0,10 e o corpo subindo rH 0…0,6 m no vert
pior3 = pior8 = pior8e = 0.0; n = 0
for j in range(31):
    hl = -0.40 + j * 0.01; pl, nl, tl = superficie_por_h(hl); xc = pl[0] + nl[0] * AS
    for i in range(0, 61, 2):
        base, up, fw = pose(xc, hl + i * 0.01, hl, nl, tl); n += 1
        pior3 = max(pior3, dentro(base, up, fw, 80)); pior8 = max(pior8, dentro(v8(base, up, fw), up, fw, 80))
        V8_PASSO = 32; V8_PASSADAS = 4; pior8e = max(pior8e, dentro(v8(base, up, fw), up, fw, 80));
        V8_PASSO = 8; V8_PASSADAS = 1
print(f"janela ({n} posições: lábio de h −0,40 a −0,10 × rH 0…0,60): V3 pior {pior3*1000:.1f} mm; V8 (17 pontos) pior {pior8*1000:.1f} mm; V8e (65 pontos, até 4 passadas) pior {pior8e*1000:.1f} mm")

# ---- V8f: varredura EXATA do baixo do shape (BoxCast no jogo): para cada trecho do shape (tail com kick, meio reto, nose com kick), a
# profundidade é o máximo, sobre os VÉRTICES do cenário dentro da faixa do trecho e sobre os pontos onde o trecho cruza um segmento, da
# distância (ao longo de up) até o trecho. É o que um BoxCast de cima para −up devolve (a quina do coping entra exata, sem amostragem).
def trechos(base, up, fw):
    def ponto(z):
        alem = max(0.0, abs(z) - MEIO - 0.05)
        return (base[0] + fw[0] * z + up[0] * (BAIXO + alem * 0.364), base[1] + fw[1] * z + up[1] * (BAIXO + alem * 0.364))
    zs = [-(MEIO + 0.2), -(MEIO + 0.05), MEIO + 0.05, MEIO + 0.2]
    return [(ponto(zs[i]), ponto(zs[i + 1])) for i in range(3)]
def dentro_exato(base, up, fw):
    pior = 0.0
    verts = [a for (a, b) in SEG] + [b for (a, b) in SEG]
    for (p0, p1) in trechos(base, up, fw):
        ex, ez = p1[0] - p0[0], p1[1] - p0[1]; L = math.hypot(ex, ez); u = (ex / L, ez / L)
        for v in verts:                                           # vértice do cenário dentro da faixa do trecho e acima dele (até 0,25)
            rel = (v[0] - p0[0], v[1] - p0[1]); s = rel[0] * u[0] + rel[1] * u[1]; hgt = rel[0] * up[0] + rel[1] * up[1]
            if 0 <= s <= L and 0 < hgt <= 0.25:
                o = (v[0] + up[0] * 1e-4, v[1] + up[1] * 1e-4)
                pior = max(pior, hgt)
        for k in range(0, 41):                                    # e os pontos do próprio trecho (raio de cima, como o teste)
            q = (p0[0] + ex * k / 40, p0[1] + ez * k / 40); o = (q[0] + up[0] * 0.25, q[1] + up[1] * 0.25); t = ray(o, (-up[0], -up[1]), 0.25)
            if t is not None: pior = max(pior, 0.25 - t)
    return pior
def v8f(base, up, fw):
    for _ in range(4):
        s = dentro_exato(base, up, fw)
        if s <= 0.0005: break
        base = (base[0] + up[0] * (s + 0.0005), base[1] + up[1] * (s + 0.0005))
    return base
pior = 0.0
for j in range(31):
    hl = -0.40 + j * 0.01; pl, nl, tl = superficie_por_h(hl); xc = pl[0] + nl[0] * AS
    for i in range(0, 61, 2):
        base, up, fw = pose(xc, hl + i * 0.01, hl, nl, tl); pior = max(pior, dentro(v8f(base, up, fw), up, fw, 160))
base, up, fw = pose(XC, -0.176, -0.176, nlip, tlip)
print(f"V8f (varredura exata do baixo do shape, BoxCast): quadro 14,745/14,850 → {dentro(v8f(base, up, fw), up, fw, 160)*1000:.1f} mm; janela (961 posições) pior {pior*1000:.1f} mm (medido com 321 pontos)")
