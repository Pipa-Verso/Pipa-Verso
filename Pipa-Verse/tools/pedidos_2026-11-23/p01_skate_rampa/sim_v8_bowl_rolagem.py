# P01 25/11 — simulação 3D (fora do Unity) da roda de trás contra a parede do bowl com a bike ROLADA 58° (log V3: Back Wheel −153,9 mm,
# arfagem −78,5°, rolagem 58°, vert, t=15,14). Parede = plano; a roda é um círculo de raio r no plano da bike. Compara a saída da malha:
#   V6 : TirarRodasDaMalha 3 passadas, Afastar só no plano da bike (25 raios de 7,5°, ±90° de −up), 4 iterações por passada;
#   V8 : 6 passadas, + Afastar3D (26 direções do cubo, 4 iterações);
#   V8d: V8 + refino (±7,5° de 0,5° no plano; cone de 15° em volta da mais perto no 3D).
# Mede como o teste: menor distância do centro da roda à parede menos r (no plano da roda, raios de 5°).
import math
r = 0.254
def norm(v): n = math.sqrt(sum(x * x for x in v)); return [x / n for x in v]
def add(a, b, k=1.0): return [a[i] + k * b[i] for i in range(3)]
def dot(a, b): return sum(a[i] * b[i] for i in range(3))
def cross(a, b): return [a[1]*b[2]-a[2]*b[1], a[2]*b[0]-a[0]*b[2], a[0]*b[1]-a[1]*b[0]]
def ray_plano(c, d, n, p0, L):               # parede: dot(x − p0, n) = 0, lado livre dot(...) > 0
    den = dot(d, n)
    if den >= -1e-9: return None
    t = dot(add(p0, c, -1), n) / den
    return t if 0 < t <= L else None
def plano_dirs(f, up, half, step, refino=None):
    out = []; k = int(round(half / step))
    for i in range(-k, k + 1):
        th = math.radians(i * step); out.append((th, norm(add([-u * math.cos(th) for u in up], f, math.sin(th)))))
    return out
CUBO = [norm([x, y, z]) for x in (-1, 0, 1) for y in (-1, 0, 1) for z in (-1, 0, 1) if (x, y, z) != (0, 0, 0)]
def afastar(c, f, up, rr, n, p0, modo):
    for _ in range(4):
        cands = []
        for th, d in plano_dirs(f, up, 90, 7.5):
            t = ray_plano(c, d, n, p0, rr + (0.1 if modo == "V8d" else 0)); cands.append((t, d, th)) if t else None
        if modo == "V8d" and cands:
            t0, d0, th0 = min(cands)
            for i in range(-15, 16):
                th = th0 + math.radians(i * 0.5); d = norm(add([-u * math.cos(th) for u in up], f, math.sin(th)))
                t = ray_plano(c, d, n, p0, rr); cands.append((t, d, th)) if t else None
        cands = [x for x in cands if x[0] <= rr]
        if not cands: break
        t, d, _ = min(cands); pior = rr - t
        if pior <= 0.0003: break
        c = add(c, d, -(pior + 0.0005))
    return c
def afastar3d(c, rr, n, p0, modo):
    for _ in range(4):
        cands = [(ray_plano(c, d, n, p0, rr + (0.1 if modo == "V8d" else 0)), d) for d in CUBO]
        cands = [x for x in cands if x[0]]
        if modo == "V8d" and cands:
            t0, d0 = min(cands, key=lambda x: x[0]); a = norm(cross(d0, [0, 0, 1] if abs(d0[2]) < 0.9 else [1, 0, 0])); b = cross(d0, a)
            for ang in range(0, 360, 30):
                for cone in (5, 10, 15):
                    s = math.radians(cone); d = norm(add(add([x * math.cos(s) for x in d0], a, math.sin(s) * math.cos(math.radians(ang))), b, math.sin(s) * math.sin(math.radians(ang))))
                    t = ray_plano(c, d, n, p0, rr); cands.append((t, d)) if t else None
        cands = [x for x in cands if x[0] <= rr]
        if not cands: break
        t, d = min(cands, key=lambda x: x[0]); pior = rr - t
        if pior <= 0.0003: break
        c = add(c, d, -(pior + 0.0005))
    return c
def folga_teste(c, f, up, n, p0):
    ts = [ray_plano(c, d, n, p0, r + 0.3) for _, d in plano_dirs(f, up, 80, 5)]
    ts = [t for t in ts if t]
    return (min(ts) - r) if ts else 9.0
# bike: frente f, up; rolada 58° em volta de f. Parede com normal n (aponta para fora da parede) a 'prof' do centro da roda.
rol = math.radians(58)
f = [0, 0, 1]; up0 = [0, 1, 0]; up = [0, math.cos(rol), math.sin(rol)]; up = norm([-math.sin(rol), math.cos(rol), 0])
for prof in (0.10, 0.154 - 0.0, 0.20):          # o centro da roda a 'prof' da parede (r − prof dentro)
    for modo, passadas in (("V6", 3), ("V8", 6), ("V8d", 6)):
        side = norm(cross(up, f)); n = norm(add([u * math.cos(rol) for u in up], side, math.sin(rol)))   # parede a 58° do plano da roda (rolagem)
        c = [0.0, 0.0, 0.0]; p0 = add(c, n, -prof)                                                       # centro a 'prof' da parede
        for _ in range(passadas):
            c0 = c[:]; c = afastar(c, f, up, r + 0.002, n, p0, modo)
            if modo != "V6": c = afastar3d(c, r + 0.002, n, p0, modo)
            if math.dist(c, c0) < 1e-4: break
        d = dot(add(c, p0, -1), n)
        print(f"centro a {prof*1000:.0f} mm da parede (roda {max(0,r-prof)*1000:.0f} mm dentro), {modo}: depois {(d - r)*1000:+.1f} mm; o teste (leque no plano) mede {folga_teste(c, f, up, n, p0)*1000:+.1f} mm")
