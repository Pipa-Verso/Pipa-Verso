# Gera o relevo irregular do chão de Reelo City (asfalto, calçada, grama, terra) como grades de altura.
# Pedido do Eduardo (28/09): irregularidades no asfalto e na calçada, ondulações na grama.
#   asfalto : abaulamento transversal (crown) + ondulação longa suave + trilhas de roda + buracos rasos
#   calçada : pedras assentadas com desnível de milímetros + levantamento por raiz perto das árvores
#   grama   : ondulações de 5 a 12 cm em comprimentos de 2 a 10 m + montinhos
#   terra   : sulcos e ondulações de poucos cm
# Regra "nada flutua, nada afunda": o relevo vai a ZERO perto de tudo que apoia no chão (paredes, caixas,
# postes, carros, vasos, árvores, escadas) e nas bordas de cada piso (encontro com meio-fio e outros pisos).
# Saída (coordenadas do manifesto/three; o Unity espelha x): Assets/PipaVerse/Cenario/ChaoIrregular/*.bytes + indice.json
# Uso: python tools/chao_irregular.py
import json, os, math, struct
import numpy as np
from scipy import ndimage

RAIZ = os.path.abspath(os.path.join(os.path.dirname(__file__), ".."))
UNI = os.path.join(RAIZ, "PipaVerse-Unity63", "Assets", "PipaVerse")
MAN = json.load(open(os.path.join(UNI, "Mundo", "reelo_city.json"), encoding="utf-8"))
GLTF = json.load(open(os.path.join(UNI, "Mundo", "reelo_city", "reelo_city.gltf"), encoding="utf-8"))
ESC = json.load(open(os.path.join(UNI, "Resources", "escadas_novas.json"), encoding="utf-8"))["escadas"]
SAIDA = os.path.join(UNI, "Cenario", "ChaoIrregular")
os.makedirs(SAIDA, exist_ok=True)
RNG = np.random.default_rng(20260928)

# ---------------------------------------------------------------- ruído determinístico (value noise fBm)
_perm = RNG.permutation(4096)
def _hash(ix, iz):
    return (_perm[(ix * 73856093 ^ iz * 19349663) & 4095] / 4095.0) * 2.0 - 1.0
def ruido(x, z):
    x0 = np.floor(x).astype(np.int64); z0 = np.floor(z).astype(np.int64)
    fx = x - x0; fz = z - z0
    ux = fx * fx * (3 - 2 * fx); uz = fz * fz * (3 - 2 * fz)
    a = _hash(x0, z0); b = _hash(x0 + 1, z0); c = _hash(x0, z0 + 1); d = _hash(x0 + 1, z0 + 1)
    return (a * (1 - ux) + b * ux) * (1 - uz) + (c * (1 - ux) + d * ux) * uz
def fbm(x, z, escala, oitavas=4, seed=0):
    t = np.zeros_like(x); amp = 1.0; f = 1.0 / escala; soma = 0.0
    for o in range(oitavas):
        t += amp * ruido(x * f + 17.3 * (o + 1) + seed * 101.7, z * f - 9.1 * (o + 1) + seed * 57.3)
        soma += amp; amp *= 0.5; f *= 2.0
    return t / soma
def sst(e0, e1, x):
    k = np.clip((x - e0) / (e1 - e0), 0.0, 1.0); return k * k * (3 - 2 * k)

# ---------------------------------------------------------------- pisos (quads planos do glTF)
mats = [m.get("name", "") for m in GLTF["materials"]]
pisos = []
for i, n in enumerate(GLTF["nodes"]):
    m = n.get("mesh")
    if m is None: continue
    p = GLTF["meshes"][m]["primitives"][0]; mn = mats[p.get("material", 0)]
    a = GLTF["accessors"][p["attributes"]["POSITION"]]
    if a["count"] != 4: continue
    tipo = next((t for t in ("asfalto", "calcada", "grama", "terra") if t in mn), None)
    if tipo is None: continue
    t = n.get("translation", [0, 0, 0])
    ex, ey = a["max"][0], a["max"][1]
    pisos.append(dict(no=n["name"], idx=i, tipo=tipo, mat=mn, y=t[1], x0=t[0] - ex, x1=t[0] + ex, z0=t[2] - ey, z1=t[2] + ey))

