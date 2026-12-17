# Lago v3 (05/10/2026, Eduardo: "bordas chapadas, vetorizadas; córrego da nascente completamente não natural").
# Roda no Blender do lago (Lago_Reelo.blend, fila tools/lago) depois de exec(terreno_ruas.py) + exec(lago_floresta.py) (altura_lago, lago_dn, hh, AGUA_Z...).
# 1) RIACHO NATURAL: caminho sinuoso (spline pelos pontos RIACHO + meandros irregulares), leito escavado com fundo e barrancos de largura variável,
#    descendo sempre (nunca sobe) até entrar no lago; malha própria "Leito_riacho" (corredor de 28 m, 0,7 m de resolução) que se apoia no terreno
#    original (raio na malha) e corta as faces do terreno por baixo; água "Riacho_agua" dentro do leito, emenda no nível do lago na foz;
#    pedras e seixos nas margens e no leito.
# 2) CHÃO MISTURADO: atributo de cor "Mistura" por vértice (R terra/barranco, G areia úmida, B cascalho/lodo; grama = o resto) calculado pela
#    altura em relação à água + distância ao riacho + ruído (manchas irregulares, sem faixas). Um único material "Terreno_mistura" nas 4 malhas
#    de chão; no Unity vira o shader PipaVerse/TerrenoMistura. NÃO salva sozinho.
import bpy, bmesh, math, random, os
import numpy as np
from mathutils import Vector, Matrix, noise, kdtree
from mathutils.bvhtree import BVHTree

rnd = random.Random(33)
TERRENOS = ["Chao_grama_cidade", "Chao_lago", "Chao_lago_margem"]

def ss(a, b, x):
    t = min(1.0, max(0.0, (x - a) / (b - a))); return t * t * (3 - 2 * t)

# ---------------- 1. caminho do riacho
def catmull(pts, passo):
    P = [Vector((p[0], p[1])) for p in pts]; P = [P[0] * 2 - P[1]] + P + [P[-1] * 2 - P[-2]]; out = []
    for i in range(1, len(P) - 2):
        p0, p1, p2, p3 = P[i - 1], P[i], P[i + 1], P[i + 2]; n = max(2, int((p2 - p1).length / passo))
        for k in range(n):
            t = k / n; t2, t3 = t * t, t * t * t
            out.append(0.5 * ((2 * p1) + (-p0 + p2) * t + (2 * p0 - 5 * p1 + 4 * p2 - p3) * t2 + (-p0 + 3 * p1 - 3 * p2 + p3) * t3))
    out.append(P[-2]); return out

foz = Vector(RIACHO[-1]); antes = Vector(RIACHO[-2]); dirf = (foz - antes).normalized()
base_pts = list(RIACHO) + [tuple(foz + dirf * 14)]                    # entra 14 m no lago
cam = catmull(base_pts, 0.5)
# meandros: deslocamento lateral irregular (mais forte no meio, some na nascente e na foz)
L = [0.0]
for a, b in zip(cam[:-1], cam[1:]): L.append(L[-1] + (b - a).length)
tot = L[-1]; mea = []
for i, p in enumerate(cam):
    t = cam[min(i + 1, len(cam) - 1)] - cam[max(i - 1, 0)]; t.normalize(); nrm = Vector((-t.y, t.x)); s = L[i]
    amp = ss(0, 40, s) * ss(0, 30, tot - s)
    off = amp * (4.5 * math.sin(s / 21 + 0.7) + 2.2 * math.sin(s / 8.3 + 2.1) + 1.5 * noise.noise(Vector((s * 0.05, 3.3, 0))))
    mea.append(p + nrm * off)
cam = catmull([tuple(p) for p in mea[::8]] + [tuple(mea[-1])], 0.7)
L = [0.0]
for a, b in zip(cam[:-1], cam[1:]): L.append(L[-1] + (b - a).length)
tot = L[-1]; N = len(cam)
kd = kdtree.KDTree(N)
for i, p in enumerate(cam): kd.insert((p.x, p.y, 0), i)
kd.balance()
def perto(x, y):
    co, i, d = kd.find((x, y, 0)); return d, i

# superfície original (antes de cortar) para apoiar o leito
bvhs = []
for n in TERRENOS:
    o = bpy.data.objects[n]; bm = bmesh.new(); bm.from_mesh(o.data); bm.transform(o.matrix_world); bvhs.append(BVHTree.FromBMesh(bm)); bm.free()
