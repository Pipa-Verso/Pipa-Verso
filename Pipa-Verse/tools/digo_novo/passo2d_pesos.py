# Passo 2d (Digo novo, 09/10, refeito depois da reprovação: manga presa no tronco, tênis dobrado).
# Pesos por REGIÃO na pose T (braços e pernas separados do tronco), transição só em volta de cada articulação:
#  braço+manga (x além do tronco) → Shoulder/Arm/ForeArm/Hand ao longo de x; perna (abaixo da virilha) → UpLeg/Leg/Foot ao longo de z;
#  tênis → Foot e ToeBase (pela planta do pé); tronco → Hips…Spine2 por altura, Shoulder perto do ombro; cabeça por um plano
#  inclinado (o queixo vai com a cabeça). Depois uma suavização curta pelas arestas. Ajusta também mão e pé do esqueleto T.
import bpy, numpy as np
from mathutils import Vector
N = bpy.data.objects["Digo_novo_malha"]; R = bpy.data.objects["Digo_novo_rig"]
col = bpy.data.collections["Digo_novo"]
for o in (N, R):
    if col not in o.users_collection: col.objects.link(o)
    for c in list(o.users_collection):
        if c != col: c.objects.unlink(o)
bpy.context.view_layer.update()
co = np.empty(len(N.data.vertices) * 3); N.data.vertices.foreach_get("co", co); co = co.reshape(-1, 3)
Mw = np.array(N.matrix_world); co = co @ Mw[:3, :3].T + Mw[:3, 3]
x, y, z = co[:, 0], co[:, 1], co[:, 2]; ax = np.abs(x); lado = np.where(x >= 0, "Left", "Right")
nv = len(co)
# ---------- esqueleto T: mão e pé pela malha
def pe(s):
    m = (np.sign(x) == s) & (ax > 0.02) & (z < 0.13); p = co[m]
    calc, ponta = p[:, 1].max(), p[:, 1].min(); comp = calc - ponta
    yb = calc - 0.70 * comp
    mb = m & (np.abs(y - yb) < 0.01); xb = (x[mb].min() + x[mb].max()) / 2
    mp = m & (y < ponta + 0.03); xp = (x[mp].min() + x[mp].max()) / 2
    return Vector((xb, yb, 0.045)), Vector((xp, ponta + 0.01, 0.045)), yb
def mao(s):
    pulso = 0.625 * s; m = (np.abs(x - pulso) < 0.004); zc = (z[m].min() + z[m].max()) / 2; yc = (y[m].min() + y[m].max()) / 2
    mt = (x * s > 0.80); return Vector((pulso, yc, zc)), Vector((0.845 * s, (y[mt].min() + y[mt].max()) / 2, (z[mt].min() + z[mt].max()) / 2))
area = next(a for w in bpy.context.window_manager.windows for a in w.screen.areas if a.type == 'VIEW_3D')
win = next(w for w in bpy.context.window_manager.windows if area in w.screen.areas[:])
for o in bpy.context.view_layer.objects: o.select_set(False)
R.hide_set(False); R.select_set(True); bpy.context.view_layer.objects.active = R
YB = {}
with bpy.context.temp_override(window=win, area=area, active_object=R, object=R):
    bpy.ops.object.mode_set(mode='EDIT'); eb = R.data.edit_bones
    for L, s in (("Left", 1), ("Right", -1)):
        b, p, yb = pe(s); YB[L] = yb
        r = eb[f"{L}Foot"].roll; eb[f"{L}Foot"].tail = b; eb[f"{L}Foot"].roll = r
        r = eb[f"{L}ToeBase"].roll; eb[f"{L}ToeBase"].head = b; eb[f"{L}ToeBase"].tail = p; eb[f"{L}ToeBase"].roll = r
        h, t = mao(s)
        r = eb[f"{L}ForeArm"].roll; eb[f"{L}ForeArm"].tail = h; eb[f"{L}ForeArm"].roll = r
        r = eb[f"{L}Hand"].roll; eb[f"{L}Hand"].head = h; eb[f"{L}Hand"].tail = t; eb[f"{L}Hand"].roll = r
        print(L, "planta", tuple(round(v, 3) for v in b), "ponta", tuple(round(v, 3) for v in p), "pulso", tuple(round(v, 3) for v in h), "ponta da mão", tuple(round(v, 3) for v in t))
    bpy.ops.object.mode_set(mode='OBJECT')
J = {b.name: np.array(R.matrix_world @ b.head_local) for b in R.data.bones}
# ---------- pesos: função CONTÍNUA da posição (a malha vem em 974 pedaços com vértices duplicados nas costuras;
# com peso só pela posição os duplicados ficam iguais e nada abre). Nada de corte seco, nada de suavização por aresta.
smooth = lambda t: (lambda c: c * c * (3 - 2 * c))(np.clip(t, 0, 1))
def cadeia(s, juntas, meia):
    out = []; acum = np.ones(nv)
    for j, h in zip(juntas, meia):
        passa = smooth((s - (j - h)) / (2 * h)); out.append(acum * (1 - passa)); acum = acum * passa
    out.append(acum); return out
