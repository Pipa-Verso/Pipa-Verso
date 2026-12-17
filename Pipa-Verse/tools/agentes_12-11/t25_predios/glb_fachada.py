# t25 (12/11): "foto" de raio das 4 fachadas de um .glb (sem Blender/Unity): cinza = parede vista de frente,
# LARANJA = 1ª face atingida está de costas (material dos 2 lados: vê-se a parede de DENTRO),
# VERMELHO = 1ª face atingida está de costas e o material é de um lado só (some no Unity -> vê-se o interior),
# AZUL = raio atravessa o prédio todo (furo). Uso: python glb_fachada.py arq.glb saida_prefixo [passo_m]
import sys, os, numpy as np
sys.path.insert(0, os.path.dirname(__file__))
from glb_vazado import tris
from PIL import Image
def main(p, saida, passo=0.25, so_lado=None):
    T, DS = tris(p); P = T.reshape(-1, 3); mn, mx = P.min(0), P.max(0)
    v0, e1, e2 = T[:, 0], T[:, 1] - T[:, 0], T[:, 2] - T[:, 0]; nf = np.cross(e1, e2)
    nn = nf / (np.linalg.norm(nf, axis=1, keepdims=True) + 1e-12)
    res = {}
    for eixo, sinal, nome in ((0, 1, 'oeste_-X'), (0, -1, 'leste_+X'), (2, 1, 'menosZ'), (2, -1, 'maisZ')):
        if so_lado and nome != so_lado: continue
        outro = 2 if eixo == 0 else 0
        ys = np.arange(mn[1] + passo / 2, mx[1], passo); ws = np.arange(mn[outro] + passo / 2, mx[outro], passo)
        # bins 1 m em (y, w)
        tyl, tyh = T[:, :, 1].min(1), T[:, :, 1].max(1); twl, twh = T[:, :, outro].min(1), T[:, :, outro].max(1)
        B = {}
        for i in range(len(T)):
            for by in range(int(np.floor(tyl[i] - mn[1])), int(np.floor(tyh[i] - mn[1])) + 1):
                for bw in range(int(np.floor(twl[i] - mn[outro])), int(np.floor(twh[i] - mn[outro])) + 1):
                    B.setdefault((by, bw), []).append(i)
        B = {k: np.array(v) for k, v in B.items()}
        D = np.zeros(3); D[eixo] = sinal
        img = np.zeros((len(ys), len(ws), 3), np.uint8); cont = {'ok': 0, 'vaza': 0, 'furo': 0}
        for a, y in enumerate(ys):
            for b, w in enumerate(ws):
                cand = B.get((int(np.floor(y - mn[1])), int(np.floor(w - mn[outro]))))
                o = np.zeros(3); o[1] = y; o[outro] = w; o[eixo] = (mn[eixo] - 1) if sinal > 0 else (mx[eixo] + 1)
                k = -1
                if cand is not None:
                    c = cand; E1, E2, V0 = e1[c], e2[c], v0[c]
                    h = np.cross(D, E2); det = np.einsum('ij,ij->i', E1, h); ok = np.abs(det) > 1e-12
                    f = np.where(ok, 1 / np.where(ok, det, 1), 0); s = o - V0; u = f * np.einsum('ij,ij->i', s, h)
                    q = np.cross(s, E1); v = f * (q @ D); t = f * np.einsum('ij,ij->i', E2, q)
                    m = ok & (u >= 0) & (v >= 0) & (u + v <= 1) & (t > 1e-4) & (DS[c] != 2)
                    if m.any(): idx = np.where(m)[0]; k = c[idx[np.argmin(t[idx])]]
                if k < 0: img[len(ys) - 1 - a, b] = (40, 90, 230); cont['furo'] += 1
                elif DS[k] == 1 and nn[k] @ D >= 0: img[len(ys) - 1 - a, b] = (255, 150, 0); cont['dentro'] = cont.get('dentro', 0) + 1
                elif nn[k] @ D < 0:
                    g = int(90 + 140 * abs(nn[k] @ D)); img[len(ys) - 1 - a, b] = (g, g, g); cont['ok'] += 1
                else: img[len(ys) - 1 - a, b] = (230, 30, 30); cont['vaza'] += 1
        if sinal < 0: img = img[:, ::-1]
        esc = max(1, int(round(0.25 / passo * 4)))
        Image.fromarray(img).resize((img.shape[1] * esc, img.shape[0] * esc), Image.NEAREST).save(f"{saida}_{nome}.png")
        res[nome] = cont; print(nome, cont, flush=True)
    return res
if __name__ == '__main__':
    main(sys.argv[1], sys.argv[2], float(sys.argv[3]) if len(sys.argv) > 3 else 0.25, sys.argv[4] if len(sys.argv) > 4 else None)
