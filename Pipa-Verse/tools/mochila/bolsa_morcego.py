# Bolsa do morcego (mochila_bat) transversal no avatar Genies (tarefa 7, 05/10/2026), no Blender ao vivo para aprovação.
# Corpo da bolsa rígido (malha original sem deformar), sem a alça original (laço solto atrás). Fica na frente do quadril
# DIREITO, virada um pouco para fora (longe do braço), encostada no corpo pela malha (folga FOLGA, nada entra).
# Alça nova transversal: argola de dentro → sobe em diagonal pelo peito → ombro ESQUERDO → desce pelas costas em diagonal
# → contorna a cintura do lado direito → argola de fora. Projetada no tronco (sem braços), faixa lisa que sai inteira da
# pele (corpo + rosto/pescoço), pontas 1,2 cm dentro da bolsa (presas nas argolas).
import bpy, bmesh, math
from mathutils import Vector, Matrix, Quaternion
from mathutils.bvhtree import BVHTree
MOCHILA = "mochila_bat"
ALTURA = 0.20; GIRO_FORA = -25.0; FOLGA = 0.003
LARG, ESP, FOLGA_A = 0.025, 0.004, 0.004
sc = bpy.context.scene; G = bpy.data.objects["Genies"]
G.animation_data.action = bpy.data.actions["reacao_cambalear_APROVADA"]; sc.frame_set(0)
P = lambda b: G.matrix_world @ G.pose.bones[b].head
CX = P("Hips").x; YB = P("Spine2").y
orig = bpy.data.objects["MOCH_" + MOCHILA]
nome = "VEST_" + MOCHILA
velho = bpy.data.objects.get(nome)
if velho:
    for o in list(velho.children_recursive) + [velho]: bpy.data.objects.remove(o, do_unlink=True)
col = bpy.data.collections["MochilaVestida"]
raiz = bpy.data.objects.new(nome, None); col.objects.link(raiz)
pecas = []
for o in orig.children_recursive:
    if o.type != 'MESH': continue
    c = o.copy(); c.data = o.data.copy(); c.parent = None; col.objects.link(c)
    c.matrix_world = Matrix.Identity(4); c.data.transform(o.matrix_world); pecas.append(c)
pts = [v.co for c in pecas for v in c.data.vertices]
mn = Vector((min(p.x for p in pts), min(p.y for p in pts), min(p.z for p in pts))); mx = Vector((max(p.x for p in pts), max(p.y for p in pts), max(p.z for p in pts)))
# ---- alça original: peças que passam da face de trás da caixa (a caixa vai até ~9 cm de fundo; o laço vai a 28 cm)
alcas = []
for c in pecas:
    bm = bmesh.new(); bm.from_mesh(c.data); bm.verts.ensure_lookup_table(); vis = set(); tirar = []
    for v in bm.verts:
        if v.index in vis: continue
        pilha = [v]; vis.add(v.index); comp = []
        while pilha:
            x = pilha.pop(); comp.append(x)
            for e in x.link_edges:
                y = e.other_vert(x)
                if y.index not in vis: vis.add(y.index); pilha.append(y)
        if max(x.co.y for x in comp) - mn.y > 0.11 * (mx.z - mn.z) / 0.24: tirar += comp
    if tirar:
        ids = {v.index for v in tirar}
        bm2 = bm.copy(); bm2.verts.ensure_lookup_table()
        bmesh.ops.delete(bm2, geom=[v for v in bm2.verts if v.index not in ids], context='VERTS')
        nova = bpy.data.meshes.new(c.name + "_alca"); bm2.to_mesh(nova); bm2.free()
        bmesh.ops.delete(bm, geom=tirar, context='VERTS'); bm.to_mesh(c.data)
        for m in c.data.materials: nova.materials.append(m)
        oa = bpy.data.objects.new(c.name + "_ALCA_ORIGINAL", nova); col.objects.link(oa); alcas.append(oa)
        print("alça original separada:", len(tirar), "vértices")
    bm.free()
