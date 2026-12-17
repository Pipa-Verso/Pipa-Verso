# t25 rodada2 (13/11 00:15): simula FORA do Unity o algoritmo do t25_fundo93.cs v2 (placa escura atrás de cada vão) no .glb do 93_mega,
# para conferir antes do coordenador rodar: "placa na frente de parede" tem que dar 0 e "vão/avesso visível" tem que cair.
# Mesma regra do .cs: grade 0,25 m, vão = sem toque ou 1º toque de costas; buraco encostado na borda ou > 16 m² ignorado;
# placa = parede mais funda do anel (8-viz.) + 5 cm; retângulos com 0,125 m de sobra. Uso: python sim93.py
import sys, os, numpy as np
sys.path.insert(0, os.path.join(os.path.dirname(__file__), ".."))
from glb_vazado import tris
GLB = r"D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63/Assets/PipaVerse/Cenario/ReeloCity/PrediosCentro/93_mega_moduler_apartment_building.glb"
PS = 0.25
T, DS = tris(GLB); T = T[DS != 2]   # transparente (BLEND) é pulado, como no raio do Unity (renderQueue >= 3000)
P = T.reshape(-1, 3); MN, MX = P.min(0), P.max(0)

class Grade:
    def __init__(s, T, eixo, outro):
        s.T = T; s.v0 = T[:, 0]; s.e1 = T[:, 1] - T[:, 0]; s.e2 = T[:, 2] - T[:, 0]
        nf = np.cross(s.e1, s.e2); s.nn = nf / (np.linalg.norm(nf, axis=1, keepdims=True) + 1e-12)
        s.eixo, s.outro = eixo, outro; B = {}
        tyl, tyh = T[:, :, 1].min(1), T[:, :, 1].max(1); twl, twh = T[:, :, outro].min(1), T[:, :, outro].max(1)
        for i in range(len(T)):
            for by in range(int(np.floor(tyl[i] - MN[1])), int(np.floor(tyh[i] - MN[1])) + 1):
                for bw in range(int(np.floor(twl[i] - MN[outro])), int(np.floor(twh[i] - MN[outro])) + 1):
                    B.setdefault((by, bw), []).append(i)
        s.B = {k: np.array(v) for k, v in B.items()}
    def raio(s, o, D, placasDe=10**12):
        c = s.B.get((int(np.floor(o[1] - MN[1])), int(np.floor(o[s.outro] - MN[s.outro]))))
        if c is None: return -1.0, False
        E1, E2, V0 = s.e1[c], s.e2[c], s.v0[c]
        h = np.cross(D, E2); det = np.einsum('ij,ij->i', E1, h); ok = np.abs(det) > 1e-12
        f = np.where(ok, 1 / np.where(ok, det, 1), 0); sv = o - V0; u = f * np.einsum('ij,ij->i', sv, h)
        q = np.cross(sv, E1); v = f * (q @ D); t = f * np.einsum('ij,ij->i', E2, q)
        m = ok & (u >= 0) & (v >= 0) & (u + v <= 1) & (t > 1e-4)
        m &= ~((c >= placasDe) & (np.cross(E1, E2) @ D >= 0))   # placa de costas (Cull Back) não aparece
        if not m.any(): return -1.0, False
        idx = np.where(m)[0]; j = idx[np.argmin(t[idx])]; k = c[j]
        return float(t[j]), bool(s.nn[k] @ D < 0.2)