# ---------------------------------------------------------------- obstáculos (tudo que apoia no chão)
def yaw_de(q):
    x, y, z, w = q; return math.atan2(2 * (w * y + x * z), 1 - 2 * (y * y + z * z))
caixas = []   # (cx, cz, hx, hz, yaw, ybase, ytopo)
cilindros = []  # (cx, cz, r, ybase, ytopo)
for c in MAN["colisores"]:
    if c["tipo"] == "Cuboid":
        if max(c["meia"]) > 100: continue
        if c["meia"][1] > 15: continue          # paredes invisíveis de limite do mapa (80 m de altura) não apoiam no chão visível
        caixas.append((c["pos"][0], c["pos"][2], c["meia"][0], c["meia"][2], yaw_de(c["rot"]), c["pos"][1] - c["meia"][1], c["pos"][1] + c["meia"][1]))
    else:
        cilindros.append((c["pos"][0], c["pos"][2], c["raio"], c["pos"][1] - c["meiaAltura"], c["pos"][1] + c["meiaAltura"]))
for v in MAN["vasos"]:
    cilindros.append((v["x"], v["z"], 0.42 * v.get("s", 1.0), v["y"], v["y"] + 1.0))
for a_ in MAN["arvores"]:
    cilindros.append((a_["x"], a_["z"], 0.55, a_["y"], a_["y"] + a_["height"]))
for e in ESC:   # escadas (coordenadas Unity: x espelhado)
    dx, dz = e["dx"], e["dz"]; cx = -(e["ox"] + dx * (e["sIni"] + e["sFim"]) / 2); cz = e["oz"] + dz * (e["sIni"] + e["sFim"]) / 2
    comp = (e["sFim"] - e["sIni"]) / 2 + 0.3
    yaw = math.atan2(-dx, dz)
    caixas.append((cx, cz, e["meia"] + 0.15, comp, yaw, e["baseY"], e["baseY"] + e["degraus"] * e["espelho"]))

def raster_obstaculos(piso, xs, zs, margem):
    """máscara booleana (True = ocupado) na grade (zs, xs) para o nível do piso"""
    y0 = piso["y"]; X, Z = np.meshgrid(xs, zs)
    occ = np.zeros(X.shape, bool)
    for (cx, cz, hx, hz, yaw, yb, yt) in caixas:
        if yb > y0 + 0.25 or yt < y0 + 0.01: continue                  # não toca este nível
        rr = math.hypot(hx, hz) + margem
        if cx + rr < xs[0] or cx - rr > xs[-1] or cz + rr < zs[0] or cz - rr > zs[-1]: continue
        i0 = max(0, np.searchsorted(zs, cz - rr) - 1); i1 = min(len(zs), np.searchsorted(zs, cz + rr) + 1)
        j0 = max(0, np.searchsorted(xs, cx - rr) - 1); j1 = min(len(xs), np.searchsorted(xs, cx + rr) + 1)
        dxg = X[i0:i1, j0:j1] - cx; dzg = Z[i0:i1, j0:j1] - cz
        c_, s_ = math.cos(yaw), math.sin(yaw)
        lx = dxg * c_ - dzg * s_; lz = dxg * s_ + dzg * c_
        occ[i0:i1, j0:j1] |= (np.abs(lx) <= hx) & (np.abs(lz) <= hz)
    for (cx, cz, r, yb, yt) in cilindros:
        if yb > y0 + 0.25 or yt < y0 + 0.01: continue
        if cx + r < xs[0] or cx - r > xs[-1] or cz + r < zs[0] or cz - r > zs[-1]: continue
        occ |= (X - cx) ** 2 + (Z - cz) ** 2 <= r * r
    # outros pisos que ficam por cima deste (grama sob rua/calçada; asfalto sob calçada)
    for o in pisos:
        if o is piso or o["y"] <= y0 + 0.004 or o["y"] > y0 + 0.5: continue
        occ |= (X >= o["x0"]) & (X <= o["x1"]) & (Z >= o["z0"]) & (Z <= o["z1"])
    return occ