for o in pecas + alcas: o.parent = raiz
for oa in alcas: oa.hide_set(True); oa.hide_render = True
# ---- tamanho real; frente da bolsa para fora (−Y girado para a direita do avatar)
pts = [v.co for c in pecas for v in c.data.vertices]
mn = Vector((min(p.x for p in pts), min(p.y for p in pts), min(p.z for p in pts))); mx = Vector((max(p.x for p in pts), max(p.y for p in pts), max(p.z for p in pts)))
s = ALTURA / (mx.z - mn.z)
base = Matrix.Rotation(math.radians(GIRO_FORA), 4, 'Z') @ Matrix.Scale(s, 4) @ Matrix.Translation(-Vector(((mn.x + mx.x) / 2, mx.y, (mn.z + mx.z) / 2)))
for c in pecas + alcas: c.data.transform(base)
fora = Quaternion(Vector((0, 0, 1)), math.radians(GIRO_FORA)) @ Vector((0, -1, 0))      # para onde a frente da bolsa olha
pts = [v.co.copy() for c in pecas for v in c.data.vertices]
# ---- corpo (posado) para medir
dg = bpy.context.evaluated_depsgraph_get()
def malha(o):
    me = o.evaluated_get(dg).to_mesh(); vs = [o.matrix_world @ v.co for v in me.vertices]; fs = [tuple(p.vertices) for p in me.polygons]
    o.evaluated_get(dg).to_mesh_clear(); return vs, fs
vb, fb = malha(bpy.data.objects["Default"]); vr, fr = malha(bpy.data.objects["unified-face"])
arv = BVHTree.FromPolygons(vb + vr, fb + [tuple(len(vb) + i for i in f) for f in fr])
_DIRS = [Vector(d) for d in ((1, 0, 0), (-1, 0, 0), (0, 1, 0), (0, -1, 0), (0, 0, 1), (0, 0, -1))]
def pior(M):
    """menor distância ao corpo; negativa só se estiver DENTRO de verdade (normal e 5 de 6 raios batendo por dentro)"""
    m = 9.0
    for p in pts[::2]:
        w = M @ p; loc, nrm, i, d = arv.find_nearest(w)
        if loc is None: continue
        if (w - loc).dot(nrm) < 0:
            n = sum(1 for dd in _DIRS if (lambda h: h[0] is not None and h[1].dot(dd) > 0)(arv.ray_cast(w + dd * 0.0005, dd, 0.6)))
            if n >= 5: d = -d
        m = min(m, d)
    return m
ALVO = Vector((CX - 0.06, YB, 0.80))                                     # frente do quadril direito
# aproxima em passos de 3 mm vindo de longe e para no primeiro contato (a asa de dentro pode encostar antes da caixa)
longe = ALVO + fora * 0.45; lo = 0.0
while lo < 0.45 and pior(Matrix.Translation(longe - fora * (lo + 0.003))) > FOLGA: lo += 0.003
M = Matrix.Translation(longe - fora * lo)
for c in pecas + alcas: c.matrix_world = M
bpy.context.view_layer.update()
print("bolsa: escala", round(s, 4), "folga mínima", round(pior(M) * 1000, 1), "mm")

# ---- alça transversal
bag = [c.matrix_world @ v.co for c in pecas for v in c.data.vertices]
_bvs, _bfs = [], []
for c in pecas:
    b0 = len(_bvs); _bvs += [c.matrix_world @ v.co for v in c.data.vertices]; _bfs += [tuple(b0 + i for i in p.vertices) for p in c.data.polygons]
