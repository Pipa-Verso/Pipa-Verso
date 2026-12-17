# -*- coding: utf-8 -*-
"""
Rodada LP (15/11/2026) — t07/t12/t24 nos prédios low poly (O12G). SÓ LEITURA: lê os .glb importados em
Assets/PipaVerse/Cenario/LowPoly_Predios/Glb (LP_*.glb e LP_*_LOD1.glb) e os .mat em Materiais/. Não grava nada no Assets.

Mede, por prédio (espaço glTF, Y para cima, metros):
  t07 (janela bugada):  material que não existe em Materiais/ (glTFast poria o material padrão), triângulo do atlas
                        (LP_Fachada_Atlas / LP_Colonial_Atlas, 4x4 células) cujo UV atravessa a borda de uma célula (janela com
                        pedaço de outra célula = "garrancho"), e pares de triângulos COPLANARES sobrepostos (< 3 mm de distância,
                        > 1 cm² de área em comum) = z-fighting (pisca/raja de longe). LOD0 e LOD1.
  t12 (interior visível): raios de fora para dentro (3 m fora da caixa _COL, a cada 1 m nas 4 faces e no telhado): o 1º triângulo
                        tocado tem de ser de FRENTE para o raio e a ≤ 3,6 m (vão rebaixado ≤ 0,25 m + folga). Bater em face de costas
                        ou não bater em nada = buraco: dá para ver o vazio de dentro da casca. LOD0 e LOD1.
  t24 (chão):           pé da malha (min Y) = 0 (origem no chão) e nenhuma placa larga baixa (face horizontal com Y < 0,3 m e área
                        > 30% da pegada = chão/lote que voltou junto).
Saída: rodada_lp/lp_glb_analise.txt (+ .json) — uma linha por prédio e o resumo.
Uso: python -I lp_glb_analise.py
"""
import json, struct, os, sys, math
import numpy as np

RAIZ = "D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63/Assets/PipaVerse/Cenario/LowPoly_Predios"
GLB = RAIZ + "/Glb"; MAT = RAIZ + "/Materiais"
SAI = os.path.dirname(os.path.abspath(__file__))
ATLAS = {"LP_Fachada_Atlas": 4, "LP_Colonial_Atlas": 2}   # células por lado (gerador_predios.py 4x4; tipo_k_sobrado.py 2x2)

def ler_glb(caminho):
    b = open(caminho, "rb").read()
    n = struct.unpack("<I", b[12:16])[0]; j = json.loads(b[20:20 + n])
    off = 20 + n; bin_ = b""
    if off < len(b):
        n2 = struct.unpack("<I", b[off:off + 4])[0]; bin_ = b[off + 8: off + 8 + n2]
    def acc(i):
        a = j["accessors"][i]; bv = j["bufferViews"][a["bufferView"]]
        tipo = {5126: np.float32, 5125: np.uint32, 5123: np.uint16, 5121: np.uint8}[a["componentType"]]
        comp = {"SCALAR": 1, "VEC2": 2, "VEC3": 3, "VEC4": 4}[a["type"]]
        ini = bv.get("byteOffset", 0) + a.get("byteOffset", 0); passo = bv.get("byteStride", 0)
        isz = np.dtype(tipo).itemsize * comp
        if passo and passo != isz:
            raw = np.frombuffer(bin_, dtype=np.uint8, count=passo * a["count"], offset=ini).reshape(a["count"], passo)[:, :isz]
            return np.frombuffer(raw.tobytes(), dtype=tipo).reshape(a["count"], comp)
        return np.frombuffer(bin_, dtype=tipo, count=a["count"] * comp, offset=ini).reshape(a["count"], comp)
    return j, acc

def mat_no(n):
    M = np.eye(4)
    if "matrix" in n: return np.array(n["matrix"]).reshape(4, 4).T
    t = n.get("translation", [0, 0, 0]); r = n.get("rotation", [0, 0, 0, 1]); s = n.get("scale", [1, 1, 1])
    x, y, z, w = r
    R = np.array([[1 - 2 * (y * y + z * z), 2 * (x * y - z * w), 2 * (x * z + y * w)],
                  [2 * (x * y + z * w), 1 - 2 * (x * x + z * z), 2 * (y * z - x * w)],
                  [2 * (x * z - y * w), 2 * (y * z + x * w), 1 - 2 * (x * x + y * y)]])
    M[:3, :3] = R * np.array(s); M[:3, 3] = t
    return M