def chao(x, y):
    best = None
    for b in bvhs:
        h = b.ray_cast(Vector((x, y, 300)), Vector((0, 0, -1)), 1000)
        if h[0] is not None and (best is None or h[0].z > best): best = h[0].z
    return best if best is not None else (hh(x, y) or 0.0)

# perfil do leito ao longo do caminho: fundo = chão - profundidade, sempre descendo da nascente para a foz
g = [chao(p.x, p.y) for p in cam]
wb = [1.1 + 0.7 * (0.5 + 0.5 * noise.noise(Vector((L[i] * 0.04, 7.1, 0)))) + 0.8 * ss(tot - 60, tot, L[i]) for i in range(N)]   # meia-largura do fundo (alarga na foz)
bk = [4.2 + 2.2 * (0.5 + 0.5 * noise.noise(Vector((L[i] * 0.03, 1.9, 0)))) + 5.0 * ss(tot - 75, tot - 15, L[i]) for i in range(N)]   # barranco largo; na foz bem aberto (sem degrau na beira)   # barranco largo = inclinacao suave, sem dentes na malha                                  # largura do barranco
prof = [0.9 + 0.5 * (0.5 + 0.5 * noise.noise(Vector((L[i] * 0.02, 4.4, 0)))) for i in range(N)]
leito = []
for i in range(N):
    z = g[i] - prof[i]
    if leito: z = min(z, leito[-1] - 0.004)
    leito.append(z)
for i in range(N):                                                       # na foz o fundo entra abaixo do lago
    if lago_dn(cam[i].x, cam[i].y) < 1.16: leito[i] = min(leito[i], AGUA_Z - 0.45 - 0.6 * ss(1.16, 1.0, lago_dn(cam[i].x, cam[i].y)))
agua = [max(leito[i] + 0.28 + 0.06 * noise.noise(Vector((L[i] * 0.1, 2.0, 0))), AGUA_Z) for i in range(N)]   # nunca abaixo do lago (na foz o lago entra no leito)
for i in range(1, N): agua[i] = min(agua[i], agua[i - 1])                # a água nunca sobe rio abaixo

# ---------------- 2. leito escavado NO PROPRIO TERRENO (v4, 05/10: sem malha sobreposta e sem recorte em escada -> sem serrilhado)
def para_cima(m):                          # faces viradas para cima (o Unity nao desenha o verso)
    b_ = bmesh.new(); b_.from_mesh(m); b_.normal_update(); n_ = 0
    for f_ in b_.faces:
        if f_.normal.z < 0: f_.normal_flip(); n_ += 1
    b_.to_mesh(m); b_.free(); m.update(); return n_
def dist_seg(x, y):
    """Distancia REAL ate a linha do riacho (segmento), nao ate o ponto mais proximo: com pontos a 0,7 m a distancia
    ao ponto oscila e desenhava dentes de 0,7 m na margem. Devolve (d, i, t) para interpolar largura/fundo."""
    _, i = perto(x, y); best = (1e9, i, 0.0); P = Vector((x, y))
    for a in (i - 1, i):
        if a < 0 or a + 1 >= N: continue
        A, B = cam[a], cam[a + 1]; AB = B - A; ll = AB.length_squared
        t = 0.0 if ll == 0 else max(0.0, min(1.0, (P - A).dot(AB) / ll)); d = (A + AB * t - P).length
        if d < best[0]: best = (d, a, t)
    return best
def lerp_(arr, i, t): return arr[i] * (1 - t) + arr[min(i + 1, N - 1)] * t
def perfil(x, y, h):
    d, i, t = dist_seg(x, y); w_ = lerp_(wb, i, t); lim = w_ + lerp_(bk, i, t)
    if d >= lim + 0.7: return h
    e = d + 0.9 * noise.noise(Vector((x * 0.07, y * 0.07, 1.0)))          # borda ondulada larga (nao serrilhada)
    tt = ss(w_, lim, e); fundo = lerp_(leito, i, t) + 0.05 * noise.noise(Vector((x * 0.25, y * 0.25, 5.0)))
    return min(h, fundo * (1 - tt) + h * tt)
