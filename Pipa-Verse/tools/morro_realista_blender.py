# Refaz o morro (toda a grama) de Reelo City como UMA encosta contínua e realista, no Blender aberto (via tools/bl.sh).
# Pedido do Eduardo (02/10): "refaça todo esse morro pra ele ficar mais realista possível" — aguardar aprovação depois.
# Coordenadas Blender (X, Y, Z) = Unity (x, z, y). Fundo/morro = Y negativo. O bloco de pedra (calçada do bairro) fica como está.
# Saída: coleção "Morro" (malha 0,5 m no miolo X ±160 / Y −240..136 + anel externo 2 m até ±450), grama antiga vai para
# "Grama_antiga" (excluída). Campo de altura salvo em cenarios/novo_mapa/morro_altura.npy (grade 0,5 m, −450..450).
import bpy, os, time, numpy as np
from mathutils import Vector

T0 = time.time()
RAIZ = r"D:\Pipa Verse\Pipa-Verse"
SAIDA_NPY = os.path.join(RAIZ, "cenarios", "novo_mapa", "morro_altura.npy")
BLOCO = "inst24_1_tri_pedra_fff4e0_1_1_n"
SEED = 20261002

# ------------------------------------------------------------------ ruído (Perlin 2D vetorizado)
_P = {}
def perm(seed):
    if seed not in _P:
        p = np.random.default_rng(SEED + seed).permutation(256).astype(np.int64); _P[seed] = np.concatenate([p, p])
    return _P[seed]
_GX = np.array([1, -1, 1, -1, 1, -1, 0, 0], dtype=np.float32); _GY = np.array([1, 1, -1, -1, 0, 0, 1, -1], dtype=np.float32)
def perlin(x, y, seed=0):
    P = perm(seed)
    xi = np.floor(x).astype(np.int64); yi = np.floor(y).astype(np.int64)
    xf = (x - xi).astype(np.float32); yf = (y - yi).astype(np.float32)
    u = xf * xf * xf * (xf * (xf * 6 - 15) + 10); v = yf * yf * yf * (yf * (yf * 6 - 15) + 10)
    xi &= 255; yi &= 255
    def g(h, dx, dy):
        h = h & 7; return _GX[h] * dx + _GY[h] * dy
    aa = P[P[xi] + yi]; ab = P[P[xi] + yi + 1]; ba = P[P[xi + 1] + yi]; bb = P[P[xi + 1] + yi + 1]
    n0 = g(aa, xf, yf) + u * (g(ba, xf - 1, yf) - g(aa, xf, yf))
    n1 = g(ab, xf, yf - 1) + u * (g(bb, xf - 1, yf - 1) - g(ab, xf, yf - 1))
    return (n0 + v * (n1 - n0)) * 0.75
def fbm(x, y, escala, oitavas=5, seed=0, lac=2.0, ganho=0.5):
    t = np.zeros(np.broadcast(x, y).shape, dtype=np.float32); amp = 1.0; f = 1.0 / escala; soma = 0.0
    for o in range(oitavas):
        t += amp * perlin(x * f + 31.7 * o, y * f - 17.3 * o, seed * 7 + o); soma += amp; amp *= ganho; f *= lac
    return t / soma
def ridged(x, y, escala, oitavas=4, seed=0):
    t = np.zeros(np.broadcast(x, y).shape, dtype=np.float32); amp = 1.0; f = 1.0 / escala; soma = 0.0
    for o in range(oitavas):
        n = 1.0 - np.abs(perlin(x * f + 11.1 * o, y * f + 5.5 * o, seed * 7 + 40 + o)); t += amp * n * n; soma += amp; amp *= 0.5; f *= 2.1
    return t / soma
def sst(a, b, x):
    k = np.clip((x - a) / (b - a), 0.0, 1.0); return k * k * (3 - 2 * k)
def blur3(h, n=1):
    for _ in range(n):
        p = np.pad(h, 1, mode="edge")
        h = (p[1:-1, 1:-1] * 4 + (p[:-2, 1:-1] + p[2:, 1:-1] + p[1:-1, :-2] + p[1:-1, 2:]) * 2 + p[:-2, :-2] + p[:-2, 2:] + p[2:, :-2] + p[2:, 2:]) / 16.0
    return h

