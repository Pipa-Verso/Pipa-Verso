# Terreno de MORRO para o chão de terra/grama de Reelo City (pedido do Eduardo, 28/09: "uma favela não é plana,
# a maioria é em morros com solo completamente irregular").
#  1. Superfície de apoio S: passa exatamente pela BASE de cada casa, escada, poste, vaso, rua e calçada
#     (medida no Unity por raios: tools/cena_bases.bytes) e preenche os vãos entre elas (interpolação harmônica
#     multigrade). As casas do morro de fundo passam a estar assentadas no terreno, não em blocos soltos.
#  2. Relevo livre por cima de S, que some perto de tudo que apoia no chão: morros de 25-60 m de comprimento,
#     ondulações médias, barrancos (ruído "ridged" invertido = sulcos de erosão) e rugosidade fina.
#  3. Inclinação limitada a ~35° onde o terreno é livre (andável como nos jogos: limite do controlador 45°).
#  4. Anel externo até o horizonte (±450 m) com morros maiores, costurado vértice a vértice na borda (sem fresta).
# Saída: substitui a grade da grama do mundo (grama_obj2_85fddd) e grava o anel em Cenario/ChaoIrregular.
import json, os, math
import numpy as np
from scipy import ndimage

RAIZ = os.path.abspath(os.path.join(os.path.dirname(__file__), ".."))
UNI = os.path.join(RAIZ, "PipaVerse-Unity63", "Assets", "PipaVerse")
PASTA = os.path.join(UNI, "Cenario", "ChaoIrregular")
M = json.load(open(os.path.join(RAIZ, "tools", "cena_bases.json")))
nx, nz, cel = M["nx"], M["nz"], M["cel"]
d = np.fromfile(os.path.join(RAIZ, "tools", "cena_bases.bytes"), dtype=np.float32)
B = d[:nx * nz].reshape(nz, nx).astype(np.float64)          # coordenadas Unity (x cresce para a direita)
IND = json.load(open(os.path.join(PASTA, "indice.json"), encoding="utf-8"))
xs_u = M["x0"] + np.arange(nx) * cel; zs = M["z0"] + np.arange(nz) * cel
XU, Z = np.meshgrid(xs_u, zs)
rng = np.random.default_rng(280926)

# ---------------------------------------------------------------- ruído
_perm = rng.permutation(4096)
def _h(ix, iz): return (_perm[(ix * 73856093 ^ iz * 19349663) & 4095] / 4095.0) * 2 - 1
def ruido(x, z):
    x0 = np.floor(x).astype(np.int64); z0 = np.floor(z).astype(np.int64); fx = x - x0; fz = z - z0
    ux = fx * fx * (3 - 2 * fx); uz = fz * fz * (3 - 2 * fz)
    return (_h(x0, z0) * (1 - ux) + _h(x0 + 1, z0) * ux) * (1 - uz) + (_h(x0, z0 + 1) * (1 - ux) + _h(x0 + 1, z0 + 1) * ux) * uz
def fbm(x, z, esc, oit, seed):
    t = np.zeros_like(x, dtype=np.float64); a = 1.0; f = 1.0 / esc; s = 0.0
    for o in range(oit):
        t += a * ruido(x * f + 31.7 * (o + 1) + seed * 13.1, z * f - 17.9 * (o + 1) + seed * 7.7); s += a; a *= 0.5; f *= 2.0
    return t / s
def ridged(x, z, esc, oit, seed):
    t = np.zeros_like(x, dtype=np.float64); a = 1.0; f = 1.0 / esc; s = 0.0
    for o in range(oit):
        n = 1 - np.abs(ruido(x * f + 5.3 * (o + 1) + seed, z * f + 9.1 * (o + 1) - seed)); t += a * n * n; s += a; a *= 0.5; f *= 2.0
    return t / s
def sst(e0, e1, x): k = np.clip((x - e0) / (e1 - e0), 0, 1); return k * k * (3 - 2 * k)

