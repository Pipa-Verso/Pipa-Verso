# Corrige pesos da CAMISETA (11/10): gola/alto do ombro que estavam presos 100% na cabeça voltam ao tronco (preenchimento
# harmônico pelos vizinhos), e a axila/ombro ganha transição mais larga (alisamento só ali). Guarda os pesos antigos em .npz.
import bpy, numpy as np
M = bpy.data.objects["Digo_novo_malha"]; me = M.data; nv = len(me.vertices)
ITER_AX = globals().get("ITER_AX", 0)
co = np.empty(nv * 3); me.vertices.foreach_get("co", co); co = co.reshape(-1, 3); W_ = np.array(M.matrix_world); co = co @ W_[:3, :3].T + W_[:3, 3]
import os
ARQ = r"D:/Pipa Verse/Pipa-Verse/tools/digo_novo/pesos_antes_axila.npz"
if os.path.exists(ARQ):                                   # sempre parte dos pesos ORIGINAIS guardados
    d = np.load(ARQ); W = d["W"].copy(); nomes = list(d["nomes"]); assert nomes == [g.name for g in M.vertex_groups]
else:
    nomes = [g.name for g in M.vertex_groups]; W = np.zeros((nv, len(nomes)))
    for v in me.vertices:
        for g in v.groups: W[v.index, g.group] = g.weight
    np.savez(ARQ, W=W, nomes=np.array(nomes))
W0 = W.copy()
W /= np.maximum(W.sum(1, keepdims=True), 1e-9)
img = bpy.data.images["Image_0"]; Wd, Hd = img.size; px = np.empty(Wd * Hd * 4, np.float32); img.pixels.foreach_get(px); px = px.reshape(Hd, Wd, 4)
uvl = np.empty(len(me.loops) * 2); me.uv_layers.active.data.foreach_get("uv", uvl); uvl = uvl.reshape(-1, 2)
lv = np.empty(len(me.loops), np.int64); me.loops.foreach_get("vertex_index", lv); uvv = np.zeros((nv, 2)); uvv[lv] = uvl
rgb = px[np.clip((uvv[:, 1] % 1) * Hd, 0, Hd - 1).astype(int), np.clip((uvv[:, 0] % 1) * Wd, 0, Wd - 1).astype(int), :3]
verm = (rgb[:, 0] > 0.25) & (rgb[:, 0] > 2 * rgb[:, 1])
# grafo da superfície com as costuras soldadas
chv = np.round(co / 1e-5).astype(np.int64); _, no = np.unique(chv, axis=0, return_inverse=True); no = no.ravel(); nn = no.max() + 1
ed = np.empty(len(me.edges) * 2, dtype=np.int64); me.edges.foreach_get("vertices", ed); ed = no[ed.reshape(-1, 2)]
ed = ed[ed[:, 0] != ed[:, 1]]; ed = np.unique(np.sort(ed, 1), axis=0)
cnt = np.bincount(no, minlength=nn).astype(float)
Wn = np.zeros((nn, W.shape[1])); np.add.at(Wn, no, W); Wn /= cnt[:, None]
grau = np.bincount(ed.ravel(), minlength=nn).astype(float); grau[grau == 0] = 1
def nodal(mask):
    m = np.zeros(nn); np.add.at(m, no, mask.astype(float)); return m / cnt > 0.5
def media():
    sm = np.zeros_like(Wn); np.add.at(sm, ed[:, 0], Wn[ed[:, 1]]); np.add.at(sm, ed[:, 1], Wn[ed[:, 0]]); return sm / grau[:, None]
h = nomes.index("Head"); z = co[:, 2]; ax = np.abs(co[:, 0])
# 1) camiseta presa na cabeça → preenchimento pelos vizinhos (os outros ficam fixos)
solta = nodal(verm & (W[:, h] > 0.3) & (z < 1.34))
Wn[solta] = 0
for _ in range(400):
    Wn[solta] = media()[solta]
print("vértices da camiseta soltos da cabeça:", int(solta[no].sum()))
# 2) ombro/axila: transição mais larga
reg = nodal(verm & (ax > 0.10) & (ax < 0.40) & (z > 0.92) & (z < 1.32))
for _ in range(ITER_AX):
    Wn[reg] = 0.5 * Wn[reg] + 0.5 * media()[reg]
print("nós alisados na axila/ombro:", int(reg.sum()), "iterações", ITER_AX)
Wv = Wn[no]
# 3) lateral do TRONCO abaixo da axila não segue o braço (era a "asa"): peso do braço some para baixo da axila
XA = globals().get("XA", 0.235); Z0, Z1 = globals().get("ZF", (1.02, 1.12))
for lado, sx in (("Left", 1), ("Right", -1)):
    ia = nomes.index(f"{lado}Arm"); x_ = co[:, 0] * sx
    tronco = verm & (x_ > 0.08) & (x_ < XA) & (z < Z1)
    f = np.clip((z - Z0) / (Z1 - Z0), 0, 1) ** 2
    tira = Wv[:, ia] * (1 - f) * tronco
    Wv[:, ia] -= tira
    alvo = [nomes.index(n) for n in ("Spine2", "Spine1")]
    base = Wv[:, alvo]; sb = base.sum(1, keepdims=True)
    parte = np.where(sb > 1e-6, base / np.maximum(sb, 1e-9), np.array([[1.0, 0.0]]))
    Wv[:, alvo] += parte * tira[:, None]
    print(lado, "vértices do tronco tirados do braço:", int((tira > 0.01).sum()))
Wv[Wv < 0.005] = 0; Wv /= np.maximum(Wv.sum(1, keepdims=True), 1e-9)
W_atual = np.zeros_like(W)
for v in me.vertices:
    for g in v.groups: W_atual[v.index, g.group] = g.weight
mud = (np.abs(Wv - W_atual).max(1) > 1e-4)
idx_m = np.nonzero(mud)[0].tolist(); print("vértices com peso alterado:", len(idx_m))
for k, n in enumerate(nomes):
    g = M.vertex_groups[n]; g.remove(idx_m); w = Wv[idx_m, k]; sel = w > 0
    ids = np.array(idx_m)[sel]; ws = np.round(w[sel], 3)
    for val in np.unique(ws): g.add(ids[ws == val].tolist(), float(val), 'REPLACE')
M.data.update(); print("pronto")