# ------------------------------------------------------------------ grade 1 m (forma) ------------------------------
L = 450; CEL = 1.0
xs1 = np.arange(-L, L + 0.001, CEL, dtype=np.float32); ys1 = xs1.copy()
X1, Y1 = np.meshgrid(xs1, ys1)                      # [j (Y), i (X)]

# perfil ao longo de Y (Y negativo = fundo). Trechos: frente plana, bairro em rampa suave, encosta em S, cume arredondado.
def perfil(Y):
    h = np.full_like(Y, 0.4)
    # bairro: Y 43 -> -110 : 0.6 -> 13 (levemente côncavo, mais suave na frente)
    t = np.clip((43 - Y) / 153.0, 0, 1); h = np.where(Y < 43, 0.6 + 12.4 * t ** 1.15, h)
    h = np.where((Y >= 43) & (Y < 80), 0.4 + 0.2 * sst(80, 43, Y), h)
    # encosta: Y -110 -> -240 : 13 -> 85 em S (pé côncavo, meio ~35°, ombro convexo)
    t = np.clip((-110 - Y) / 130.0, 0, 1); s = t * t * (3 - 2 * t)
    h = np.where(Y < -110, 13 + 72 * (0.55 * s + 0.45 * t ** 1.3), h)
    # cume: -240 -> -340 : 85 -> 102 ; depois desce devagar a 92 em -450
    t = np.clip((-240 - Y) / 100.0, 0, 1); h = np.where(Y < -240, 85 + 17 * (1 - (1 - t) ** 2), h)
    t = np.clip((-340 - Y) / 110.0, 0, 1); h = np.where(Y < -340, 102 - 10 * t * t, h)
    return h.astype(np.float32)

print("forma..."); t_ = time.time()
base = perfil(Y1)
t_hill = sst(-100, -170, Y1)                       # 0 no bairro, 1 na encosta cheia
lat = 0.42 + 0.58 * np.exp(-((X1 + 40) / 235.0) ** 2)   # morro em domo: cai para os lados, nao e um muro
hill_part = np.clip(base - 13.0, 0, None)
H = 13.0 + hill_part * lat
H = np.where(base < 13.0, base, H).astype(np.float32)
# laterais do bairro (|X| grande) descem e ondulam: o bairro esta num espigao
lat_b = 0.55 + 0.45 * np.exp(-(X1 / 210.0) ** 2)
H = np.where(base < 13.0, 0.4 + (base - 0.4) * lat_b, H)
H += (2.5 * fbm(X1, Y1, 120.0, 3, seed=2)) * (1 - np.exp(-(X1 / 150.0) ** 2)) * sst(60, -20, Y1) * (1 - t_hill)
# esporoes (narizes) e ravinas: padrao de cristas descendo a encosta, sinuoso, amplitude cresce com a altura
Xw = X1 + 22.0 * fbm(X1 + 77, Y1, 160.0, 3, seed=1)
crista = ridged(Xw, Y1 * 0.22, 85.0, 3, seed=14)           # 0..1, cristas estreitas
esp = (crista - 0.45) * 2.0
H += esp * (9.0 * t_hill + 1.0 * sst(43, -60, Y1))
# duas grotas principais, serpenteando, flanqueando o espigao do bairro
for xc0, w, prof, fase, seed in ((-122.0, 17.0, 8.0, 0.7, 3), (132.0, 15.0, 6.5, 2.1, 4)):
    xc = xc0 + 30.0 * np.sin(Y1 / 80.0 + fase) + 12.0 * fbm(X1 * 0 + 1, Y1, 60.0, 3, seed=seed)
    H -= prof * t_hill * np.exp(-((X1 - xc) / w) ** 2)