arv_bag = BVHTree.FromPolygons(_bvs, _bfs); CENTRO_BAG = sum(_bvs, Vector()) / len(_bvs)
M2 = bpy.data.objects["Default"]
GRP = {g.index: g.name for g in M2.vertex_groups}
DONO = [GRP[max(v.groups, key=lambda x: x.weight).group] if v.groups else "" for v in M2.data.vertices]
BRACO = ("LeftArm", "LeftForeArm", "LeftHand", "RightArm", "RightForeArm", "RightHand")
tronco = BVHTree.FromPolygons(vb, [f for f in fb if not any(DONO[i].startswith(BRACO) for i in f)])
solido = BVHTree.FromPolygons(vb + vr, [f for f in fb if not any(DONO[i].startswith(BRACO) for i in f)] + [tuple(len(vb) + i for i in f) for f in fr])
braco_vs = [v for i, v in enumerate(vb) if DONO[i].startswith(BRACO)]
def na_pele(p):
    loc, nrm, i, d = tronco.find_nearest(p)
    h = arv.ray_cast(loc + nrm * 0.04, -nrm, 0.08)                  # camada mais de fora (barra da regata)
    if h[0] is not None and (h[0] - loc).dot(nrm) > 0.0005: loc = h[0]
    return loc + nrm * (FOLGA_A + ESP / 2)
# argolas: cantos de cima da bolsa, do lado de dentro (perto do centro do corpo) e do lado de fora
# argolas nos cantos de cima da CAIXA (sem as orelhas por cima e sem as asas dos lados): a caixa ocupa ~36% da
# largura total (asas de fora) e vai até ~70% da altura (orelhas acima)
lateral = Vector((math.cos(math.radians(GIRO_FORA)), math.sin(math.radians(GIRO_FORA)), 0))   # eixo de largura da bolsa
lat = [(p - CENTRO_BAG).dot(lateral) for p in bag]; lmin, lmax = min(lat), max(lat); lc = (lmin + lmax) / 2
meia = (lmax - lmin) * 0.18
zb_, zt_ = min(p.z for p in bag), max(p.z for p in bag); ztopo_caixa = zb_ + (zt_ - zb_) * 0.68
def argola(sinal):
    alvo_l = lc + sinal * (meia - 0.008)
    cand = [p for p, l in zip(bag, lat) if abs(l - alvo_l) < 0.012 and abs(p.z - (ztopo_caixa - 0.012)) < 0.012]
    if not cand: cand = sorted(bag, key=lambda p: abs((p - CENTRO_BAG).dot(lateral) - alvo_l) + abs(p.z - (ztopo_caixa - 0.012)))[:20]
    return sum(cand, Vector()) / len(cand)
dentro_pt = argola(+1); fora_pt = argola(-1)
def guia_pele(x, z, lado):
    """ponto de partida longe do corpo no lado pedido, projetado no tronco"""
    q = {"frente": Vector((x, YB - 0.30, z)), "tras": Vector((x, YB + 0.30, z)), "cima": Vector((x, YB, z + 0.30)),
         "direita": Vector((x - 0.30, YB, z))}[lado]
    return na_pele(q)
guia = [dentro_pt,
        guia_pele(CX - 0.02, 0.93, "frente"), guia_pele(CX + 0.04, 1.03, "frente"), guia_pele(CX + 0.075, 1.11, "frente"),
        guia_pele(CX + 0.085, 1.175, "cima"),
        guia_pele(CX + 0.07, 1.10, "tras"), guia_pele(CX + 0.0, 0.99, "tras"), guia_pele(CX - 0.08, 0.89, "tras"),
        guia_pele(CX - 0.15, 0.885, "direita"),
        fora_pt]
def cr(p0, p1, p2, p3, u):
    return 0.5 * ((2 * p1) + (-p0 + p2) * u + (2 * p0 - 5 * p1 + 4 * p2 - p3) * u * u + (-p0 + 3 * p1 - 3 * p2 + p3) * u ** 3)
pts_a = []
for i in range(len(guia) - 1):
    p0 = guia[max(0, i - 1)]; p1 = guia[i]; p2 = guia[i + 1]; p3 = guia[min(len(guia) - 1, i + 2)]
    n = max(3, int((p2 - p1).length / 0.012))
    for k in range(n): pts_a.append(cr(p0, p1, p2, p3, k / n))