# ---------------------------------------------------------------- ocupação: cena + pisos (rua, calçada...) com sua altura
occ = ~np.isnan(B)
base = np.where(occ, B, np.nan)
for p in IND["pisos"]:
    if p["nome"].startswith("grama_obj2"): continue
    # retângulo do piso (coordenadas three -> Unity: x espelhado)
    ux0, ux1 = -p["x1orig"], -p["x0orig"]
    m = (XU >= ux0 - 0.25) & (XU <= ux1 + 0.25) & (Z >= p["z0orig"] - 0.25) & (Z <= p["z1orig"] + 0.25)
    base = np.where(m & (np.isnan(base) | (base > p["y"])), p["y"] - 0.03, base)
occ = ~np.isnan(base)
base = np.where(occ & (base < -0.5), 0.0, base)   # nada abaixo do chão geral

# ---------------------------------------------------------------- 1. superfície de apoio (interpolação multigrade)
def preencher(v, conhecido):
    if min(v.shape) <= 4:
        out = v.copy(); out[~conhecido] = np.nanmean(v[conhecido]) if conhecido.any() else 0.0; return out
    h, w = v.shape; h2, w2 = (h + 1) // 2, (w + 1) // 2
    vp = np.zeros((h2 * 2, w2 * 2)); cp = np.zeros_like(vp)
    vp[:h, :w] = np.where(conhecido, v, 0); cp[:h, :w] = conhecido
    sv = vp.reshape(h2, 2, w2, 2).sum((1, 3)); sc = cp.reshape(h2, 2, w2, 2).sum((1, 3))
    grosso = preencher(np.where(sc > 0, sv / np.maximum(sc, 1), 0), sc > 0)
    up = ndimage.zoom(grosso, 2, order=1)[:h, :w]
    out = np.where(conhecido, v, up)
    for _ in range(6):   # relaxação (Laplace) só nos desconhecidos
        m = ndimage.uniform_filter(out, 3, mode="nearest"); out = np.where(conhecido, v, m)
    return out
S = preencher(np.where(occ, base, 0.0), occ)
S = np.minimum(S, np.where(occ, base, np.inf))   # nunca acima da base de nada

# ---------------------------------------------------------------- 2. relevo livre
dist = ndimage.distance_transform_edt(~occ) * cel
cidade = (np.abs(XU) < 112) & (Z > -128) & (Z < 112)
d_cidade = ndimage.distance_transform_edt(~cidade) * cel
xt = -XU   # ruído nas coordenadas three (mesmo mundo do resto)
amp = 1.1 + 5.5 * sst(0, 70, d_cidade)                        # dentro/perto da cidade morrinhos; fora, morros
h_livre = amp * (fbm(xt, Z, 38.0, 3, 1) + 0.35)                # morros (tendência a subir)
h_livre += 0.55 * fbm(xt, Z, 9.0, 3, 2)                        # ondulações médias
h_livre -= 0.45 * ridged(xt, Z, 16.0, 3, 3) * sst(0.3, 0.9, fbm(xt, Z, 30.0, 2, 4) * 0.5 + 0.5)   # sulcos de erosão
h_livre += 0.09 * fbm(xt, Z, 1.4, 3, 5) + 0.03 * fbm(xt, Z, 0.45, 2, 6)                        # torrões e pedrinhas
w = sst(0.4, 9.0, dist)                                        # some perto de tudo que apoia no chão
H = S + w * h_livre
H = np.maximum(H, S - 1.0)                                     # valas no máximo 1 m abaixo do apoio
H = np.where(occ, np.minimum(H, base), H)

# ---------------------------------------------------------------- 3. inclinação andável onde é livre
lim = math.tan(math.radians(35))
for it in range(40):
    gz, gx = np.gradient(H, cel)
    inc = np.hypot(gx, gz)
    ruim = (inc > lim) & (dist > 1.0) & ~occ
    if not ruim.any(): break
    suave = ndimage.gaussian_filter(H, 2.0)
    H = np.where(ruim, suave, H)
H = np.where(occ, np.minimum(H, base), H)
gz, gx = np.gradient(H, cel); inc = np.degrees(np.arctan(np.hypot(gx, gz)))
livre = (w > 0.5) & ~occ
print("inclinação livre: p50 %.1f° p95 %.1f° max %.1f°" % (np.percentile(inc[livre], 50), np.percentile(inc[livre], 95), inc[livre].max()))
print("altura: min %.2f max %.2f  (livre: %.2f..%.2f)" % (H.min(), H.max(), H[livre].min(), H[livre].max()))

