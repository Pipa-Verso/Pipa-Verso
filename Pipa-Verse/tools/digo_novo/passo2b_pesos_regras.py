# Passo 2b (Digo novo, 09/10, refeito depois da reprovação: manga presa no tronco, tênis dobrado).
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
# ---------- pesos
W = {}
def add(nome, w):
    if nome in W: W[nome] = W[nome] + w
    else: W[nome] = w.astype(np.float64).copy()
def cadeia(s, juntas, ossos, meia):
    """pesos 0..1 ao longo de s: ossos[i] entre juntas[i-1] e juntas[i]; troca linear em ±meia[i] em volta de cada junta"""
    out = [np.zeros(nv) for _ in ossos]
    acum = np.ones(nv)
    for i, (j, h) in enumerate(zip(juntas, meia)):
        passa = np.clip((s - (j - h)) / (2 * h), 0, 1)   # 0 antes da junta, 1 depois
        out[i] += acum * (1 - passa); acum = acum * passa
    out[-1] += acum
    return out
smooth = lambda t: t * t * (3 - 2 * t)
ARMPIT_X, ARM_Z0 = 0.185, 1.0
braco = (ax > ARMPIT_X) & (z > ARM_Z0)
VIRILHA = 0.50
perna = (z < VIRILHA) & ~braco
tronco = ~braco & ~perna
# braço (ao longo de |x|)
for L, s in (("Left", 1), ("Right", -1)):
    m = braco & (np.sign(x) == s)
    ws = cadeia(ax, [abs(J[f"{L}Arm"][0]), abs(J[f"{L}ForeArm"][0]), abs(J[f"{L}Hand"][0])], [f"{L}Shoulder", f"{L}Arm", f"{L}ForeArm", f"{L}Hand"], [0.035, 0.035, 0.025])
    for n, w in zip([f"{L}Shoulder", f"{L}Arm", f"{L}ForeArm", f"{L}Hand"], ws): add(n, w * m)
# perna (ao longo de −z) + tênis
for L, s in (("Left", 1), ("Right", -1)):
    m = perna & (np.sign(x) == s)
    ws = cadeia(-z, [-J[f"{L}Leg"][2], -J[f"{L}Foot"][2]], [f"{L}UpLeg", f"{L}Leg", f"{L}Foot"], [0.05, 0.03])
    toe = smooth(np.clip((YB[L] + 0.01 - y) / 0.04, 0, 1)) * (z < 0.13)     # frente do tênis → ToeBase
    add(f"{L}UpLeg", ws[0] * m); add(f"{L}Leg", ws[1] * m)
    add(f"{L}Foot", ws[2] * (1 - toe) * m); add(f"{L}ToeBase", ws[2] * toe * m)
# tronco: entre a virilha e o quadril, short dividido com a coxa (menos no meio)
up = smooth(np.clip((0.80 - z) / (0.80 - 0.56), 0, 1)) * smooth(np.clip((ax - 0.01) / 0.06, 0, 1))
up = np.where(tronco, up, 0)
for L, s in (("Left", 1), ("Right", -1)): add(f"{L}UpLeg", up * (np.sign(x) == s))
resto = np.where(tronco, 1 - up, 0)
# cabeça: plano inclinado (frente −y mais baixo: queixo vai com a cabeça)
zc = 1.300 + 0.25 * (y + 0.018)
cab = smooth(np.clip((z - (zc - 0.02)) / 0.04, 0, 1))
# ombro (clavícula) na parte alta e de fora do tronco
omb = smooth(np.clip((ax - 0.07) / 0.10, 0, 1)) * smooth(np.clip((z - 1.10) / 0.08, 0, 1)) * (1 - cab)
for L, s in (("Left", 1), ("Right", -1)): add(f"{L}Shoulder", resto * omb * (np.sign(x) == s))
r2 = resto * (1 - omb)
add("Head", r2 * cab)
ws = cadeia(z, [J["Spine"][2], J["Spine1"][2], J["Spine2"][2], J["Neck"][2]], ["Hips", "Spine", "Spine1", "Spine2", "Neck"], [0.04, 0.04, 0.04, 0.025])
for n, w in zip(["Hips", "Spine", "Spine1", "Spine2", "Neck"], ws): add(n, w * r2 * (1 - cab))
# ---------- suavização curta pelas arestas (tira degraus nas divisas)
ed = np.empty(len(N.data.edges) * 2, dtype=np.int64); N.data.edges.foreach_get("vertices", ed); ed = ed.reshape(-1, 2)
grau = np.bincount(ed.ravel(), minlength=nv).astype(np.float64); grau[grau == 0] = 1
nomes = list(W); A = np.stack([W[n] for n in nomes], 1)
for _ in range(6):
    soma = np.zeros_like(A); np.add.at(soma, ed[:, 0], A[ed[:, 1]]); np.add.at(soma, ed[:, 1], A[ed[:, 0]])
    A = 0.5 * A + 0.5 * soma / grau[:, None]
A[A < 0.01] = 0; A = A / np.maximum(A.sum(1, keepdims=True), 1e-9)
print("vértices sem peso:", int((A.sum(1) < 0.5).sum()))
# ---------- grava
N.vertex_groups.clear()
for k, n in enumerate(nomes):
    g = N.vertex_groups.new(name=n); w = A[:, k]; idx = np.nonzero(w)[0]
    for val in np.unique(np.round(w[idx], 3)):
        sel = idx[np.round(w[idx], 3) == val]; g.add(sel.tolist(), float(val), 'REPLACE')
print("grupos:", {n: int((A[:, k] > 0.5).sum()) for k, n in enumerate(nomes)})
