# P01 25/11 — simulação 2D (fora do Unity) da bike subindo o quarter pipe até o lábio, com a geometria EXATA do gerador
# (tools/praca_vento/gerar_praca.py, quarter(): raio 2,4 m, altura 1,6 m, 10 facetas de 7,05°, deck 1,5 m, coping = caixa 0,07 × 0,07
# centrada na quina do topo, de H−0,065 a H+0,005 — ela sai 3,5 cm PARA FORA da face da rampa, um beiral). Leste e sul são o mesmo perfil.
# Reproduz o RampaSuperficie: Assentar (roda de trás a r da malha pela normal; a da frente gira em volta da de trás até encostar),
# TirarRodasDaMalha (V6: 3 passadas, leque plano ±90° de 7,5°; V8: 6 passadas + 26 direções) e mede como o teste (leque de 5°, ±80°).
# Varre a posição da roda de trás ao longo da subida: o quadro do teste cai em um ponto qualquer dessa varredura.
import math
R_Q, H, DECK = 2.4, 1.6, 1.5
TMAX = math.acos((R_Q - H) / R_Q); UTOP = R_Q * math.sin(TMAX)
r, ZT, ZF = 0.254, -0.408, 0.703
# polilinha da face (u, z) e do deck
P = [(R_Q * math.sin(TMAX * i / 10), R_Q * (1 - math.cos(TMAX * i / 10))) for i in range(11)] + [(UTOP + DECK, H)]
SEG = [(P[i], P[i + 1]) for i in range(len(P) - 1)]
CX0, CX1, CZ0, CZ1 = UTOP - 0.035, UTOP + 0.035, H - 0.065, H + 0.005          # coping
SEG += [((CX0, CZ0), (CX1, CZ0)), ((CX0, CZ0), (CX0, CZ1)), ((CX0, CZ1), (CX1, CZ1))]
SEG += [((-5, 0), (0, 0))]

def ray(o, d, L):
    best = None
    for (a, b) in SEG:
        ex, ez = b[0] - a[0], b[1] - a[1]; den = d[0] * ez - d[1] * ex
        if abs(den) < 1e-12: continue
        t = ((a[0] - o[0]) * ez - (a[1] - o[1]) * ex) / den; s = ((a[0] - o[0]) * d[1] - (a[1] - o[1]) * d[0]) / den
        if 0 < t <= L and 0 <= s <= 1 and (best is None or t < best): best = t
    return best

def fan(c, f, up, half, step, L):
    out = []
    k = int(round(half / step))
    for i in range(-k, k + 1):
        th = math.radians(i * step); d = (-up[0] * math.cos(th) + f[0] * math.sin(th), -up[1] * math.cos(th) + f[1] * math.sin(th))
        n = math.hypot(*d); d = (d[0] / n, d[1] / n); t = ray(c, d, L)
        if t is not None: out.append((t, d))
    return out

def fino(c, f, up, rr):
    # V8d: leque de 7,5° com alcance r + 10 cm acha a direção da quina mais perto; depois ±7,5° de 0,5° em volta dela (quina convexa exata)
    hits = fan(c, f, up, 90, 7.5, rr + 0.1)
    if not hits: return []
    t0, d0 = min(hits); a0 = math.atan2(d0[1], d0[0]); out = []
    for i in range(-15, 16):
        a = a0 + math.radians(i * 0.5); d = (math.cos(a), math.sin(a)); t = ray(c, d, rr)
        if t is not None: out.append((t, d))
    return out

V8D = False
def afastar(c, f, up, rr, dirs3d=False):
    c = list(c)
    for _ in range(4):
        hits = fan(c, f, up, 90, 7.5, rr) + (fino(c, f, up, rr) if V8D else [])
        if dirs3d:
            for a in range(0, 360, 45):
                d = (math.cos(math.radians(a)), math.sin(math.radians(a))); t = ray(c, d, rr)
                if t is not None: hits.append((t, d))
        if not hits: break
        t, d = min(hits); pior = rr - t
        if pior <= 0.0003: break
        c[0] -= d[0] * (pior + 0.0005); c[1] -= d[1] * (pior + 0.0005)
    return c

def folga_teste(c, f, up):
    hits = fan(c, f, up, 80, 5, r + 0.3)
    return (min(hits)[0] - r) if hits else 9

def superficie(u):
    for (a, b) in SEG[:len(P) - 1]:
        if a[0] <= u <= b[0]:
            k = (u - a[0]) / (b[0] - a[0]); z = a[1] + k * (b[1] - a[1]); ex, ez = b[0] - a[0], b[1] - a[1]; n = math.hypot(ex, ez)
            return (u, z), (-ez / n, ex / n)
    return None, None

def caso(u, passadas, d3):
    p, n = superficie(u)
    if p is None: return None
    cb = [p[0] + n[0] * r, p[1] + n[1] * r]; cb = afastar(cb, (n[1], -n[0]) if n[1] > 0 else (-n[1], n[0]), n, r)
    L = ZF - ZT; f = (n[1], -n[0]) if n[1] > 0 else (-n[1], n[0])
    if f[0] < 0: f = (-f[0], -f[1])
    d = list(f)
    for _ in range(10):                                         # gira a da frente em volta da de trás até encostar (Folga em leque)
        upP = (-d[1], d[0]); cf = (cb[0] + d[0] * L, cb[1] + d[1] * L)
        hits = fan(cf, d, upP, 90, 7.5, r + 0.06); fo = (min(hits)[0] - r) if hits else 0.06
        ang = -0.05 / L if fo > 0.05 else -fo / L
        if abs(ang) < 0.0003 / L: break
        d = [d[0] * math.cos(ang) + upP[0] * math.sin(ang), d[1] * math.cos(ang) + upP[1] * math.sin(ang)]
    up = (-d[1], d[0]); o = [cb[0] - d[0] * ZT - up[0] * r, cb[1] - d[1] * ZT - up[1] * r]
    for _ in range(passadas):                                   # TirarRodasDaMalha
        best = (0, (0, 0))
        for z in (ZT, ZF):
            c = (o[0] + up[0] * r + d[0] * z, o[1] + up[1] * r + d[1] * z); c2 = afastar(c, d, up, r + 0.002, d3)
            dd = (c2[0] - c[0], c2[1] - c[1])
            if math.hypot(*dd) > math.hypot(*best[1]): best = (1, dd)
        if math.hypot(*best[1]) < 1e-4: break
        o[0] += best[1][0]; o[1] += best[1][1]
    fs = [folga_teste((o[0] + up[0] * r + d[0] * z, o[1] + up[1] * r + d[1] * z), d, up) for z in (ZT, ZF)]
    return min(fs), math.degrees(math.atan2(d[1], d[0]))

for nome, pas, d3, v8d in (("V6 (3 passadas, plano)", 3, False, False), ("V8 (6 passadas + 3D)", 6, True, False), ("V8d (V8 + quina exata)", 6, True, True)):
    V8D = v8d
    pior = (9, 0, 0); ruins = 0; n = 0
    u = 1.20
    while u <= UTOP - 0.01:
        res = caso(u, pas, d3); u += 0.01
        if res is None: continue
        n += 1; fo, ang = res
        if fo < -0.001: ruins += 1
        if fo < pior[0]: pior = (fo, u, ang)
    print(f"{nome}: {n} posições da roda de trás (u 1,20…{UTOP:.2f}); roda dentro > 1 mm em {ruins}; pior {pior[0]*1000:+.1f} mm em u={pior[1]:.2f} (arfagem {pior[2]:.0f}°)")