# ---------------------------------------------------------------- grava a grade no formato three (x espelhado)
H3 = H[:, ::-1].astype(np.float32)          # coluna 0 = x_three mínimo = -160
nome = "grama_obj2_85fddd"
H3.tofile(os.path.join(PASTA, nome + ".bytes"))
for p in IND["pisos"]:
    if p["nome"] == nome:
        p.update(x0=-M["x1"], z0=M["z0"], cel=cel, nx=nx, nz=nz, hmin=float(H3.min()), hmax=float(H3.max()), vertices=int(nx * nz))

# ---------------------------------------------------------------- 4. anel até o horizonte, costurado na borda
bx0, bx1, bz0, bz1 = -M["x1"], -M["x0"], M["z0"], M["z1"]     # three
borda = []   # (x_three, z, h) em sentido anti-horário, vértice a vértice da grade
for i in range(nx - 1): borda.append((bx0 + i * cel, bz0, H3[0, i]))
for k in range(nz - 1): borda.append((bx1, bz0 + k * cel, H3[k, nx - 1]))
for i in range(nx - 1, 0, -1): borda.append((bx0 + i * cel, bz1, H3[nz - 1, i]))
for k in range(nz - 1, 0, -1): borda.append((bx0, bz0 + k * cel, H3[k, 0]))
borda = np.array(borda)
cx, cz = (bx0 + bx1) / 2, (bz0 + bz1) / 2
def externo(x, z):
    dx, dz = x - cx, z - cz
    tx = np.where(dx > 0, (450 - cx) / np.where(dx == 0, 1, dx), np.where(dx < 0, (-450 - cx) / np.where(dx == 0, 1, dx), np.inf))
    tz = np.where(dz > 0, (450 - cz) / np.where(dz == 0, 1, dz), np.where(dz < 0, (-450 - cz) / np.where(dz == 0, 1, dz), np.inf))
    t = np.minimum(tx, tz); return cx + dx * t, cz + dz * t
ex, ez = externo(borda[:, 0], borda[:, 1])
K = 22
aneis = [borda]
for k in range(1, K + 1):
    t = (k / K) ** 1.6
    px = borda[:, 0] + (ex - borda[:, 0]) * t; pz = borda[:, 1] + (ez - borda[:, 1]) * t
    montes = (4 + 22 * t) * (fbm(px, pz, 70.0, 3, 11) * 0.5 + 0.55) + 2.5 * fbm(px, pz, 18.0, 2, 12)
    montes *= sst(0, 0.12, t)                                   # nasce do nível da borda
    desce = borda[:, 2] * (1 - sst(0, 1.0, t))                  # a encosta do morro desce devagar até o horizonte
    aneis.append(np.stack([px, pz, np.maximum(desce + montes * 0.6, borda[:, 2] * (1 - sst(0, 0.05, t)) + montes)], 1))
n = len(borda); vs = np.concatenate(aneis); tris = []
for k in range(K):
    oa, ob = k * n, (k + 1) * n
    for j in range(n):
        j2 = (j + 1) % n
        tris.append((oa + j, ob + j, oa + j2)); tris.append((oa + j2, ob + j, ob + j2))
V = np.array([(x, 0.0 + h, z) for x, z, h in vs], np.float32)
T = np.array(tris, np.int32)
V.tofile(os.path.join(PASTA, "anel_vertices.bytes")); T.tofile(os.path.join(PASTA, "anel_triangulos.bytes"))
IND["anel"] = dict(vertices=int(len(V)), triangulos=int(len(T)))
json.dump(IND, open(os.path.join(PASTA, "indice.json"), "w", encoding="utf-8"), indent=1)
print("anel", len(V), "vértices", len(T), "triângulos")
from PIL import Image
v = (H - H.min()) / (H.max() - H.min()); Image.fromarray((v[::-1] * 255).astype(np.uint8)).save(os.path.join(RAIZ, "production", "qa", "morro_altura.png"))