# segundo e terceiro morros ao fundo (horizonte com selas, nao uma linha reta)
H += 48.0 * np.exp(-(((X1 - 330) / 150.0) ** 2 + ((Y1 + 390) / 130.0) ** 2))
H += 36.0 * np.exp(-(((X1 + 390) / 130.0) ** 2 + ((Y1 + 430) / 120.0) ** 2))
H -= 10.0 * np.exp(-(((X1 - 150) / 90.0) ** 2 + ((Y1 + 420) / 90.0) ** 2)) * sst(-300, -380, Y1)   # sela
# meso: fBm com dobra de dominio
qx = fbm(X1, Y1, 140.0, 3, seed=5); qy = fbm(X1 + 300, Y1 - 300, 140.0, 3, seed=6)
meso = fbm(X1 + 45 * qx, Y1 + 45 * qy, 55.0, 6, seed=7)
H += meso * (3.0 * t_hill + 0.45)
H += ridged(X1 + 20 * qx, Y1 + 20 * qy, 38.0, 4, seed=8) * 1.8 * t_hill ** 2
H += 0.45 * t_hill * fbm(X1, Y1, 9.0, 3, seed=13)            # torroes/pedras (compartilhado miolo+anel)
# frente (alem da rua) quase plana
H = np.where(Y1 > 80, 0.4 + 0.35 * fbm(X1, Y1, 30.0, 3, seed=9), H)
rua = (Y1 > 50) & (Y1 <= 80)
H = np.where(rua, -0.06 + 0.04 * fbm(X1, Y1, 12.0, 2, seed=10), H)              # rua/calcadas originais ficam a mostra
H = np.where(Y1 > 80, -0.06 + (H + 0.06) * sst(80, 104, Y1), H)                   # frente sobe devagar a partir da calcada
print(f"  forma ok {time.time()-t_:.1f}s  H[{H.min():.1f},{H.max():.1f}]")

# ------------------------------------------------------------------ erosão: drenagem (acumulação de fluxo) ---------
print("erosão..."); t_ = time.time()
mask = t_hill > 0.03
nj, ni = H.shape
Hp = np.pad(H, 1, mode="edge")
melhor = np.full(H.shape, -1, dtype=np.int64); melhor_q = np.zeros(H.shape, dtype=np.float32)
for dj, di, dist in ((-1,0,1),(1,0,1),(0,-1,1),(0,1,1),(-1,-1,1.414),(-1,1,1.414),(1,-1,1.414),(1,1,1.414)):
    hn = Hp[1 + dj: 1 + dj + nj, 1 + di: 1 + di + ni]
    q = (H - hn) / dist
    jj = np.clip(np.arange(nj) + dj, 0, nj - 1)[:, None]; ii = np.clip(np.arange(ni) + di, 0, ni - 1)[None, :]
    cand = (jj * ni + ii)
    upd = q > melhor_q
    melhor = np.where(upd, cand, melhor); melhor_q = np.where(upd, q, melhor_q)
ordem = np.argsort(-H.ravel(), kind="stable")
recv = melhor.ravel().tolist(); acc = [1.0] * (nj * ni); mk = mask.ravel().tolist()
for c in ordem.tolist():
    r = recv[c]
    if r >= 0 and mk[c]: acc[r] += acc[c]
acc = np.array(acc, dtype=np.float32).reshape(nj, ni)
canal = np.clip((np.log1p(acc) - np.log1p(120.0)) / (np.log1p(6000.0) - np.log1p(120.0)), 0, 1)
carve = (canal ** 1.4) * 2.4 * t_hill
carve = blur3(carve, 4)
H -= carve
# erosão térmica (talude ~38°) só na encosta
tal = np.tan(np.radians(38.0)) * CEL
for it in range(22):
    Hp = np.pad(H, 1, mode="edge"); dH = np.zeros_like(H)
    for dj, di, dist in ((-1,0,1),(1,0,1),(0,-1,1),(0,1,1)):
        hn = Hp[1 + dj: 1 + dj + nj, 1 + di: 1 + di + ni]
        ex = (H - hn) - tal * dist
        mv = np.where(ex > 0, ex * 0.18, 0.0).astype(np.float32) * mask
        dH -= mv
        dH[max(dj,0):nj+min(dj,0), max(di,0):ni+min(di,0)] += mv[max(-dj,0):nj+min(-dj,0), max(-di,0):ni+min(-di,0)]
    H += dH
H = blur3(H, 1)
print(f"  erosão ok {time.time()-t_:.1f}s  acc max {acc.max():.0f}")