pts_a.append(guia[-1])
for _ in range(25):
    novo = [pts_a[0]]
    for i in range(1, len(pts_a) - 1):
        q = pts_a[i].lerp((pts_a[i - 1] + pts_a[i + 1]) / 2, 0.5)
        loc, nrm, _, d = tronco.find_nearest(q)
        perto_bolsa = arv_bag.find_nearest(q)[3] < 0.05
        if (q - loc).dot(nrm) < FOLGA_A + ESP / 2 or (not perto_bolsa and d < 0.08): q = na_pele(q)   # rente ao corpo
        if q.z > 1.08 and q.x - CX < 0.078: q = na_pele(Vector((CX + 0.078, q.y, q.z)))      # sobre o ombro, longe do pescoço
        novo.append(q)
    novo.append(pts_a[-1]); pts_a = novo
def entrar(p, viz):
    loc, nrm, _, _ = arv_bag.find_nearest(p)
    if (-nrm).dot(CENTRO_BAG - loc) < 0: nrm = -nrm
    d = (-nrm + (p - viz).normalized() * 0.5).normalized()
    return [loc + d * 0.010, loc + d * 0.020]
# suavização gaussiana do caminho (tira zigue-zague e cantos); pontas fixas. Quem segura a alça fora do corpo é o
# afastamento por fileira, depois.
def gauss(ps, sig):
    r = int(3 * sig); out = []
    for i in range(len(ps)):
        if i == 0 or i == len(ps) - 1: out.append(ps[i]); continue
        acc = Vector(); pw = 0.0
        for j in range(max(0, i - r), min(len(ps), i + r + 1)):
            wg = math.exp(-0.5 * ((j - i) / sig) ** 2); acc += ps[j] * wg; pw += wg
        out.append(acc / pw)
    return out
for _ in range(2): pts_a = gauss(pts_a, 3.0)
pts_a = entrar(pts_a[0], pts_a[1])[::-1] + pts_a + entrar(pts_a[-1], pts_a[-2])
# faixa lisa
n_pts = len(pts_a); nrms = []
for p in pts_a: nrms.append(tronco.find_nearest(p)[1])
nrms = [sum(nrms[max(0, i - 4):i + 5], Vector()).normalized() for i in range(n_pts)]
quadro = []
for i, p in enumerate(pts_a):
    t = (pts_a[min(n_pts - 1, i + 1)] - pts_a[max(0, i - 1)]).normalized(); n = (nrms[i] - t * nrms[i].dot(t)).normalized()
    if quadro:                                                     # no máximo 6° de giro por anel (faixa não torce)
        n_ant = quadro[-1][1]; n_ant = (n_ant - t * n_ant.dot(t)).normalized()
        ang = n_ant.angle(n) if n_ant.length > 0 else 0
        if ang > math.radians(6): n = n_ant.slerp(n, math.radians(6) / ang) if hasattr(n_ant, "slerp") else (n_ant.lerp(n, math.radians(6) / ang)).normalized()
        n = (n - t * n.dot(t)).normalized()
    quadro.append((t, n, t.cross(n).normalized()))
# faixa que se molda ao corpo (tecido): 5 pontos na largura; cada um fica a FOLGA_A da pele logo abaixo dele (corpo inteiro
# com braços + rosto, "dentro" só confirmado por raios); a espessura sai daí pela normal da pele. Rente e sem entrar.
LARGURA = (-1.0, -0.5, 0.0, 0.5, 1.0)
def assentar(c, nref):
    loc, nrm, _, dd = arv.find_nearest(c)
    if loc is None or dd > 0.03: return c, nref                    # longe do corpo (perto da bolsa): fica como está
    # superfície MAIS DE FORA (regata tem duas camadas: a alça nunca passa por baixo da barra): raio de fora para dentro
    h = arv.ray_cast(c + nrm * 0.04, -nrm, 0.08)
    if h[0] is not None and (h[0] - c).dot(nrm) > (loc - c).dot(nrm) + 0.0005:
        n2 = h[1] if h[1].dot(nrm) > 0 else -h[1]
        return h[0] + n2 * FOLGA_A, n2
    sd = (c - loc).dot(nrm)
    if sd < 0:
        nb = sum(1 for d6 in _DIRS if (lambda h: h[0] is not None and h[1].dot(d6) > 0)(arv.ray_cast(c + d6 * 0.0005, d6, 0.6)))
        if nb < 5: return c, nref                                  # face interna enganando: não mexe
    return loc + nrm * FOLGA_A, nrm
