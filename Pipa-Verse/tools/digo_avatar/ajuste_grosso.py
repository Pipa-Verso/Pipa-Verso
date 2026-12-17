# Passo B (20/10/2026): leva o corpo base do Genies às medidas do Digo.
# - Corpo: cada osso do Genies vira uma transformação afim do segmento Genies para o segmento do Digo (direção,
#   comprimento e grossura medida nas duas malhas); vértices misturam pelas próprias pesagens do Genies (LBS).
# - Cabeça: deformação suave (spline de placa fina) presa em pontos do rosto (olhos, boca, nariz, queixo, orelhas...).
# - As expressões (shape keys) passam pela mesma deformação, ponto a ponto.
# Resultado: coleção "Digo_avatar" com cópias D_* (as G_* ficam intactas).
import bpy, numpy as np, json, re
from mathutils import Vector, Matrix
D = r"D:/Pipa Verse/Pipa-Verse/tools/digo_avatar/dados/"
gb = bpy.data.objects['Genies_bind']; dr = bpy.data.objects['Digo_novo_rig']
GB = {b.name: np.array(b.head_local) for b in gb.data.bones}
DB = {b.name: np.array(b.head_local) for b in dr.data.bones}
DT = {b.name: np.array(b.tail_local) for b in dr.data.bones}


def pts(nome):
    me = bpy.data.objects[nome].data
    a = np.empty(len(me.vertices) * 3, np.float32); me.vertices.foreach_get('co', a); return a.reshape(-1, 3).astype(np.float64)


def pesos(ob):
    nomes = [g.name for g in ob.vertex_groups]
    W = np.zeros((len(ob.data.vertices), len(nomes)))
    for v in ob.data.vertices:
        for g in v.groups: W[v.index, g.group] = g.weight
    return nomes, W


# ---------- dados do Digo (malha atual: rótulos e osso dominante)
dco = np.load(D + "cores_vertice.npz")['co'].astype(np.float64)
dlab = np.load(D + "rotulos.npy")
dm = bpy.data.objects['Digo_novo_malha']
dnomes = [g.name for g in dm.vertex_groups]
dom = np.full(len(dm.data.vertices), -1); domw = np.zeros(len(dm.data.vertices))
for v in dm.data.vertices:
    for g in v.groups:
        if g.weight > domw[v.index]: domw[v.index] = g.weight; dom[v.index] = g.group
ddom = np.array([dnomes[i] if i >= 0 else '' for i in dom])
ddom = np.where(np.char.endswith(ddom.astype(str), 'ArmTwist'), np.char.replace(ddom.astype(str), 'ArmTwist', 'Arm'), ddom)

LADOS = ['Left', 'Right']
DEDOS = ['Thumb', 'Index', 'Middle', 'Ring', 'Pinky']
X = np.array([1., 0, 0]); Y = np.array([0, 1., 0])


def unit(v): return v / np.linalg.norm(v)


def quadro(eixo, ref):
    a = unit(eixo); e1 = ref - a * np.dot(ref, a); e1 = unit(e1); e2 = np.cross(a, e1); return np.stack([a, e1, e2], 1)


# pontas (dedos, artelho) do Genies: vértice mais distante na direção da falange, entre os pesados nela
gpartes = {n: pts(n) for n in ['G_corpo', 'G_rosto']}
gnomes, gW = pesos(bpy.data.objects['G_corpo'])
gdom = np.array(gnomes)[gW.argmax(1)]
gco = gpartes['G_corpo']


def ponta_genies(osso, dirv):
    m = gdom == osso
    p = gco[m]; t = (p - GB[osso]) @ unit(dirv)
    return GB[osso] + unit(dirv) * t.max()