# ------------------------------------------------------------------ 0,5 m: reamostra + micro relevo --------------
print("micro..."); t_ = time.time()
CEL2 = 0.5
xs2 = np.arange(-L, L + 0.001, CEL2, dtype=np.float32); ys2 = xs2.copy()
# bilinear: as amostras de 1 m coincidem com índices pares
H2 = np.empty((len(ys2), len(xs2)), dtype=np.float32)
H2[::2, ::2] = H
H2[::2, 1::2] = 0.5 * (H[:, :-1] + H[:, 1:])
H2[1::2, ::2] = 0.5 * (H[:-1, :] + H[1:, :])
H2[1::2, 1::2] = 0.25 * (H[:-1, :-1] + H[:-1, 1:] + H[1:, :-1] + H[1:, 1:])
X2, Y2 = np.meshgrid(xs2, ys2)
t_hill2 = sst(-100, -170, Y2)
micro = 0.09 * fbm(X2, Y2, 3.2, 3, seed=11) + 0.035 * fbm(X2, Y2, 0.9, 2, seed=12)
micro = np.where((Y2 > 50) & (Y2 < 80), micro * 0.15, micro)           # faixa da rua, quase lisa
# some perto da borda do miolo (X +-160, Y -240/136) para a emenda com o anel ser invisivel
dborda = np.minimum(np.minimum(X2 + 160, 160 - X2), np.minimum(Y2 + 240, 136 - Y2))
fade = sst(0.0, 8.0, dborda)
H2 += micro * fade
print(f"  micro ok {time.time()-t_:.1f}s")

# ------------------------------------------------------------------ chão ORIGINAL debaixo da cidade (02/10, 16h30) ----
# A cidade foi construída para o chão original (cada casa/vaso/escada bate com ele). Dentro de X ±150 / Y > -118 o chão
# volta a ser o original (grama exportada em chao.bin); o morro novo fica atrás (Y < -135) e nos lados, com emenda suave.
print("chao original..."); t_ = time.time()
import json, struct
from mathutils.bvhtree import BVHTree
CH = json.load(open(os.path.join(RAIZ, "tools", "mapa_blender", "chao.json"), encoding="utf-8-sig"))
arvores = []; temps = []
with open(os.path.join(RAIZ, "tools", "mapa_blender", "chao.bin"), "rb") as fh:
    for info in CH["objetos"]:
        nome = info["nome"].split("/")[-1]
        if not (nome.startswith("grama_obj2_") or nome == "encosta_tapada"): continue
        fh.seek(info["pos"]); nv, nt, temuv = struct.unpack("<iii", fh.read(12))
        V = np.frombuffer(fh.read(nv * 12), dtype=np.float32).reshape(-1, 3)
        if temuv: fh.read(nv * 8)
        T = np.frombuffer(fh.read(nt * 12), dtype=np.int32)
        Vb = np.empty_like(V); Vb[:, 0] = V[:, 0]; Vb[:, 1] = V[:, 2]; Vb[:, 2] = V[:, 1]
        me = bpy.data.meshes.new("tmp_" + nome); me.vertices.add(nv); me.vertices.foreach_set("co", Vb.ravel())
        me.loops.add(nt * 3); me.loops.foreach_set("vertex_index", T); me.polygons.add(nt)
        me.polygons.foreach_set("loop_start", np.arange(0, nt * 3, 3, dtype=np.int32)); me.update()
        ob = bpy.data.objects.new("tmp_" + nome, me); bpy.context.scene.collection.objects.link(ob); temps.append(ob)
dg0 = bpy.context.evaluated_depsgraph_get()
for ob in temps: arvores.append(BVHTree.FromObject(ob, dg0))
Hold = np.full(H2.shape, np.nan, dtype=np.float32)
ia, ib = int((-162 + L) / CEL2), int((162 + L) / CEL2); ja, jb = int((-142 + L) / CEL2), int((138 + L) / CEL2)
for j in range(ja, jb + 1):
    y = ys2[j]
    for i in range(ia, ib + 1):
        melhor = None
        for t in arvores:
            h = t.ray_cast(Vector((xs2[i], y, 500.0)), Vector((0, 0, -1)))
            if h[0] is not None and (melhor is None or h[0].z > melhor): melhor = h[0].z
        if melhor is not None: Hold[j, i] = melhor
for ob in temps: bpy.data.objects.remove(ob)
for me in [m for m in bpy.data.meshes if m.name.startswith("tmp_") and m.users == 0]: bpy.data.meshes.remove(me)
wy = sst(-135.0, -118.0, Y2); wx = sst(160.0, 150.0, np.abs(X2))
w = np.where(np.isnan(Hold), 0.0, wy * wx)
H2 = np.where(np.isnan(Hold), H2, w * np.nan_to_num(Hold) + (1 - w) * H2).astype(np.float32)
print(f"  chao original ok {time.time()-t_:.1f}s  ({(w > 0.99).sum()} células 100% originais)")