placas = []; nret = 0
from PIL import Image
SO_IMG = len(sys.argv) > 1 and sys.argv[1] == 'img'
LADOS = [(0, 1), (0, -1), (2, 1), (2, -1)]
for eixo, sin in LADOS:
    outro = 2 if eixo == 0 else 0; D = np.zeros(3); D[eixo] = sin; ini = MN[eixo] - 1 if sin > 0 else MX[eixo] + 1
    G = Grade(T, eixo, outro); W = int(np.ceil((MX[outro] - MN[outro]) / PS)); H = int(np.ceil((MX[1] - MN[1]) / PS))
    tt = np.zeros((W, H)); vao = np.zeros((W, H), bool)
    for iy in range(H):
        for iw in range(W):
            o = np.zeros(3); o[1] = MN[1] + (iy + .5) * PS; o[outro] = MN[outro] + (iw + .5) * PS; o[eixo] = ini
            t, fr = G.raio(o, D); tt[iw, iy] = t; vao[iw, iy] = t < 0 or not fr
    vals = np.round(tt[~vao] / 0.05).astype(int); tModa = np.bincount(vals[vals >= 0]).argmax() * 0.05 if len(vals) else 0
    comp = np.zeros((W, H), int); nc = 0; bur = ign = fundos = cortados = 0
    for sy in range(H):
        for sw in range(W):
            if not vao[sw, sy] or comp[sw, sy]: continue
            nc += 1; cel = []; pil = [(sw, sy)]; comp[sw, sy] = nc; borda = False
            while pil:
                cw, cy = pil.pop(); cel.append((cw, cy))
                if cw in (0, W - 1) or cy in (0, H - 1): borda = True
                for dw, dy in ((1, 0), (-1, 0), (0, 1), (0, -1)):
                    nw, ny = cw + dw, cy + dy
                    if 0 <= nw < W and 0 <= ny < H and vao[nw, ny] and not comp[nw, ny]: comp[nw, ny] = nc; pil.append((nw, ny))
            if borda or len(cel) * PS * PS > 16:
                ign += 1
                for c in cel: comp[c] = -1 if borda else -2
                continue
            em = set(cel); tmax = 0
            for cw, cy in cel:
                for dw in (-1, 0, 1):
                    for dy in (-1, 0, 1):
                        if (cw + dw, cy + dy) in em or vao[cw + dw, cy + dy]: continue
                        tmax = max(tmax, tt[cw + dw, cy + dy])
            tP = tmax + 0.15
            if tP > tModa + 1.5: fundos += 1; continue
            bur += 1
            corr = {}
            for cw, cy in sorted(cel, key=lambda c: (c[1], c[0])): corr.setdefault(cy, []).append(cw)
            runs = {}
            for y, xs in corr.items():
                l = []; a0 = pr = xs[0]
                for x in xs[1:]:
                    if x == pr + 1: pr = x; continue
                    l.append((a0, pr)); a0 = pr = x
                l.append((a0, pr)); runs[y] = l
            usado = set()
            for y in sorted(runs):
                for a, z in runs[y]:
                    if (y, a, z) in usado: continue
                    y2 = y
                    while (a, z) in runs.get(y2 + 1, []): y2 += 1; usado.add((y2, a, z))
                    w0 = MN[outro] + a * PS - .125; w1 = MN[outro] + (z + 1) * PS + .125; y0 = MN[1] + y * PS - .125; y1 = MN[1] + (y2 + 1) * PS + .125; e = ini + sin * tP
                    cobre = False
                    for wy in np.arange(MN[1] + np.ceil((y0 - MN[1]) / .0625) * .0625, y1 + 1e-6, .0625):
                        for ww in np.arange(MN[outro] + np.ceil((w0 - MN[outro]) / .0625) * .0625, w1 + 1e-6, .0625):
                            o2 = np.zeros(3); o2[1] = wy; o2[outro] = ww; o2[eixo] = ini; t1, fr1 = G.raio(o2, D)
                            if (tP + .01 < t1 < tP + 1 and fr1) or (0 <= t1 < tP - .01 and not fr1): cobre = True; break
                        if cobre: break
                    if cobre: cortados += 1; continue
                    def C(w, yv):
                        v = np.zeros(3); v[outro] = w; v[1] = yv; v[eixo] = e; return v
                    q = [C(w0, y0), C(w0, y1), C(w1, y1), C(w1, y0)]
                    if np.cross(q[1] - q[0], q[2] - q[0]) @ D > 0: q = q[::-1]
                    placas += [[q[0], q[1], q[2]], [q[0], q[2], q[3]]]; nret += 1
    img = np.zeros((H, W, 3), np.uint8)
    for iy in range(H):
        for iw in range(W):
            c = comp[iw, iy]
            img[H - 1 - iy, iw] = (200, 200, 200) if not vao[iw, iy] else (40, 90, 230) if c == -1 else (230, 0, 230) if c == -2 else (0, 200, 0)
    Image.fromarray(img).resize((W * 4, H * 4), Image.NEAREST).save(f"sim93_eixo{eixo}_sin{sin}.png")
    print(f"lado eixo{eixo} sin{sin}: grade {W}x{H}, moda {tModa:.2f}, buracos {bur}, ignorados {ign}, fundos {fundos}, cortados {cortados}", flush=True)
print("placas", nret, "retângulos =", 2 * nret, "triângulos", flush=True)
if SO_IMG: sys.exit(0)
T2 = np.concatenate([T, np.array(placas)])
SO = [(2, 1)] if 'so' in sys.argv else LADOS
for eixo, sin in SO:
    outro = 2 if eixo == 0 else 0; D = np.zeros(3); D[eixo] = sin; ini = MN[eixo] - 1 if sin > 0 else MX[eixo] + 1
    G1 = Grade(T, eixo, outro); G2 = Grade(T2, eixo, outro)
    for des in (0, .125):
        tot = fora = a1 = a2 = pv1 = pv2 = 0
        for y in np.arange(MN[1] + .125 + des, MX[1], PS):
            for w in np.arange(MN[outro] + .125 + des, MX[outro], PS):
                o = np.zeros(3); o[1] = y; o[outro] = w; o[eixo] = ini; tot += 1
                t1, f1 = G1.raio(o, D); t2, f2 = G2.raio(o, D, len(T))
                f1 = t1 >= 0 and f1
                a1 += t1 < 0; a2 += t2 < 0; pv1 += not f1; pv2 += (t2 < 0 or not f2)
                if f1 and t2 >= 0 and t2 < t1 - .01 and t1 - t2 < 1.0:
                    fora += 1
                    if des: print(f'   FORA y={y:.3f} w={w:.3f} t1={t1:.3f} t2={t2:.3f} parede-mín-do-lado?', flush=True)
        print(f"conferência eixo{eixo} sin{sin} +{des}: raios {tot}; atravessam {a1}->{a2}; vão/avesso visível {pv1}->{pv2}; placa na frente de parede {fora}", flush=True)