# ---------- segmentos: chave -> (ossos Genies, p0, p1, q0, q1, ref, bones Digo para grossura)
seg = {}
gh = GB['NeckBind'] + np.array([0, 0, 0.065])
seg['Hips'] = (['HipsBind'], GB['HipsBind'], GB['SpineBind'], DB['Hips'], DB['Spine'], X, ['Hips'])
seg['Spine'] = (['SpineBind'], GB['SpineBind'], GB['Spine1Bind'], DB['Spine'], DB['Spine1'], X, ['Spine'])
seg['Spine1'] = (['Spine1Bind'], GB['Spine1Bind'], GB['Spine2Bind'], DB['Spine1'], DB['Spine2'], X, ['Spine1'])
seg['Spine2'] = (['Spine2Bind'], GB['Spine2Bind'], GB['NeckBind'], DB['Spine2'], DB['Neck'], X, ['Spine2'])
seg['Neck'] = (['NeckBind'], GB['NeckBind'], gh, DB['Neck'], DB['Head'], X, ['Neck'])
for L in LADOS:
    seg[L + 'Shoulder'] = ([L + 'ShoulderBind'], GB[L + 'ShoulderBind'], GB[L + 'ArmTwist1Bind'], DB[L + 'Shoulder'], DB[L + 'Arm'], Y, [L + 'Shoulder'])
    seg[L + 'Arm'] = ([L + 'ArmTwist%dBind' % i for i in (1, 2, 3)], GB[L + 'ArmTwist1Bind'], GB[L + 'ForeArmTwist1Bind'], DB[L + 'Arm'], DB[L + 'ForeArm'], Y, [L + 'Arm'])
    seg[L + 'ForeArm'] = ([L + 'ForeArmTwist%dBind' % i for i in (1, 2, 3)], GB[L + 'ForeArmTwist1Bind'], GB[L + 'HandBind'], DB[L + 'ForeArm'], DB[L + 'Hand'], Y, [L + 'ForeArm'])
    gpal = GB[L + 'HandPinky1Bind'] - GB[L + 'HandIndex1Bind']; dpal = DB[L + 'HandPinky1'] - DB[L + 'HandIndex1']
    seg[L + 'Hand'] = ([L + 'HandBind'], GB[L + 'HandBind'], GB[L + 'HandMiddle1Bind'], DB[L + 'Hand'], DB[L + 'HandMiddle1'], (gpal, dpal), [L + 'Hand'])
    for d in DEDOS:
        for k in (1, 2, 3):
            n = L + 'Hand' + d + str(k)
            p0 = GB[n + 'Bind']
            p1 = GB[L + 'Hand' + d + str(k + 1) + 'Bind'] if k < 3 else ponta_genies(n + 'Bind', GB[n + 'Bind'] - GB[L + 'Hand' + d + '2Bind'])
            q1 = DB[L + 'Hand' + d + str(k + 1)] if k < 3 else DT[n]
            seg[n] = ([n + 'Bind'], p0, p1, DB[n], q1, (gpal, dpal), [n])
    seg[L + 'UpLeg'] = ([L + 'UpLegTwist%dBind' % i for i in (1, 2, 3)], GB[L + 'UpLegTwist1Bind'], GB[L + 'LegTwist1Bind'], DB[L + 'UpLeg'], DB[L + 'Leg'], X, [L + 'UpLeg'])
    seg[L + 'Leg'] = ([L + 'LegTwist%dBind' % i for i in (1, 2, 3)], GB[L + 'LegTwist1Bind'], GB[L + 'FootBind'], DB[L + 'Leg'], DB[L + 'Foot'], X, [L + 'Leg'])
    seg[L + 'Foot'] = ([L + 'FootBind'], GB[L + 'FootBind'], GB[L + 'ToeBaseBind'], DB[L + 'Foot'], DB[L + 'ToeBase'], X, [L + 'Foot'])
    seg[L + 'ToeBase'] = ([L + 'ToeBaseBind'], GB[L + 'ToeBaseBind'], ponta_genies(L + 'ToeBaseBind', np.array([0, -1., 0])), DB[L + 'ToeBase'], DT[L + 'ToeBase'], X, [L + 'ToeBase'])

# grossura: desvio padrão das seções nas duas malhas (Digo: pele; se a pele for pouca, roupa x 0,9)
gnome_seg = {}
for k, s in seg.items():
    for b in s[0]: gnome_seg[b] = k
