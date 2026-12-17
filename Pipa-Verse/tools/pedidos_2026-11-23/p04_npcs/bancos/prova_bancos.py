# -*- coding: utf-8 -*-
"""
P04 (23/11/2026): prova FORA do Unity do método do banco (AssentoNpc/GradeAssento), com as malhas dos bancos lidas do disco.
1) Malha fechada? (cada aresta em exatamente 2 triângulos): o teste "ponto dentro" do jogo conta cascas acima do ponto; só vale em
   volume fechado. Lista as arestas abertas por tipo.
2) Mesma conta do jogo, em Python, por tipo de banco, com um CORPO SINTÉTICO sentado (cápsulas: coxas, bacia, costas; medidas de
   adulto Genies, perna 0,85 m, e de criança, perna 0,60 m) na pose de antes (quadril 10 cm abaixo, como o T29 mediu) e no ponto do
   LugaresCidade (meio do banco + 5 cm): conta vértices dentro ANTES e DEPOIS da busca subida/frente do AssentoNpc, e a folga do bumbum.
3) Alcance dos pés só com canela (até 12°) e ponta do pé (até 33° abaixo do neutro), joelho 0…140°, pelo modelo de ossos.
O corpo real (malha do Genies na pose "sentado", que é um clipe humanoide de músculos) só existe no Play: a conta 2 prova o MÉTODO
nas malhas reais dos bancos, não o corpo de cada morador.
"""
import os, sys, math, json, glob
import numpy as np

AQUI = os.path.dirname(os.path.abspath(__file__))
CEL = 0.02

class Grade:
    def __init__(self, P, T):
        self.a, self.b, self.c = P[T[:, 0]], P[T[:, 1]], P[T[:, 2]]
        n = np.cross(self.b - self.a, self.c - self.a)
        vol = np.sum(np.einsum("ij,ij->i", self.a, np.cross(self.b, self.c)))
        ok = np.abs(n[:, 1]) > 1e-10
        self.a, self.b, self.c, ny = self.a[ok], self.b[ok], self.c[ok], n[ok, 1]
        self.s = np.sign(ny) * (1 if vol >= 0 else -1)
    def consultar(self, p):
        a, b, c = self.a, self.b, self.c; x, y, z = p
        d = (b[:, 2] - c[:, 2]) * (a[:, 0] - c[:, 0]) + (c[:, 0] - b[:, 0]) * (a[:, 2] - c[:, 2])
        with np.errstate(divide="ignore", invalid="ignore"):
            l1 = ((b[:, 2] - c[:, 2]) * (x - c[:, 0]) + (c[:, 0] - b[:, 0]) * (z - c[:, 2])) / d
            l2 = ((c[:, 2] - a[:, 2]) * (x - c[:, 0]) + (a[:, 0] - c[:, 0]) * (z - c[:, 2])) / d
        l3 = 1 - l1 - l2
        m = (np.abs(d) > 1e-12) & (l1 >= 0) & (l2 >= 0) & (l3 >= 0)
        yc = l1[m] * a[m, 1] + l2[m] * b[m, 1] + l3[m] * c[m, 1]; s = self.s[m]
        voltas = int(round(np.sum(s[yc > y])))
        abx = yc[(yc <= y) & (s > 0)]
        return voltas, (abx.max() if abx.size else -np.inf)
    def dentro(self, p): return self.consultar(p)[0] > 0
    def topo_abaixo(self, p, busca):
        _, t = self.consultar((p[0], p[1] + busca, p[2])); return t if (t > -np.inf and t > p[1] - 0.5) else None

def arestas_abertas(T):
    from collections import Counter
    e = Counter()
    for t in T:
        for i in range(3):
            u, v = int(t[i]), int(t[(i + 1) % 3]); e[(min(u, v), max(u, v))] += 1
    return sum(1 for k, v in e.items() if v != 2), len(e)

def soldar(P, T, tol=1e-4):
    """Vértices na mesma posição viram um só (as malhas do Unity duplicam vértice por normal/UV)."""
    chave = np.round(P / tol).astype(np.int64)
    _, inv = np.unique(chave, axis=0, return_inverse=True)
    return inv.reshape(-1)[T]

def capsula(p0, p1, r, n=10, m=6):
    """Pontos na superfície de uma cápsula (o corpo sintético)."""
    p0, p1 = np.array(p0, float), np.array(p1, float); ax = p1 - p0; L = np.linalg.norm(ax); ax /= L
    u = np.cross(ax, [0, 1, 0]); u = u / np.linalg.norm(u) if np.linalg.norm(u) > 1e-6 else np.array([1, 0, 0.0]); v = np.cross(ax, u)
    pts = []
    for i in range(n + 1):
        c = p0 + ax * L * i / n
        for k in range(m * 2):
            ang = 2 * math.pi * k / (m * 2); pts.append(c + r * (math.cos(ang) * u + math.sin(ang) * v))
    for k in range(m * 2):
        for la in (0.5, 1.0):
            ang = 2 * math.pi * k / (m * 2)
            pts.append(p0 - ax * r * la + r * math.sqrt(1 - la * la * 0.5) * (math.cos(ang) * u + math.sin(ang) * v))
    return np.array(pts)