def triangulos(caminho):
    """[(nome_no, material, V(n,3,3), UV(n,3,2) ou None)] já no espaço do glb; _COL separado."""
    j, acc = ler_glb(caminho)
    mats = [m.get("name", "?") for m in j.get("materials", [])]
    saida, col = [], None
    def visita(i, P):
        n = j["nodes"][i]; M = P @ mat_no(n)
        if "mesh" in n:
            for p in j["meshes"][n["mesh"]]["primitives"]:
                if p.get("mode", 4) != 4: continue
                pos = acc(p["attributes"]["POSITION"]).astype(np.float64)
                pos = (np.c_[pos, np.ones(len(pos))] @ M.T)[:, :3]
                idx = acc(p["indices"]).reshape(-1).astype(np.int64) if "indices" in p else np.arange(len(pos))
                idx = idx.reshape(-1, 3)
                uv = acc(p["attributes"]["TEXCOORD_0"]).astype(np.float64) if "TEXCOORD_0" in p["attributes"] else None
                V = pos[idx]; U = uv[idx] if uv is not None else None
                nome = n.get("name", "")
                mat = mats[p["material"]] if p.get("material") is not None else None
                if nome.endswith("_COL"):
                    nonlocal_col.append(V)
                else:
                    saida.append((nome, mat, V, U))
        for c in n.get("children", []): visita(c, M)
    nonlocal_col = []
    for r in j["scenes"][j.get("scene", 0)]["nodes"]: visita(r, np.eye(4))
    if nonlocal_col: col = np.concatenate(nonlocal_col).reshape(-1, 3)
    return saida, col, mats

def uv_atravessa(U, CELULAS):
    """triângulos do atlas cujo UV não cabe numa célula (com 0,5% de folga)."""
    if U is None or len(U) == 0: return 0
    c = U * CELULAS; mn = c.min(axis=1); mx = c.max(axis=1)
    cel = np.floor(mn + 0.005)
    return int(np.sum(np.any(mx - 0.005 > cel + 1, axis=1)))

def area(V): return 0.5 * np.linalg.norm(np.cross(V[:, 1] - V[:, 0], V[:, 2] - V[:, 0]), axis=1)

def coplanares(Vs, mats):
    """pares coplanares sobrepostos (z-fighting): mesma normal (±), planos a < 3 mm, área em comum > 1 cm² (amostra de pontos)."""
    V = np.concatenate(Vs); M = np.concatenate([[m] * len(v) for v, m in zip(Vs, mats)])
    if len(V) < 2: return 0, [], 0
    N = np.cross(V[:, 1] - V[:, 0], V[:, 2] - V[:, 0]); A = np.linalg.norm(N, axis=1); ok = A > 1e-6
    V, M, N, A = V[ok], M[ok], N[ok] / A[ok, None], A[ok] * 0.5
    d = np.einsum("ij,ij->i", N, V[:, 0])
    # chave do plano: normal arredondada (sinal canônico) + distância em 1 cm
    s = np.where((N[:, 0] < -1e-4) | ((np.abs(N[:, 0]) <= 1e-4) & ((N[:, 1] < -1e-4) | ((np.abs(N[:, 1]) <= 1e-4) & (N[:, 2] < 0)))), -1.0, 1.0)
    Nc = N * s[:, None]; dc = d * s
    grupos = {}
    for i in range(len(V)):
        k = (tuple(np.round(Nc[i] * 50).astype(int)), int(np.floor(dc[i] / 0.01)))
        grupos.setdefault(k, []).append(i)
    pares, ex = 0, []; mesmo = [0]
    chaves = list(grupos)
    vist = set()
    for k in chaves:
        cand = []
        for dd in (-1, 0, 1):
            kk = (k[0], k[1] + dd)
            if kk in grupos: cand += grupos[kk]
        cand = sorted(set(cand))
        if len(cand) < 2: continue
        bmn = V[cand].min(axis=1); bmx = V[cand].max(axis=1)
        for a_ in range(len(cand)):
            i = cand[a_]
            for b_ in range(a_ + 1, len(cand)):
                jx = cand[b_]
                if (i, jx) in vist: continue
                vist.add((i, jx))
                if abs(dc[i] - dc[jx]) > 0.003: continue
                if float(N[i] @ N[jx]) < 0: continue   # costas com costas (um só aparece de cada lado, Cull Back): não pisca
                if np.any(bmn[a_] > bmx[b_] + 1e-4) or np.any(bmn[b_] > bmx[a_] + 1e-4): continue
                # área em comum ~ amostra de 36 pontos baricêntricos do menor dentro do maior
                p, q = (i, jx) if A[i] <= A[jx] else (jx, i)
                if A[p] < 1e-4: continue
                cnt = dentro_tri(V[p], V[q], Nc[p])
                if cnt * A[p] > 1e-4:
                    if M[i] == M[jx]: mesmo[0] += 1; continue   # mesmo material/cor: no máximo a textura do reboco tremula
                    pares += 1
                    if len(ex) < 6: ex.append(f"{M[i]}×{M[jx]} @({V[i].mean(0)[0]:.2f},{V[i].mean(0)[1]:.2f},{V[i].mean(0)[2]:.2f}) {cnt*A[p]*1e4:.0f} cm²")
    return pares, ex, mesmo[0]