# ---------------------------------------------------------------- relevo por tipo de piso
PARAM = {   # célula (m), raio sem relevo (m), raio de relevo pleno (m), borda (m)
    "asfalto": (0.15, 0.25, 1.4, 0.35),
    "calcada": (0.12, 0.12, 0.7, 0.12),
    "grama":   (0.35, 0.35, 2.5, 1.0),
    "terra":   (0.2, 0.2, 1.2, 0.3),
}
def relevo(tipo, X, Z, piso):
    if tipo == "asfalto":
        largura = (piso["z1"] - piso["z0"]) / 2; cz = (piso["z0"] + piso["z1"]) / 2
        u = (Z - cz) / largura
        h = 0.028 * (1 - u * u)                                          # abaulamento: +2,8 cm no eixo
        h += 0.009 * fbm(X, Z, 6.0, 3, 1) + 0.003 * fbm(X, Z, 0.9, 3, 2)  # ondulação longa + textura fina
        for faixa in (-0.5, 0.5):                                        # trilhas de roda (duas por faixa)
            for roda in (-0.8, 0.8):
                zc = cz + faixa * largura + roda
                h -= 0.005 * np.exp(-((Z - zc) / 0.3) ** 2)
        for (px, pz, r, prof) in BURACOS:                                 # buracos rasos com borda arredondada
            d = np.hypot(X - px, Z - pz)
            h -= prof * sst(r, r * 0.35, d); h += 0.004 * np.exp(-((d - r) / 0.08) ** 2)
        return h
    if tipo == "calcada":
        h = 0.008 * fbm(X, Z, 0.6, 3, 3) + 0.007 * fbm(X, Z, 2.5, 2, 4)
        for (px, pz, r, prof) in BURACOS_CALCADA:                         # pedras afundadas
            d = np.hypot(X - px, Z - pz); h -= prof * sst(r, r * 0.4, d)
        for a_ in MAN["arvores"]:                                        # raiz levantando a calçada
            d = np.hypot(X - a_["x"], Z - a_["z"])
            h += 0.022 * np.exp(-((d - 0.9) / 0.45) ** 2) * (d < 2.2)
        return h
    if tipo == "grama":
        # ondulação de no máximo ~3 cm: nunca sobe a fachada das lojas
        h = 0.018 * fbm(X, Z, 9.0, 3, 5) + 0.008 * fbm(X, Z, 2.4, 2, 6)
        return h
    h = 0.025 * fbm(X, Z, 3.0, 3, 8) + 0.012 * fbm(X, Z, 0.8, 2, 9)      # terra
    return h

# buracos no asfalto e pedras afundadas na calçada (posições fixas, longe dos carros e das bordas)
BURACOS = []
for _ in range(400):
    x = RNG.uniform(-85, 85); z = RNG.uniform(59.2, 70.8)
    if any(abs(x - c["x"]) < 3.5 and abs(z - c["z"]) < 2.0 for c in MAN["carros"]): continue
    if all(math.hypot(x - b[0], z - b[1]) > 6 for b in BURACOS): BURACOS.append((x, z, RNG.uniform(0.3, 0.6), RNG.uniform(0.015, 0.03)))
    if len(BURACOS) >= 14: break