# ------------------------------------------------------------------ chão no pé de cada casa (02/10 16h40) --------------
# Eduardo: "morros invadindo os blocos dos prédios". Dentro da planta de cada casa (blocos de colisão da unidade, só os que
# apoiam no pé) + 1 m, o chão fica na altura do pé; de 1 a 7 m emenda suave. Vale subir ou descer: casa nunca no ar, chão nunca na parede.
print("casas..."); t_ = time.time()
import math
_B = {b["n"]: b for b in json.load(open(os.path.join(RAIZ, "tools", "blocos_colisao.json"), encoding="utf-8-sig"))}
_casas = bpy.data.collections.get("Casas"); n_casas = 0; n_cel = 0
if _casas:
    for _col in _casas.children:
        _e = next((o for o in _col.objects if o.type == 'EMPTY'), None)
        if not _e or not _e.get("blocos"): continue
        _bl = [_B[b] for b in _e["blocos"].split(",") if b in _B]
        if not _bl: continue
        _piso = min(b["y"] - b["sy"] / 2 for b in _bl)
        _pe = [b for b in _bl if b["y"] - b["sy"] / 2 < _piso + 0.3]
        _dist = None; _i0 = _i1 = _j0 = _j1 = None
        for b in _pe:
            r = math.hypot(b["sx"], b["sz"]) / 2 + 8
            i0, i1 = max(0, int((b["x"] - r + L) / CEL2)), min(len(xs2) - 1, int((b["x"] + r + L) / CEL2))
            j0, j1 = max(0, int((b["z"] - r + L) / CEL2)), min(len(ys2) - 1, int((b["z"] + r + L) / CEL2))
            if _i0 is None: _i0, _i1, _j0, _j1 = i0, i1, j0, j1
            else: _i0, _i1, _j0, _j1 = min(_i0, i0), max(_i1, i1), min(_j0, j0), max(_j1, j1)
        Xc = X2[_j0:_j1 + 1, _i0:_i1 + 1]; Yc = Y2[_j0:_j1 + 1, _i0:_i1 + 1]
        dmin = np.full(Xc.shape, 1e9, dtype=np.float32)
        for b in _pe:
            a = math.radians(b["yaw"]); dx = Xc - b["x"]; dz = Yc - b["z"]
            lx = dx * math.cos(a) - dz * math.sin(a); lz = dx * math.sin(a) + dz * math.cos(a)
            d = np.hypot(np.maximum(np.abs(lx) - b["sx"] / 2, 0), np.maximum(np.abs(lz) - b["sz"] / 2, 0))
            dmin = np.minimum(dmin, d)
        t = sst(1.0, 7.0, dmin)
        bloco_cel = H2[_j0:_j1 + 1, _i0:_i1 + 1]
        novo_h = (_piso + 0.02) * (1 - t) + bloco_cel * t
        sel = dmin < 7.0
        bloco_cel[sel] = novo_h[sel]; n_cel += int(sel.sum()); n_casas += 1
print(f"  casas ok {time.time()-t_:.1f}s  ({n_casas} casas, {n_cel} células ajustadas)")

# ------------------------------------------------------------------ bloco da calçada do bairro (fica como está) -----
print("bloco..."); t_ = time.time()
dg = bpy.context.evaluated_depsgraph_get(); sc = bpy.context.scene
bl = bpy.data.objects[BLOCO]
_hv = {ob.name: ob.hide_viewport for ob in bpy.data.objects}
for ob in bpy.data.objects: ob.hide_viewport = (ob.name != BLOCO)   # só o bloco recebe os raios
dg.update()
bb = [bl.matrix_world @ Vector(v) for v in bl.bound_box]
bx0, bx1 = min(v.x for v in bb), max(v.x for v in bb); by0, by1 = min(v.y for v in bb), max(v.y for v in bb)
i0 = int((bx0 + L) / CEL2) - 24; i1 = int((bx1 + L) / CEL2) + 25; j0 = int((by0 + L) / CEL2) - 24; j1 = int((by1 + L) / CEL2) + 25
topo = np.full(H2.shape, np.nan, dtype=np.float32)
for j in range(j0, j1 + 1):
    for i in range(i0, i1 + 1):
        hit, loc, nrm, fi, ob, m = sc.ray_cast(dg, Vector((xs2[i], ys2[j], 400.0)), Vector((0, 0, -1)))
        if not hit: hit, loc, nrm, fi, ob, m = sc.ray_cast(dg, Vector((xs2[i] + 0.013, ys2[j] + 0.017, 400.0)), Vector((0, 0, -1)))
        if hit: topo[j, i] = loc.z