_bar = np.array([(a / 7, b / 7) for a in range(1, 7) for b in range(1, 7) if a + b < 7])
def dentro_tri(T, Q, n):
    pts = T[0] + _bar[:, :1] * (T[1] - T[0]) + _bar[:, 1:] * (T[2] - T[0])
    # projeta no eixo dominante
    ax = int(np.argmax(np.abs(n))); k = [x for x in range(3) if x != ax]
    P = pts[:, k]; a, b, c = Q[0][k], Q[1][k], Q[2][k]
    def lado(p, u, v): return (v[0] - u[0]) * (p[:, 1] - u[1]) - (v[1] - u[1]) * (p[:, 0] - u[0])
    s1, s2, s3 = lado(P, a, b), lado(P, b, c), lado(P, c, a)
    dentro = ((s1 >= -1e-9) & (s2 >= -1e-9) & (s3 >= -1e-9)) | ((s1 <= 1e-9) & (s2 <= 1e-9) & (s3 <= 1e-9))
    return float(dentro.mean())

def raios(V, O, D, tmax):
    """Möller–Trumbore vetorizado: para cada raio, (t do 1º toque, frente?) ; t=inf se nada."""
    a = V[:, 0]; e1 = V[:, 1] - a; e2 = V[:, 2] - a
    Ng = np.cross(e1, e2)
    T = np.full(len(O), np.inf); F = np.zeros(len(O), bool)
    for s in range(0, len(O), 256):
        o = O[s:s + 256, None, :]; d = D[s:s + 256, None, :]
        p = np.cross(d, e2[None]); det = np.einsum("rtk,tk->rt", p, e1)
        ok = np.abs(det) > 1e-9; inv = np.where(ok, 1.0 / np.where(ok, det, 1), 0)
        sv = o - a[None]; u = np.einsum("rtk,rtk->rt", sv, p) * inv
        q = np.cross(sv, e1[None]); v = np.einsum("rtk,rtk->rt", np.broadcast_to(d, q.shape), q) * inv
        t = np.einsum("rtk,tk->rt", q, e2) * inv
        hit = ok & (u >= -1e-6) & (v >= -1e-6) & (u + v <= 1 + 1e-6) & (t > 1e-4) & (t < tmax)
        t = np.where(hit, t, np.inf); i = np.argmin(t, axis=1); tm = t[np.arange(len(i)), i]
        fr = np.einsum("rk,rk->r", Ng[i], D[s:s + 256]) < 0
        T[s:s + 256] = tm; F[s:s + 256] = fr & np.isfinite(tm)
    return T, F

def casca(Vs, col, passo=1.0):
    V = np.concatenate(Vs); P = V.reshape(-1, 3)
    bx = (col.min(0), col.max(0)) if col is not None else (P.min(0), P.max(0))
    mn, mx = bx; O, D = [], []
    for eixo in (0, 2):
        for sinal in (-1, 1):
            outro = 2 - eixo
            for u in np.arange(mn[outro] + 0.3, mx[outro] - 0.3 + 1e-6, passo):
                for y in np.arange(mn[1] + 0.5, mx[1] - 0.3 + 1e-6, passo):
                    o = np.zeros(3); o[1] = y; o[outro] = u
                    o[eixo] = (mx[eixo] if sinal > 0 else mn[eixo]) + 3.0 * sinal
                    d = np.zeros(3); d[eixo] = -sinal; O.append(o); D.append(d)
    for x in np.arange(mn[0] + 0.3, mx[0] - 0.3 + 1e-6, passo):
        for z in np.arange(mn[2] + 0.3, mx[2] - 0.3 + 1e-6, passo):
            O.append(np.array([x, mx[1] + 3.0, z])); D.append(np.array([0, -1.0, 0]))
    O = np.array(O); D = np.array(D)
    T, F = raios(V, O, D, 60.0)
    lim = 3.6
    teto = D[:, 1] < -0.5
    lim_v = np.where(teto, 3.0 + 2.5, lim)   # telhado: platibanda/laje rebaixada até 2,5 m
    costas = int(np.sum(np.isfinite(T) & ~F & (T <= lim_v)))
    fundo = int(np.sum(~np.isfinite(T) | (T > lim_v)))
    ex = []
    for k in np.where((~F) | (T > lim_v))[0][:4]:
        ex.append(f"o({O[k][0]:.1f},{O[k][1]:.1f},{O[k][2]:.1f}) d({D[k][0]:.0f},{D[k][1]:.0f},{D[k][2]:.0f}) t={T[k]:.2f} {'frente' if F[k] else 'costas/nada'}")
    return len(O), costas, fundo, ex

def mats_existentes():
    return {f[:-4] for f in os.listdir(MAT) if f.endswith(".mat")}