def corpo(perna, frente, baixo=0.10):
    """Corpo sentado no referencial do lugar: origem no chão sob o quadril, +z = frente, quadril baixo (pose do jogador)."""
    coxa, canela = perna * 0.52, perna * 0.48
    hip = np.array([0, 0.48 + 0.083 * perna - baixo, 0.0])   # quadril 'baixo' m abaixo do certo num assento de 0,48
    k = 0.11 * perna / 0.85
    pts = []
    for lado in (-1, 1):
        q = hip + [lado * 0.09 * perna / 0.85, 0, 0]
        joelho = q + [0, -0.02, coxa]
        pts.append(capsula(q, joelho, 0.075 * perna / 0.85))
    pts.append(capsula(hip + [-0.13 * perna / 0.85, 0.02, -0.02], hip + [0.13 * perna / 0.85, 0.02, -0.02], 0.10 * perna / 0.85))   # bacia/bumbum
    pts.append(capsula(hip + [0, 0.10, -0.05], hip + [0, 0.55 * perna / 0.85, -0.08], 0.12 * perna / 0.85))                         # costas
    P = np.vstack(pts)
    return P, hip, hip[1] - 0.02  # pontos, quadril, joelho y

def busca(g, L, pts, hip, joelhoY, F0=-0.05, F1=0.30, passo=0.01, folga=0.001):
    """A mesma busca do AssentoNpc.Medir (frente menor primeiro, subida pelo bumbum, 0 vértices dentro)."""
    faixa = pts[(pts[:, 1] >= joelhoY - 0.09) & (pts[:, 1] <= hip[1] + 0.6)]
    bumbum = faixa[(faixa[:, 2] < hip[2] + 0.05) & (faixa[:, 1] < hip[1] + 0.05)]
    n = int(round(max(-F0, F1) / passo)); melhor = None
    for kk in range(2 * n + 1):
        f = (1 if kk % 2 == 1 else -1) * ((kk + 1) // 2) * passo
        if f < F0 - 1e-4 or f > F1 + 1e-4: continue
        s = -np.inf; com = 0
        for p in bumbum:
            w = L(p, 0, f); t = g.topo_abaixo(w, 0.30)
            if t is None: continue
            com += 1; s = max(s, t - w[1])
        if com < 8: continue
        s = min(max(s + folga, -0.04), 0.20)
        dentro = sum(1 for p in faixa if g.dentro(L(p, s, f)))
        bmin = min((L(p, s, f)[1] - t for p in bumbum for t in [g.topo_abaixo(L(p, s, f), 0.05)] if t is not None), default=float("nan"))
        if melhor is None or dentro < melhor[0]: melhor = (dentro, s, f, bmin)
        if dentro == 0: break
    return melhor, len(faixa)

def alcance_pes(perna, assento, subida_quadril_sobre=0.083):
    """Modelo de ossos (coxa 52 %, canela 48 % da perna; tornozelo a 11 % da perna acima da sola; pé 0,23 × perna; ponta 3,5 %):
    coxa horizontal no assento, canela até 12° e ponta do pé até 33° (LEI 35°). Devolve a sobra (m) do pé no ar e o que foi usado."""
    coxa, canela = 0.52 * perna, 0.48 * perna; sola = 0.11 * perna; pe = 0.23 * perna; ponta = 0.035 * perna
    joelho_y = assento + subida_quadril_sobre * perna
    melhor = None
    for canela_g in np.linspace(0, 12, 25):                 # canela: do vertical (0) abrindo para a frente
        tornoz_y = joelho_y - canela * math.cos(math.radians(canela_g))
        joelho = 90 + canela_g                                # coxa horizontal: dobra = 90° − abertura… (coxa × canela)
        for pf in np.linspace(0, 33, 34):                     # ponta do pé para baixo
            calc = tornoz_y - sola
            dedo = tornoz_y - (sola - ponta) - pe * math.sin(math.radians(pf)) - ponta
            sobra = min(calc, dedo)
            if melhor is None or abs(sobra) < abs(melhor[0]): melhor = (sobra, canela_g, pf, 180 - joelho)
            if abs(sobra) <= 0.004: return melhor
    return melhor

def main():
    tipos = {}
    for f in sorted(glob.glob(os.path.join(AQUI, "malhas", "*.npz"))):
        n = os.path.basename(f)[:-4]
        tipo = n.rstrip("0123456789").rstrip("._") if not n.startswith("Banco_bosque") and not n.startswith("Banco_alameda") and not n.startswith("Banco_palco") else n
        if n.startswith("Banco_0"): tipo = "Banco_0xx (Mobiliario, praça da pista)"
        elif n.startswith("Banco.") or n == "Banco": tipo = "Banco.00x (banquinho da Sede)"
        tipos.setdefault(tipo, f)
    linhas = []
    for tipo, f in sorted(tipos.items()):
        d = np.load(f); P, T = d["P"], d["T"]
        Tw = soldar(P, T); ab, tot = arestas_abertas(Tw)
        g = Grade(P, T)
        mn, mx = P.min(0), P.max(0); chao = mn[1]
        emX = (mx[0] - mn[0]) >= (mx[2] - mn[2])
        # frente: lado sem encosto (o topo acima de 0,65 m fica atrás)
        larg = (mx[2] - mn[2]) if emX else (mx[0] - mn[0])
        cen = (mn + mx) / 2
        def alt(sv):
            x, z = (cen[0], sv) if emX else (sv, cen[2])
            v, t = g.consultar((x, chao + 3, z)); return t - chao
        s0, s1 = ((mn[2], mx[2]) if emX else (mn[0], mx[0]))
        perf = [(s0 + k * 0.01, alt(s0 + k * 0.01)) for k in range(int((s1 - s0) / 0.01) + 1)]
        enc = [sv for sv, h in perf if h > 0.65]; ass = [sv for sv, h in perf if 0.25 <= h <= 0.62]
        # encosto = o mais alto; a frente é o lado do assento oposto a ele (sem encosto: lado +)
        frente_pos = (sum(enc) / len(enc) > sum(ass) / len(ass)) if enc and ass else False
        F = np.array([0, 0, -1.0]) if (emX and frente_pos) else np.array([0, 0, 1.0]) if emX else (np.array([-1.0, 0, 0]) if frente_pos else np.array([1.0, 0, 0]))
        # ponto do LugaresCidade: meio do banco + 5 cm para a frente, no chão
        lugar = np.array([cen[0], chao, cen[2]]) + F * 0.05
        yaw = math.atan2(F[0], F[2]); R = np.array([[math.cos(yaw), 0, math.sin(yaw)], [0, 1, 0], [-math.sin(yaw), 0, math.cos(yaw)]])
        L = lambda p, s, fr: lugar + R @ (np.array(p) + np.array([0, s, fr]))
        res = {}
        for nome_c, perna in (("adulto", 0.85), ("crianca", 0.60)):
            pts, hip, jy = corpo(perna, F)
            antes = sum(1 for p in pts[(pts[:, 1] >= jy - 0.09) & (pts[:, 1] <= hip[1] + 0.6)] if g.dentro(L(p, 0, 0)))
            (dentro, s, fr, bmin), nf = busca(g, L, pts, hip, jy)
            topo = alt((s0 + s1) / 2) if False else None
            res[nome_c] = dict(antes=antes, depois=dentro, de=nf, subida_cm=round(s * 100, 1), frente_cm=round(fr * 100), bumbum_mm=round(bmin * 1000, 1))
        assento = float(np.median([alt(s0 + k * 0.01) for k in range(int((s1 - s0) / 0.01)) if 0.25 <= alt(s0 + k * 0.01) <= 0.62] or [float("nan")]))
        pes = {nm: alcance_pes(pr, assento) for nm, pr in (("adulto", 0.85), ("crianca", 0.60))}
        linhas.append((tipo, ab, tot, assento, res, pes))
    with open(os.path.join(AQUI, "prova_bancos.txt"), "w", encoding="utf-8") as w:
        w.write("P04 prova fora do Unity (malhas dos bancos do disco; corpo sintético de cápsulas — o corpo real só no Play)\n\n")
        for tipo, ab, tot, assento, res, pes in linhas:
            w.write(f"{tipo}: malha {'FECHADA' if ab == 0 else f'ABERTA ({ab} de {tot} arestas)'} | assento {assento:.3f} m\n")
            for nm in ("adulto", "crianca"):
                r = res[nm]; sp, cg, pf, jo = pes[nm]
                w.write(f"   {nm}: vértices dentro ANTES {r['antes']} → DEPOIS {r['depois']} (de {r['de']}) | subida {r['subida_cm']} cm, frente {r['frente_cm']} cm, bumbum {r['bumbum_mm']} mm"
                        f" | pés: sobra {sp * 1000:.0f} mm (canela {cg:.0f}°, ponta {pf:.0f}° abaixo do neutro, joelho {jo:.0f}°) {'NO CHÃO' if abs(sp) <= 0.008 else 'PENDURADO'}\n")
    print(open(os.path.join(AQUI, "prova_bancos.txt"), encoding="utf-8").read())

if __name__ == "__main__": main()