mats = {}
rel = []
for k, (gbs, p0, p1, q0, q1, ref, dbs) in seg.items():
    rg, rd = (ref if isinstance(ref, tuple) else (ref, ref))
    Fp = quadro(p1 - p0, rg); Fq = quadro(q1 - q0, rd)
    sa = np.linalg.norm(q1 - q0) / max(np.linalg.norm(p1 - p0), 1e-6)
    gm = np.isin(gdom, gbs)
    dmk = np.isin(ddom, dbs)
    s1 = s2 = sa if 'Hand' in k and k[-1].isdigit() else 1.0
    if gm.sum() > 8 and dmk.sum() > 30:
        gp = (gco[gm] - p0) @ Fp; dp = (dco[dmk] - q0) @ Fq
        pele = dlab[dmk] == 0
        if pele.mean() > 0.3: dps, fat = dp[pele], 1.0
        else: dps, fat = dp, 0.9
        s1 = np.clip(dps[:, 1].std() / max(gp[:, 1].std(), 1e-4) * fat, 0.6, 2.6)
        s2 = np.clip(dps[:, 2].std() / max(gp[:, 2].std(), 1e-4) * fat, 0.6, 2.6)
    M = Fq @ np.diag([sa, s1, s2]) @ Fp.T
    mats[k] = (M, p0, q0)
    rel.append((k, round(sa, 2), round(float(s1), 2), round(float(s2), 2)))
print('segmentos (comprimento, grossura1, grossura2):', rel)

# ---------- cabeça: placa fina por pontos do rosto
lacos = json.load(open(D + "g_rosto_lacos.json"))
gr = gpartes['G_rosto']
marcos_g, marcos_d = [], []


def mais_perto_digo(p, mask=None):
    c = dco if mask is None else dco[mask]
    return c[((c - p) ** 2).sum(1).argmin()]


for s in (1, -1):
    # olho: centro, cantos e topo/baixo do anel do Genies x região do olho do Digo
    anel = [l for l in lacos if len(l) == 18 and np.sign(gr[l, 0].mean()) == s][0]
    a = gr[anel]
    dm6 = (dlab == 6) & (np.sign(dco[:, 0]) == s); e = dco[dm6]
    pares = [(a.mean(0), e.mean(0)),
             (a[np.abs(a[:, 0]).argmin()], e[np.abs(e[:, 0]).argmin()]), (a[np.abs(a[:, 0]).argmax()], e[np.abs(e[:, 0]).argmax()]),
             (a[a[:, 2].argmax()], e[e[:, 2].argmax()]), (a[a[:, 2].argmin()], e[e[:, 2].argmin()])]
    for pg, pd in pares: marcos_g.append(pg); marcos_d.append(pd)
    # canto da boca
    bo = [l for l in lacos if len(l) == 28][0]; b = gr[bo]
    pg = b[(s * b[:, 0]).argmax()]
    marcos_g.append(pg); marcos_d.append(mais_perto_digo(np.array([s * 0.028, -0.19, 1.348]), dlab == 0))
    # orelha
    m = (s * gr[:, 0] > 0.095) & (gr[:, 2] > 1.26) & (gr[:, 2] < 1.42)
    marcos_g.append(gr[m].mean(0)); marcos_d.append(np.array([s * 0.145, 0.010, 1.415]))
    marcos_g.append(gr[m][(s * gr[m][:, 0]).argmax()]); marcos_d.append(np.array([s * 0.160, 0.010, 1.420]))
    # sobrancelha
    sb = pts('G_sobrancelha'); sb = sb[np.sign(sb[:, 0]) == s]
    marcos_g.append(sb.mean(0)); marcos_d.append(dco[(dlab == 7) & (np.sign(dco[:, 0]) == s)].mean(0))
# linha média
bo = [l for l in lacos if len(l) == 28][0]; b = gr[bo]
marcos_g.append(b[b[:, 1].argmin()]); marcos_d.append(np.array([0, -0.190, 1.347]))
mid = np.abs(gr[:, 0]) < 0.005
z = gr[:, 2]
m = mid & (z > 1.28) & (z < 1.335); marcos_g.append(gr[m][gr[m][:, 1].argmin()]); marcos_d.append(np.array([0, -0.1972, 1.391]))
m = mid & (z > 1.215) & (z < 1.255); marcos_g.append(gr[m][gr[m][:, 1].argmin()]); marcos_d.append(np.array([0, -0.1866, 1.308]))
marcos_g.append(gr[z.argmax()]); marcos_d.append(np.array([0.0, 0.046, 1.618]))
m = mid & (z > 1.36) & (z < 1.44); marcos_g.append(gr[m][gr[m][:, 1].argmax()]); marcos_d.append(np.array([0.0, 0.173, 1.449]))
# ligação com o pescoço: o anel do pescoço do rosto segue a transformação do pescoço
MG = np.array(marcos_g); MD = np.array(marcos_d)
M_n, p0_n, q0_n = mats['Neck']
pesc = [l for l in lacos if len(l) == 38][0]
for i in pesc[::4]:
    MG = np.vstack([MG, gr[i]]); MD = np.vstack([MD, q0_n + M_n @ (gr[i] - p0_n)])