for ob in bpy.data.objects: ob.hide_viewport = _hv.get(ob.name, False)
pegada = ~np.isnan(topo)
# altura do topo mais próximo, propagada até 12 m para fora
near = topo.copy()
for _ in range(34):
    p = np.pad(near, 1, mode="edge"); viz = np.stack([p[:-2,1:-1], p[2:,1:-1], p[1:-1,:-2], p[1:-1,2:], p[:-2,:-2], p[:-2,2:], p[2:,:-2], p[2:,2:]])
    cand = np.nanmin(np.where(np.isnan(viz), np.inf, viz), axis=0); cand = np.where(np.isinf(cand), np.nan, cand)
    near = np.where(np.isnan(near), cand, near)
# distancia euclidiana aproximada (chanfro 1 / 1.414) ate a pegada, em metros
dist = np.where(pegada, 0.0, 1e9).astype(np.float32)
for _ in range(3):
    for dj, di, dd in ((0,1,.5),(0,-1,.5),(1,0,.5),(-1,0,.5),(1,1,.707),(1,-1,.707),(-1,1,.707),(-1,-1,.707)):
        p = np.pad(dist, 1, mode="edge"); viz = p[1 + dj:1 + dj + dist.shape[0], 1 + di:1 + di + dist.shape[1]] + dd
        dist = np.minimum(dist, viz)
    # propaga em blocos maiores (iteracao por passos de 4 celulas) para alcancar 14 m
    for k in (2, 4, 8, 16):
        for dj, di in ((0,k),(0,-k),(k,0),(-k,0)):
            p = np.pad(dist, k, mode="edge"); viz = p[k + dj:k + dj + dist.shape[0], k + di:k + di + dist.shape[1]] + k * 0.5
            dist = np.minimum(dist, viz)
RB = 14.0
banda = (~pegada) & (dist < RB)
tband = np.clip(dist / RB, 0, 1)
lim = near + 5.0 * tband ** 1.6
lim = np.where(np.isnan(lim), H2, lim)
H2b = np.where(banda, np.minimum(H2, lim), H2)
H2b = np.where(pegada, np.minimum(H2b, topo - 0.3), H2b)
# suaviza so na banda (duas passadas) para nao ficar serrilhado nem com gola dura
suave = blur3(H2b, 2)
H2 = np.where(banda & (dist < RB - 1.0), suave, H2b)
H2 = np.where(banda, np.minimum(H2, lim), H2)
H2 = np.where(pegada, np.minimum(H2, topo - 0.3), H2)
perto = dist < RB
H2[perto] = np.maximum(H2[perto], 0.12)                                 # nada abaixo da base do bloco (z=0)
print(f"  bloco ok {time.time()-t_:.1f}s  pegada={pegada.sum()} células; topo [{np.nanmin(topo):.1f},{np.nanmax(topo):.1f}]")

# ------------------------------------------------------------------ malhas ----------------------------------------
np.save(SAIDA_NPY, H2)
def malha(nome, V, F, col):
    me = bpy.data.meshes.new(nome)
    me.vertices.add(len(V)); me.vertices.foreach_set("co", V.astype(np.float32).ravel())
    me.loops.add(len(F) * 3); me.loops.foreach_set("vertex_index", F.astype(np.int32).ravel())
    me.polygons.add(len(F)); me.polygons.foreach_set("loop_start", np.arange(0, len(F) * 3, 3, dtype=np.int32))
    me.polygons.foreach_set("use_smooth", np.ones(len(F), dtype=bool))
    mat = bpy.data.materials.get("tri_grama_ffffff_1_1_n")
    if mat is None:
        mat = bpy.data.materials.new("grama"); mat.diffuse_color = (0.33, 0.42, 0.18, 1)
    me.materials.append(mat)
    me.update(); me.validate(clean_customdata=False)
    ob = bpy.data.objects.new(nome, me); col.objects.link(ob); return ob
def grade_faces(nx, ny, usar=None):
    a = np.arange(nx - 1); b = np.arange(ny - 1)
    A, B = np.meshgrid(a, b)
    if usar is not None:
        A = A[usar]; B = B[usar]
    A = A.ravel(); B = B.ravel()
    v00 = B * nx + A; v10 = v00 + 1; v01 = v00 + nx; v11 = v01 + 1
    # dois triângulos por célula, normal para +Z (X direita, Y cima => anti-horário)
    F = np.concatenate([np.stack([v00, v10, v11], 1), np.stack([v00, v11, v01], 1)], 0)
    return F