# cada fileira anda INTEIRA pela normal (faixa sempre deitada, sem torcer): afastamento necessário = maior altura da
# superfície MAIS DE FORA (raio de cima para baixo) sob os 5 pontos da largura + FOLGA_A; pode ser negativo (desce até
# encostar). Depois: nunca menos que o vizinho exige (máximo) e média ao longo da alça (sobe a barra da regata em rampa).
def altura_fora(c, n):
    h = arv.ray_cast(c + n * 0.06, -n, 0.12)
    if h[0] is None: return None
    return (h[0] - c).dot(n)
desl = []
for i, p in enumerate(pts_a):
    t, n, b = quadro[i]
    if i < 3 or i >= n_pts - 3: desl.append(0.0); continue
    alt = [altura_fora(p + b * sx * LARG / 2 - n * ESP / 2, n) for sx in LARGURA]
    alt = [a for a in alt if a is not None]
    desl.append((max(alt) + FOLGA_A) if alt else 0.0)
for k in range(3, n_pts - 3):                                     # perto da bolsa (sem corpo embaixo) não puxa
    if arv_bag.find_nearest(pts_a[k])[3] < 0.04 and desl[k] < 0: desl[k] = 0.0
d2 = [max(desl[max(3, i - 2):min(n_pts - 3, i + 3)] or [desl[i]]) if 3 <= i < n_pts - 3 else 0.0 for i in range(n_pts)]
for _ in range(3):
    d2 = [max(desl[i], sum(d2[max(3, i - 2):min(n_pts - 3, i + 3)]) / max(1, len(d2[max(3, i - 2):min(n_pts - 3, i + 3)]))) if 3 <= i < n_pts - 3 else 0.0 for i in range(n_pts)]
camadas = []
for i, p in enumerate(pts_a):
    t, n, b = quadro[i]; q = p + n * d2[i]
    camadas.append([(q + b * sx * LARG / 2 - n * ESP / 2, q + b * sx * LARG / 2 + n * ESP / 2) for sx in LARGURA])
# suaviza a forma ao longo da alça (sem deixar entrar: só aproxima da média dos vizinhos se continuar fora)
bm = bmesh.new(); vin, vout = [], []
for linha in camadas:
    vin.append([bm.verts.new(a) for a, _ in linha]); vout.append([bm.verts.new(o) for _, o in linha])
K = len(LARGURA)
for i in range(len(camadas) - 1):
    for k in range(K - 1):
        bm.faces.new((vin[i][k], vin[i + 1][k], vin[i + 1][k + 1], vin[i][k + 1]))      # face de baixo (encosta)
        bm.faces.new((vout[i][k], vout[i][k + 1], vout[i + 1][k + 1], vout[i + 1][k]))  # face de cima
    bm.faces.new((vin[i][0], vout[i][0], vout[i + 1][0], vin[i + 1][0]))                # bordas
    bm.faces.new((vin[i][K - 1], vin[i + 1][K - 1], vout[i + 1][K - 1], vout[i][K - 1]))
for j in (0, len(camadas) - 1):                                                          # tampas das pontas
    for k in range(K - 1): bm.faces.new((vin[j][k], vin[j][k + 1], vout[j][k + 1], vout[j][k]))
bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
# passada final: ponto da alça dentro do corpo (confirmado por raios) sai pela normal até FOLGA_A (vizinhos da mesma fileira juntos)
NF = len(vin)
for i in range(1, n_pts - 1):
    t0 = (pts_a[i] - pts_a[i - 1]).normalized(); t1 = (pts_a[i + 1] - pts_a[i]).normalized()
    ang = math.degrees(t0.angle(t1)) if t0.length and t1.length else 0
    gb = math.degrees(quadro[i - 1][2].angle(quadro[i][2]))
    if ang > 20 or gb > 25: print("  quebra no anel", i, "curva", round(ang), "° giro da faixa", round(gb), "° z", round(pts_a[i].z, 3), "desl", round(d2[i] * 1000), "mm")