W = {}
def add(n, w): W[n] = W.get(n, 0) + w
esq = (x >= 0).astype(float); dir_ = 1 - esq
LADOS = (("Left", esq), ("Right", dir_))
# braço (inclui a manga inteira a partir de x 0,21): pertença contínua em x e z
braco = smooth((ax - 0.12) / 0.05) * smooth((z - 0.98) / 0.08)
for L, sd in LADOS:
    zj = J[f"{L}Arm"][2]
    # divisa do ombro inclinada: o que está ACIMA da articulação conta como mais perto do tronco (deltoide estica),
    # o que está abaixo (axila) vai com o braço
    s_br = ax - 0.4 * np.maximum(0, z - zj) + 0.4 * np.maximum(0, zj - z)
    ws = cadeia(s_br, [0.195, abs(J[f"{L}ForeArm"][0]), abs(J[f"{L}Hand"][0])], [0.06, 0.035, 0.025])
    for n, w in zip([f"{L}Shoulder", f"{L}Arm", f"{L}ForeArm", f"{L}Hand"], ws): add(n, w * braco * sd)
# perna: total abaixo de 0,46; entre 0,46 e 0,72 divide o short com o quadril (no meio do corpo fica no quadril)
fx = np.maximum(smooth((ax - 0.01) / 0.05), smooth((0.52 - z) / 0.06))
perna = smooth((0.62 - z) / 0.16) * fx * (1 - braco)
for L, sd in LADOS:
    ws = cadeia(-z, [-J[f"{L}Leg"][2], -J[f"{L}Foot"][2]], [0.05, 0.03])
    toe = 0.35 * smooth((YB[L] + 0.01 - y) / 0.05) * smooth((0.14 - z) / 0.02)
    add(f"{L}UpLeg", ws[0] * perna * sd); add(f"{L}Leg", ws[1] * perna * sd)
    add(f"{L}Foot", ws[2] * (1 - toe) * perna * sd); add(f"{L}ToeBase", ws[2] * toe * perna * sd)
resto = (1 - braco) * (1 - perna)
# cabeça: plano inclinado pela parte de baixo do queixo (frente z 1,235) e pela nuca (trás z 1,29)
zc = 1.235 + 0.305 * (y + 0.10)
cab = smooth((z - (zc - 0.015)) / 0.03)
# cabelo e sobrancelhas (cor escura na textura do Eduardo, acima do pescoço) vão 100% com a cabeça: senão as mechas
# da nuca e dos lados ficam meio no pescoço e espetam
mat = N.data.materials[0]
img = next(n.image for n in mat.node_tree.nodes if n.type == 'TEX_IMAGE' and any(l.to_socket.name == "Base Color" for l in n.outputs[0].links))
Wd, Hd = img.size; px = np.empty(Wd * Hd * 4, np.float32); img.pixels.foreach_get(px); px = px.reshape(Hd, Wd, 4)
uvl = np.empty(len(N.data.loops) * 2); N.data.uv_layers.active.data.foreach_get("uv", uvl); uvl = uvl.reshape(-1, 2)
lv = np.empty(len(N.data.loops), np.int64); N.data.loops.foreach_get("vertex_index", lv)
uvv = np.zeros((nv, 2)); uvv[lv] = uvl
cx = np.clip((uvv[:, 0] % 1) * Wd, 0, Wd - 1).astype(int); cy = np.clip((uvv[:, 1] % 1) * Hd, 0, Hd - 1).astype(int)
lum = (px[cy, cx, :3] * np.array([0.2126, 0.7152, 0.0722])).sum(1)
cabelo = (lum < 0.17) & (z > 1.22) & (np.abs(x) < 0.16)
cab = np.maximum(cab, smooth((z - 1.215) / 0.02) * cabelo)
print("vértices de cabelo/sobrancelha:", int(cabelo.sum()), "imagem", img.name, img.size[:])
omb = smooth((ax - 0.06) / 0.08) * smooth((z - 1.10) / 0.08) * (1 - cab)
for L, sd in LADOS: add(f"{L}Shoulder", resto * omb * sd)
r2 = resto * (1 - omb)
add("Head", r2 * cab)
ws = cadeia(z, [J["Spine"][2], J["Spine1"][2], J["Spine2"][2], J["Neck"][2]], [0.04, 0.04, 0.04, 0.025])
for n, w in zip(["Hips", "Spine", "Spine1", "Spine2", "Neck"], ws): add(n, w * r2 * (1 - cab))
nomes = list(W); A = np.stack([np.broadcast_to(W[n], (nv,)) for n in nomes], 1).astype(np.float64)
A[A < 0.005] = 0; A = A / np.maximum(A.sum(1, keepdims=True), 1e-9)
print("vértices sem peso:", int((A.sum(1) < 0.5).sum()))
# conferência: vértices no MESMO lugar com pesos diferentes (costuras)
chave = np.round(co / 1e-5).astype(np.int64); _, inv = np.unique(chave, axis=0, return_inverse=True)
inv = inv.ravel(); mx = np.zeros((inv.max() + 1, A.shape[1])); mn = np.ones_like(mx)
np.maximum.at(mx, inv, A); np.minimum.at(mn, inv, A)
print("maior diferença de peso entre duplicados:", float((mx - mn).max()))
# ---------- grava
N.vertex_groups.clear()
for k, n in enumerate(nomes):
    g = N.vertex_groups.new(name=n); w = A[:, k]; idx = np.nonzero(w)[0]
    for val in np.unique(np.round(w[idx], 3)):
        sel = idx[np.round(w[idx], 3) == val]; g.add(sel.tolist(), float(val), 'REPLACE')
print("grupos:", {n: int((A[:, k] > 0.5).sum()) for k, n in enumerate(nomes)})