BURACOS_CALCADA = [(RNG.uniform(-85, 85), RNG.choice([56.5, 57.5, 72.5, 73.5]), RNG.uniform(0.25, 0.5), RNG.uniform(0.006, 0.012)) for _ in range(30)]
indice = []
for piso in pisos:
    cel, r0, r1, borda = PARAM[piso["tipo"]]
    x0, x1, z0, z1 = piso["x0"], piso["x1"], piso["z0"], piso["z1"]
    if piso["tipo"] == "grama" and x1 - x0 > 300:        # grama do mundo: detalhe só na área da cidade
        x0, x1, z0, z1 = -115.0, 115.0, -130.0, 125.0
    nx = int(round((x1 - x0) / cel)) + 1; nz = int(round((z1 - z0) / cel)) + 1
    xs = np.linspace(x0, x1, nx); zs = np.linspace(z0, z1, nz)
    # distância a obstáculos numa grade fina (0,1 m) e reamostrada
    fino = 0.1
    fx = np.arange(x0, x1 + fino, fino); fz = np.arange(z0, z1 + fino, fino)
    occ = raster_obstaculos(piso, fx, fz, 0.0)
    dist = ndimage.distance_transform_edt(~occ) * fino if occ.any() else np.full(occ.shape, 99.0)
    ii = np.clip(np.round((zs - z0) / fino).astype(int), 0, len(fz) - 1); jj = np.clip(np.round((xs - x0) / fino).astype(int), 0, len(fx) - 1)
    D = dist[np.ix_(ii, jj)]; OC = occ[np.ix_(ii, jj)]
    X, Z = np.meshgrid(xs, zs)
    dborda = np.minimum.reduce([X - x0, x1 - X, Z - z0, z1 - Z])
    mask = sst(r0, r1, D) * sst(0.0, borda, dborda)
    H = relevo(piso["tipo"], X, Z, piso) * mask
    mundo = piso["tipo"] == "grama" and piso["x1"] - piso["x0"] > 300
    # limite de afundamento: no nível da rua a colisão geral é rebaixada 6 cm; nos patamares a caixa fica 2 cm abaixo do piso
    H = np.maximum(H, (-0.12 if mundo else -0.03) if piso["y"] < 0.5 else -0.015)
    if piso["tipo"] == "grama":
        # pegada das construções: a grama não entra na loja nem sobe pela parede
        H = np.where(OC, np.nan, H)
    H = H.astype(np.float32)
    nome = f"{piso['tipo']}_{piso['no']}"
    with open(os.path.join(SAIDA, nome + ".bytes"), "wb") as f:
        f.write(H.tobytes(order="C"))
    val = H[~np.isnan(H)]
    if val.size == 0: val = np.array([0.0], np.float32)
    info = dict(nome=nome, no=piso["no"], tipo=piso["tipo"], y=piso["y"], x0=x0, z0=z0, cel=cel, nx=nx, nz=nz,
                x0orig=piso["x0"], x1orig=piso["x1"], z0orig=piso["z0"], z1orig=piso["z1"],
                hmin=float(val.min()), hmax=float(val.max()), vertices=int((~np.isnan(H)).sum()))
    indice.append(info)
    print(f"{nome:40s} {piso['tipo']:8s} y={piso['y']:.2f} grade {nx}x{nz} rel [{info['hmin']*100:+.1f},{info['hmax']*100:+.1f}] cm  verts {info['vertices']}")
    # prévia (mapa de altura) para conferência
    try:
        from PIL import Image
        v = np.nan_to_num(H, nan=0.0); s = max(1e-4, np.abs(v).max())
        img = ((v / s) * 0.5 + 0.5) * 255
        rgb = np.stack([img, img, img], -1).astype(np.uint8); rgb[np.isnan(H)] = (200, 60, 60)
        Image.fromarray(rgb[::-1]).save(os.path.join(RAIZ, "production", "qa", f"chao_{nome}.png"))
    except Exception as ex:
        print("prévia", ex)
json.dump(dict(pisos=indice), open(os.path.join(SAIDA, "indice.json"), "w", encoding="utf-8"), indent=1)
print("OK", len(indice))