velho = bpy.data.objects.get("Leito_riacho")
if velho: bpy.data.objects.remove(velho, do_unlink=True)
# 2a) malhas finas (grade de 1 m e margem polar): so desloca os vertices
for n in ("Chao_lago", "Chao_lago_margem"):
    o = bpy.data.objects[n]; me_ = o.data; nmud = 0
    for v in me_.vertices:
        z = perfil(v.co.x, v.co.y, v.co.z)
        if z < v.co.z - 1e-4: v.co.z = z; nmud += 1
    me_.update(); print(n, "vertices escavados:", nmud)
# 2b) grade grossa (4 m): as celulas perto do riacho viram uma malha de 0,5 m costurada nas bordas (mesmos pontos nas arestas, sem sobrepor)
X0, Y0, CEL, S = -552.0, -480.0, 4.0, 8
og = bpy.data.objects["Chao_grama_cidade"]; bm = bmesh.new(); bm.from_mesh(og.data)
celulas = {}; tira = []
for f in bm.faces:
    c = f.calc_center_median()
    if perto(c.x, c.y)[0] > 14.5: continue
    j = int(math.floor((c.x - X0) / CEL)); i = int(math.floor((c.y - Y0) / CEL))
    z = {}
    for v in f.verts: z[(round((v.co.y - Y0) / CEL) - i, round((v.co.x - X0) / CEL) - j)] = v.co.z
    if len(z) == 4: celulas[(i, j)] = z; tira.append(f)
bmesh.ops.delete(bm, geom=tira, context='FACES'); bm.to_mesh(og.data); bm.free(); og.data.update()
idx = {}; Vf = []; Ff = []
def vid(I, J, zb):
    k = (I, J)
    if k not in idx:
        x, y = X0 + J * CEL / S, Y0 + I * CEL / S; idx[k] = len(Vf); Vf.append((x, y, perfil(x, y, zb)))
    return idx[k]
for (i, j), z in celulas.items():
    for a in range(S + 1):
        for b in range(S + 1):
            u, w = b / S, a / S
            zb = (z[(0, 0)] * (1 - u) + z[(0, 1)] * u) * (1 - w) + (z[(1, 0)] * (1 - u) + z[(1, 1)] * u) * w
            vid(i * S + a, j * S + b, zb)
    for a in range(S):
        for b in range(S):
            I, J = i * S + a, j * S + b
            Ff.append((idx[(I, J)], idx[(I, J + 1)], idx[(I + 1, J + 1)], idx[(I + 1, J)]))
mr_ = bpy.data.meshes.new("Chao_riacho"); mr_.from_pydata(Vf, [], Ff); mr_.validate(); mr_.update(); para_cima(mr_)
velho = bpy.data.objects.get("Chao_riacho")
if velho: bpy.data.objects.remove(velho, do_unlink=True)
bpy.data.collections["Terreno"].objects.link(bpy.data.objects.new("Chao_riacho", mr_))
print("grade grossa: %d celulas de 4 m trocadas por %d faces de 0,5 m" % (len(celulas), len(Ff)))
F = Ff; cortadas = {"Chao_grama_cidade": len(celulas)}

# ---------------- 3. água do riacho
Va = []; Fa = []; na = 9
for i, p in enumerate(cam):
    t = cam[min(i + 1, N - 1)] - cam[max(i - 1, 0)]; t.normalize(); nrm = Vector((-t.y, t.x)); w = wb[i] + 0.45 * bk[i]
    for k in range(na):
        d = -w + 2 * w * k / (na - 1); q = p + nrm * d; Va.append((q.x, q.y, agua[i]))
for i in range(N - 1):
    if lago_dn(cam[i].x, cam[i].y) < 1.30: break                      # onde existe a agua do lago (ate dn 1,32) ela cobre (sem dupla transparencia)
    for k in range(na - 1):
        a = i * na + k; Fa.append((a, a + 1, a + na + 1, a + na))
oa = bpy.data.objects["Riacho_agua"]; olda = oa.data; ma = bpy.data.meshes.new("Riacho_agua"); ma.from_pydata(Va, [], Fa); ma.validate(); ma.update()
bm_ = bmesh.new(); bm_.from_mesh(ma); bmesh.ops.delete(bm_, geom=[v for v in bm_.verts if not v.link_faces], context='VERTS'); bm_.to_mesh(ma); bm_.free()
print("agua do riacho: faces viradas", para_cima(ma))
for m in olda.materials: ma.materials.append(m)
oa.data = ma; bpy.data.meshes.remove(olda)