def analisa(caminho, existentes, col0=None):
    tri, col, mats = triangulos(caminho)
    if col is None: col = col0   # LOD1 não tem _COL: usa a caixa do LOD0
    Vs = [t[2] for t in tri]; ms = [t[1] for t in tri]
    sem = sorted({m for m in ms if m is None or m not in existentes})
    uvx = sum(uv_atravessa(t[3], ATLAS[t[1]]) for t in tri if t[1] in ATLAS)
    uvn = sum(len(t[2]) for t in tri if t[1] in ATLAS)
    zf, zex, zmesmo = coplanares(Vs, ms)
    nr, costas, fundo, cex = casca(Vs, col)
    V = np.concatenate(Vs); pe = float(V[:, :, 1].min())
    # placa baixa: faces horizontais (|ny|>0.95) com todos os vértices < 0,3 m, área somada
    allT = np.concatenate(Vs); N = np.cross(allT[:, 1] - allT[:, 0], allT[:, 2] - allT[:, 0]); A = np.linalg.norm(N, axis=1) * 0.5
    hor = (np.abs(N[:, 1]) > 0.95 * np.maximum(np.linalg.norm(N, axis=1), 1e-9)) & (allT[:, :, 1].max(axis=1) < 0.3)
    pegada = (V[:, :, 0].max() - V[:, :, 0].min()) * (V[:, :, 2].max() - V[:, :, 2].min())
    placa = float(A[hor].sum()) / max(pegada, 1e-6)
    return dict(tri=int(sum(len(v) for v in Vs)), mats=sorted(set(map(str, ms))), sem_mat=sem, uv_atravessa=uvx, uv_atlas=uvn,
                zfight=zf, zfight_ex=zex, zfight_mesmo_material=zmesmo, raios=nr, raios_costas=costas, raios_fundo=fundo, raios_ex=cex,
                pe_y=round(pe, 4), placa_baixa=round(float(placa), 3), col=col is not None), col

def main():
    ex = mats_existentes()
    arqs = sorted(f for f in os.listdir(GLB) if f.endswith(".glb") and f.startswith("LP_"))
    res = {}; linhas = []; cols = {}
    arqs.sort(key=lambda f: (f.replace("_LOD1.glb", ".glb"), "_LOD1" in f))   # LOD0 antes do LOD1 (caixa _COL)
    for f in arqs:
        try:
            r, c = analisa(os.path.join(GLB, f), ex, cols.get(f.replace("_LOD1.glb", ".glb")))
            if "_LOD1" not in f: cols[f] = c
        except Exception as e:
            r = dict(erro=str(e))
        res[f] = r
        if "erro" in r: linhas.append(f"{f}: ERRO {r['erro']}"); continue
        linhas.append(f"{f}: tri {r['tri']} | sem material {r['sem_mat'] or 0} | atlas UV fora da célula {r['uv_atravessa']}/{r['uv_atlas']} | "
                      f"z-fighting {r['zfight']} {r['zfight_ex'][:2]} (mesmo material {r['zfight_mesmo_material']}) | casca: raios {r['raios']}, costas {r['raios_costas']}, atravessa {r['raios_fundo']} {r['raios_ex'][:2]} | "
                      f"pé y {r['pe_y']} | placa baixa {r['placa_baixa']*100:.0f}% | COL {r['col']}")
        print(linhas[-1][:220], flush=True)
    ok = [r for r in res.values() if "erro" not in r]
    resumo = (f"RESUMO {len(arqs)} .glb LP: sem material {sum(1 for r in ok if r['sem_mat'])}; UV do atlas fora da célula {sum(r['uv_atravessa'] for r in ok)}; "
              f"z-fighting entre materiais (pares) {sum(r['zfight'] for r in ok)} em {sum(1 for r in ok if r['zfight'])} .glb (mesmo material: {sum(r['zfight_mesmo_material'] for r in ok)} em {sum(1 for r in ok if r['zfight_mesmo_material'])}); "
              f"casca: raios de costas {sum(r['raios_costas'] for r in ok)}, atravessando {sum(r['raios_fundo'] for r in ok)} em {sum(1 for r in ok if r['raios_costas'] or r['raios_fundo'])} .glb; "
              f"pé fora de y=0 (>2 mm) {sum(1 for r in ok if abs(r['pe_y']) > 0.002)}; placa baixa >30% {sum(1 for r in ok if r['placa_baixa'] > 0.3)}; erros {len(res)-len(ok)}")
    linhas.append(resumo); print(resumo)
    open(os.path.join(SAI, "lp_glb_analise.txt"), "w", encoding="utf-8").write("\n".join(linhas) + "\n")
    json.dump(res, open(os.path.join(SAI, "lp_glb_analise.json"), "w", encoding="utf-8"), ensure_ascii=False, indent=1)

if __name__ == "__main__":
    main()