def falta_v(p):
    loc, nrm, _, dd = arv.find_nearest(p)
    if loc is None: return 0.0, Vector((0, 0, 1))
    sd = (p - loc).dot(nrm)
    if sd < 0:
        nb = sum(1 for d6 in _DIRS if (lambda h: h[0] is not None and h[1].dot(d6) > 0)(arv.ray_cast(p + d6 * 0.0005, d6, 0.6)))
        if nb < 5: return 0.0, nrm
    return max(0.0, FOLGA_A - sd), nrm
for _ in range(4):
    push = []
    for i in range(NF):
        f_, n_ = 0.0, Vector()
        for v in vin[i]:
            a_, nn = falta_v(v.co)
            if a_ > f_: f_, n_ = a_, nn
        push.append((f_, n_))
    for i in range(NF):                                            # espalha o empurrão nas vizinhas (sem degrau)
        for j in range(max(0, i - 3), min(NF, i + 4)):
            if j < 3 or j >= NF - 3: continue
            f_, n_ = push[i]
            if f_ <= 0: continue
            pes = 1.0 - abs(i - j) / 4.0
            for v in vin[j] + vout[j]: v.co += n_ * f_ * pes / max(1, 1)
mesh = bpy.data.meshes.new("ALCA_" + MOCHILA + "_Cruzada"); bm.normal_update(); bm.to_mesh(mesh); bm.free()
for f in mesh.polygons: f.use_smooth = True
velha = bpy.data.objects.get("ALCA_" + MOCHILA + "_Cruzada")
if velha: bpy.data.objects.remove(velha, do_unlink=True)
ob = bpy.data.objects.new("ALCA_" + MOCHILA + "_Cruzada", mesh); col.objects.link(ob); ob.parent = raiz; ob.matrix_parent_inverse = raiz.matrix_world.inverted()
# cor: mediana da textura da alça original (sRGB → linear)
import numpy as np
mat0 = alcas[0].data.materials[0] if alcas and alcas[0].data.materials else None
cor = np.array([0.85, 0.7, 0.78])
img = next((n.image for n in mat0.node_tree.nodes if n.type == 'TEX_IMAGE' and n.image), None) if mat0 and mat0.node_tree else None
if img is not None:
    w_, h_ = img.size; px = np.array(img.pixels[:]).reshape(h_, w_, 4); am = []
    for oa in alcas:
        uv = oa.data.uv_layers.active
        if uv: am += [px[int(uv.data[li].uv.y * h_) % h_, int(uv.data[li].uv.x * w_) % w_, :3] for f in oa.data.polygons for li in f.loop_indices]
    if am: cor = np.median(np.array(am), axis=0)
lin = [x / 12.92 if x <= 0.04045 else ((x + 0.055) / 1.055) ** 2.4 for x in (float(t) for t in cor)]
m2 = bpy.data.materials.get("ALCA_COR_" + MOCHILA) or bpy.data.materials.new("ALCA_COR_" + MOCHILA); m2.use_nodes = True
bs = m2.node_tree.nodes.get("Principled BSDF"); bs.inputs["Base Color"].default_value = (lin[0], lin[1], lin[2], 1); bs.inputs["Roughness"].default_value = 0.8
mesh.materials.append(m2)
comp = sum((b - a).length for a, b in zip(pts_a, pts_a[1:]))
minb = min(min((p - q).length for q in braco_vs[::4]) for p in pts_a)
mb = min((p - q).length for p in bag[::5] for q in braco_vs[::6])
print("alça: comprimento", round(comp, 2), "m; menor distância da alça ao braço", round(minb * 100, 1), "cm; da bolsa ao braço", round(mb * 100, 1), "cm; cor", [round(float(x), 3) for x in cor])