# ---------------- 4. pedras e seixos do riacho (somam às do lago)
pedra = bpy.data.materials["Pedra_rocha"]
var = []
for v in range(6):
    b = bmesh.new(); bmesh.ops.create_icosphere(b, subdivisions=3, radius=1.0); sem = Vector((v * 2.7, v * 1.9, v * 3.3))
    for vert in b.verts:
        p_ = vert.co.copy(); d_ = 1 + 0.28 * noise.noise(p_ * 0.9 + sem) + 0.12 * noise.noise(p_ * 2.4 + sem); d_ = max(0.78, min(1.32, d_))
        vert.co = Vector((p_.x * d_ * 1.3, p_.y * d_, p_.z * d_ * 0.6))
    var.append(b)
op = bpy.data.objects["Pedras_lago"]; bmp = bmesh.new(); bmp.from_mesh(op.data); npd = 0
for k in range(170):
    i = rnd.randrange(N); p = cam[i]; t = cam[min(i + 1, N - 1)] - cam[max(i - 1, 0)]; t.normalize(); nrm = Vector((-t.y, t.x))
    lado = rnd.choice((-1, 1)); dd = rnd.uniform(0, wb[i] + bk[i] * 0.9) * lado; q = p + nrm * dd
    s = rnd.uniform(0.25, 0.7) if k % 4 else rnd.uniform(0.8, 1.8)
    z = leito[i] if abs(dd) < wb[i] else chao(q.x, q.y) * 0 + leito[i] + (g[i] - leito[i]) * ss(wb[i], wb[i] + bk[i], abs(dd))
    tb = var[rnd.randrange(6)].copy()
    bmesh.ops.transform(tb, matrix=Matrix.Translation((q.x, q.y, z - 0.3 * s)) @ Matrix.Rotation(rnd.uniform(0, 6.28), 4, 'Z') @ Matrix.Scale(s, 4), verts=tb.verts)
    m_ = bpy.data.meshes.new("_s"); tb.to_mesh(m_); tb.free(); bmp.from_mesh(m_); bpy.data.meshes.remove(m_); npd += 1
bmp.to_mesh(op.data); bmp.free(); op.data.update()
# UV de caixa de novo (as pedras novas entraram sem UV)
mp = op.data
co = np.empty(len(mp.vertices) * 3, np.float32); mp.vertices.foreach_get("co", co); co = co.reshape(-1, 3)
li = np.empty(len(mp.loops), np.int32); mp.loops.foreach_get("vertex_index", li); p_ = co[li]
pn = np.empty(len(mp.polygons) * 3, np.float32); mp.polygons.foreach_get("normal", pn); pn = pn.reshape(-1, 3)
lt = np.empty(len(mp.polygons), np.int32); mp.polygons.foreach_get("loop_total", lt); ax = np.repeat(np.abs(pn).argmax(1), lt)
u = np.where(ax == 0, p_[:, 1], p_[:, 0]); v_ = np.where(ax == 2, p_[:, 1], p_[:, 2])
uvl = mp.uv_layers.active or mp.uv_layers.new(name="UVMap"); uvl.data.foreach_set("uv", (np.stack([u, v_], 1) / 3.0).astype(np.float32).ravel())
mp.polygons.foreach_set("use_smooth", [True] * len(mp.polygons)); mp.materials.clear(); mp.materials.append(pedra)
for b in var: b.free()

# ---------------- 5. mistura do chão (cor por vértice) + material único
def mistura(x, y, z):
    n1 = noise.noise(Vector((x * 0.11, y * 0.11, 0.5))); n2 = noise.noise(Vector((x * 0.45, y * 0.45, 2.5))); n3 = noise.noise(Vector((x * 1.6, y * 1.6, 7.5)))
    terra = areia = casc = 0.0
    # lago: pela altura em relação à água (segue o contorno real), com ruído quebrando as bordas
    if lago_dn(x, y) < 1.75:
        hw = z - AGUA_Z
        casc = max(casc, ss(0.12 + 0.08 * n2, -0.30, hw))                                   # cascalho/lodo no raso e no fundo
        areia = max(areia, math.exp(-((hw - 0.10 - 0.06 * n1) / (0.26 + 0.10 * n2)) ** 2))   # areia úmida na linha d'água
        terra = max(terra, ss(1.25 + 0.6 * n1, 0.25, hw) * ss(-0.1, 0.25, hw) * (0.75 + 0.35 * n2))  # barranco de terra que some na grama
    # riacho: pela distância ao leito
    d, i, t_ = dist_seg(x, y)
    if d < 14:
        lim = lerp_(wb, i, t_) + lerp_(bk, i, t_)
        casc = max(casc, ss(wb[i] + 0.6, wb[i] - 0.4, d + 0.5 * n3))
        areia = max(areia, ss(lim, wb[i], d + 0.6 * n2) * 0.7)
        terra = max(terra, ss(lim + 2.5 + 1.5 * n1, lim - 0.5, d) * (0.7 + 0.3 * n2))
    # manchas de terra soltas na grama perto da água
    terra = max(terra, ss(0.45, 0.75, n2) * 0.6 * (1.0 if (lago_dn(x, y) < 1.6 or d < 16) else 0.0))
    s_ = terra + areia + casc
    if s_ > 1: terra, areia, casc = terra / s_, areia / s_, casc / s_
    return (terra, areia, casc, 1.0)