print("malhas..."); t_ = time.time()
# grama antiga -> coleção excluída
ant = bpy.data.collections.get("Grama_antiga") or bpy.data.collections.new("Grama_antiga")
if ant.name not in sc.collection.children: sc.collection.children.link(ant)
for ob in list(bpy.data.objects):
    if ob.name == BLOCO: continue
    if ob.type == 'MESH' and ob.parent is None and ("grama" in ob.name or "anel" in ob.name or "encosta" in ob.name) and not ob.name.startswith("Morro"):
        for c in list(ob.users_collection): c.objects.unlink(ob)
        ant.objects.link(ob)
for lc in bpy.context.view_layer.layer_collection.children:
    if lc.name == "Grama_antiga": lc.exclude = True
morro = bpy.data.collections.get("Morro") or bpy.data.collections.new("Morro")
if morro.name not in sc.collection.children: sc.collection.children.link(morro)
for ob in list(morro.objects): bpy.data.objects.remove(ob)
# miolo 0,5 m: X -160..160, Y -240..136 (índices múltiplos de 4 => coincide com o anel de 2 m)
I0, I1 = int((-160 + L) / CEL2), int((160 + L) / CEL2); J0, J1 = int((-240 + L) / CEL2), int((136 + L) / CEL2)
Hm = H2[J0:J1 + 1, I0:I1 + 1].copy()
# bordas do miolo = interpolação linear entre as amostras de 2 m (mesma superfície do anel)
def linear4(v):
    out = v.copy(); n = len(v)
    for k in range(n):
        b = (k // 4) * 4; f = (k % 4) / 4.0
        if b + 4 < n: out[k] = v[b] * (1 - f) + v[b + 4] * f
    return out
Hm[0, :] = linear4(Hm[0, :]); Hm[-1, :] = linear4(Hm[-1, :]); Hm[:, 0] = linear4(Hm[:, 0]); Hm[:, -1] = linear4(Hm[:, -1])
Xm, Ym = np.meshgrid(xs2[I0:I1 + 1], ys2[J0:J1 + 1])
V = np.stack([Xm.ravel(), Ym.ravel(), Hm.ravel()], 1)
F = grade_faces(Xm.shape[1], Xm.shape[0])
ob_m = malha("Morro_miolo", V, F, morro)
# anel 2 m: amostras [::4]
Ha = H2[::4, ::4]; Xa, Ya = np.meshgrid(xs2[::4], ys2[::4])
na_x, na_y = Xa.shape[1], Xa.shape[0]
a0, a1, b0, b1 = I0 // 4, I1 // 4, J0 // 4, J1 // 4
A, B = np.meshgrid(np.arange(na_x - 1), np.arange(na_y - 1))
usar = ~((A >= a0) & (A < a1) & (B >= b0) & (B < b1))
F = grade_faces(na_x, na_y, usar)
usados = np.unique(F); remap = np.full(na_x * na_y, -1, dtype=np.int64); remap[usados] = np.arange(len(usados))
V = np.stack([Xa.ravel()[usados], Ya.ravel()[usados], Ha.ravel()[usados]], 1)
ob_a = malha("Morro_anel", V, remap[F], morro)
print(f"  malhas ok {time.time()-t_:.1f}s  miolo v={len(ob_m.data.vertices)} f={len(ob_m.data.polygons)}  anel v={len(ob_a.data.vertices)} f={len(ob_a.data.polygons)}")

# vista + salvar
w = bpy.context.window_manager.windows[0]
a = [x for x in w.screen.areas if x.type == 'VIEW_3D'][0]; sp = a.spaces.active
sp.shading.type = 'SOLID'; sp.shading.color_type = 'MATERIAL'; sp.shading.light = 'STUDIO'; sp.shading.show_shadows = False; sp.shading.show_cavity = False
rv = sp.region_3d; rv.view_location = Vector((0, -60, 20)); rv.view_distance = 330
rv.view_rotation = Vector((0.25, -0.75, 0.6)).normalized().to_track_quat('Z', 'Y')
bpy.ops.wm.save_mainfile()
print(f"TOTAL {time.time()-T0:.1f}s  H2[{H2.min():.2f},{H2.max():.2f}]")