print('marcos', len(MG))
np.savez(D + "marcos_cabeca.npz", g=MG, d=MD)


def tps_ajustar(P, Q, reg=1e-6):
    n = len(P)
    K = np.linalg.norm(P[:, None] - P[None], axis=2)
    Pm = np.hstack([np.ones((n, 1)), P])
    A = np.zeros((n + 4, n + 4)); A[:n, :n] = K + reg * np.eye(n); A[:n, n:] = Pm; A[n:, :n] = Pm.T
    B = np.zeros((n + 4, 3)); B[:n] = Q
    sol = np.linalg.solve(A, B)
    return P, sol


def tps_aplicar(T, V):
    P, sol = T; n = len(P)
    K = np.linalg.norm(V[:, None] - P[None], axis=2)
    return K @ sol[:n] + np.hstack([np.ones((len(V), 1)), V]) @ sol[n:]


TPS = tps_ajustar(MG, MD)
err = np.linalg.norm(tps_aplicar(TPS, MG) - MD, axis=1).max()
print('erro nos marcos (m)', round(float(err), 5))
CAB = {'FaceBind', 'JawBind', 'MouthBind', 'MouthInnerBind', 'NoseBind', 'LeftEyeBind', 'RightEyeBind', 'LeftEyeSocketBind',
       'RightEyeSocketBind', 'LeftBrowBind', 'RightBrowBind'}


def deformar(ob, V):
    """V (n,3) no espaço do objeto Genies -> deformado (LBS com segmentos + placa fina na cabeça)."""
    nomes, W = pesos(ob)
    out = np.zeros_like(V); tot = np.zeros(len(V))
    for j, n in enumerate(nomes):
        w = W[:, j]; m = w > 0
        if not m.any(): continue
        if n in CAB: f = tps_aplicar(TPS, V[m])
        else:
            k = gnome_seg.get(n)
            if k is None: print('sem segmento', n); continue
            M, p0, q0 = mats[k]; f = q0 + (V[m] - p0) @ M.T
        out[m] += w[m, None] * f; tot[m] += w[m]
    return out / np.maximum(tot, 1e-9)[:, None]


col = bpy.data.collections.get('Digo_avatar') or bpy.data.collections.new('Digo_avatar')
if col.name not in bpy.context.scene.collection.children: bpy.context.scene.collection.children.link(col)
for o in list(col.objects): bpy.data.objects.remove(o, do_unlink=True)
for nome in ['G_corpo', 'G_rosto', 'G_olhoD', 'G_olhoE', 'G_dentes', 'G_gengiva', 'G_lingua', 'G_cilios']:
    g = bpy.data.objects[nome]
    o = g.copy(); o.data = g.data.copy(); o.name = 'D' + nome[1:]; o.data.name = o.name
    o.parent = None; o.modifiers.clear(); o.matrix_world = Matrix.Identity(4)
    col.objects.link(o)
    me = o.data
    if me.shape_keys:
        for kb in me.shape_keys.key_blocks:
            a = np.empty(len(me.vertices) * 3, np.float32); kb.data.foreach_get('co', a)
            kb.data.foreach_set('co', deformar(o, a.reshape(-1, 3).astype(np.float64)).astype(np.float32).ravel())
        me.vertices.foreach_set('co', np.array([v.co for v in me.shape_keys.key_blocks[0].data], np.float32).ravel())
    else:
        me.vertices.foreach_set('co', deformar(o, pts(o.name)).astype(np.float32).ravel())
    me.update()
    print('deformado', o.name)