mat = bpy.data.materials.get("Terreno_mistura") or bpy.data.materials.new("Terreno_mistura"); mat.use_nodes = True; nt = mat.node_tree
for x in list(nt.nodes): nt.nodes.remove(x)
out = nt.nodes.new("ShaderNodeOutputMaterial"); bs = nt.nodes.new("ShaderNodeBsdfPrincipled"); nt.links.new(bs.outputs[0], out.inputs[0]); bs.inputs["Roughness"].default_value = 0.9
attr = nt.nodes.new("ShaderNodeVertexColor"); attr.layer_name = "Mistura"; sep = nt.nodes.new("ShaderNodeSeparateColor"); nt.links.new(attr.outputs[0], sep.inputs[0])
uv = nt.nodes.new("ShaderNodeTexCoord")
def tex(base, escala):
    mp_ = nt.nodes.new("ShaderNodeMapping"); mp_.inputs["Scale"].default_value = (1 / escala, 1 / escala, 1)
    nt.links.new(uv.outputs["Object"], mp_.inputs[0]); t = nt.nodes.new("ShaderNodeTexImage")
    t.image = bpy.data.images.load(os.path.join(TEX, base + "_cor.jpg"), check_existing=True); t.projection = 'FLAT'; nt.links.new(mp_.outputs[0], t.inputs[0]); return t
cg, ct, ca, cc = tex("grama", 4.0), tex("terra", 3.0), tex("areia", 2.5), tex("cascalho", 1.5)
cor = cg.outputs[0]
for t, ch in ((ct, 0), (ca, 1), (cc, 2)):
    mx = nt.nodes.new("ShaderNodeMix"); mx.data_type = 'RGBA'; nt.links.new(sep.outputs[ch], mx.inputs[0]); nt.links.new(cor, mx.inputs[6]); nt.links.new(t.outputs[0], mx.inputs[7]); cor = mx.outputs[2]
nt.links.new(cor, bs.inputs["Base Color"])
mat["unity_shader"] = "PipaVerse/TerrenoMistura"
for n in TERRENOS + ["Chao_riacho"]:
    o = bpy.data.objects[n]; m_ = o.data
    ca_ = m_.color_attributes.get("Mistura") or m_.color_attributes.new("Mistura", 'FLOAT_COLOR', 'POINT')
    cols = []
    for v in m_.vertices:
        w_ = o.matrix_world @ v.co; cols.extend(mistura(w_.x, w_.y, w_.z))
    ca_.data.foreach_set("color", cols); m_.color_attributes.active_color = ca_
    m_.materials.clear(); m_.materials.append(mat)
    if not m_.uv_layers:
        co_ = np.array([v.co[:2] for v in m_.vertices]) / 4.0; li_ = np.empty(len(m_.loops), np.int32); m_.loops.foreach_get("vertex_index", li_)
        m_.uv_layers.new(name="UVMap").data.foreach_set("uv", co_[li_].astype(np.float32).ravel())
    m_.polygons.foreach_set("material_index", [0] * len(m_.polygons)); m_.polygons.foreach_set("use_smooth", [True] * len(m_.polygons)); m_.update()
print("riacho: %.0f m, %d amostras; leito %d faces; água %d faces; pedras do riacho %d; faces cortadas %s" % (tot, N, len(F), len(Fa), npd, cortadas))
print("fundo do riacho: nascente %.1f m -> foz %.2f m (água %.2f)" % (leito[0], leito[-1], agua[-1]))
