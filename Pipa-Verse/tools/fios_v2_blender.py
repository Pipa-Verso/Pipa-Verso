# Fiação v2 (postes do GLB brazilian_streetlight, sem travessa) — 02/10/2026 — Eduardo: "tudo precisa ficar extremamente realista".
# 1) Remove a fiação antiga: fitas finas (liso_222222 ou qualquer material) compridas, bem acima do chão, em qualquer objeto;
#    e os tocos de fio presos nos PosteLuz_*. O objeto "Fios" antigo (meio-fio + fios misturados) perde só a parte de fio.
# 2) Gira travessa + isoladores de cada poste para ficarem perpendiculares à linha principal (lâmpada não muda).
# 3) Rede: cada poste liga aos vizinhos (≤ 24 m, até 3 ligações) + árvore geradora para não ficar ilha.
#    Por vão: 3 condutores de média tensão nos isoladores (catenária 2,5 %), cabo de baixa tensão 1,5 m abaixo (3,5 %),
#    2 cabos de telecom 2,3 m abaixo (4,5 % e 5 %). Ramais de serviço do nível de BT até a fachada das casas a ≤ 14 m.
# Tubos de 6 lados; um objeto por vão (Fios_a_b) e um por ramal (Ramal_casa) na coleção "Fiacao". Roda via tools/bl.sh.
import bpy, bmesh, json, math, os, collections, time, numpy as np
from mathutils import Vector, Matrix
from mathutils.bvhtree import BVHTree

T0 = time.time()
T = r"D:\Pipa Verse\Pipa-Verse\tools"; PASTA = os.path.join(T, "fila_blender")
BL = [b for b in json.load(open(os.path.join(T, "blocos_colisao.json"), encoding="utf-8-sig")) if b["n"] != "Cuboid_0" and max(b["sx"], b["sz"]) < 15 and b["sy"] < 30]
BD = {b["n"]: b for b in BL}
sc = bpy.context.scene; vl = bpy.context.view_layer
dg = bpy.context.evaluated_depsgraph_get()
arv = {n: BVHTree.FromObject(bpy.data.objects[n], dg) for n in ("Morro_miolo", "Morro_anel", "inst24_1_tri_pedra_fff4e0_1_1_n")}
def chao(x, y):
    melhor = None
    for n, t in arv.items():
        h = t.ray_cast(Vector((x, y, 600)), Vector((0, 0, -1)))
        if h[0] is not None and (melhor is None or h[0].z > melhor): melhor = h[0].z
    return melhor if melhor is not None else 0.0


def dados(me):
    nf = len(me.polygons)
    lv = np.empty(len(me.loops), np.int32); me.loops.foreach_get("vertex_index", lv)
    ls = np.empty(nf, np.int32); me.polygons.foreach_get("loop_start", ls); lt = np.empty(nf, np.int32); me.polygons.foreach_get("loop_total", lt)
    mi = np.empty(nf, np.int32); me.polygons.foreach_get("material_index", mi)
    co = np.empty(len(me.vertices) * 3, np.float32); me.vertices.foreach_get("co", co); co = co.reshape(-1, 3)
    uv = None
    if me.uv_layers:
        uv = np.empty(len(me.loops) * 2, np.float32); me.uv_layers[0].data.foreach_get("uv", uv); uv = uv.reshape(-1, 2)
    return lv, ls, lt, mi, co, uv


def manter_faces(ob, manter):
    lv, ls, lt, mi, co, uv = dados(ob.data); me = ob.data
    manter = np.array(sorted(manter), dtype=np.int64)
    loops = np.concatenate([np.arange(s, s + t) for s, t in zip(ls[manter], lt[manter])]) if len(manter) else np.zeros(0, np.int32)
    vids = lv[loops]; uniq, inv = np.unique(vids, return_inverse=True)
    novo = bpy.data.meshes.new(me.name + "_s")
    novo.vertices.add(len(uniq)); novo.vertices.foreach_set("co", co[uniq].ravel())
    novo.loops.add(len(loops)); novo.loops.foreach_set("vertex_index", inv.astype(np.int32))
    novo.polygons.add(len(manter))
    if len(manter):
        novo.polygons.foreach_set("loop_start", np.concatenate([[0], np.cumsum(lt[manter])[:-1]]).astype(np.int32))
        novo.polygons.foreach_set("material_index", mi[manter])
    if uv is not None:
        l = novo.uv_layers.new(name="UV"); l.data.foreach_set("uv", uv[loops].ravel())
    for m in me.materials: novo.materials.append(m)
    novo.update(); novo.validate(); ob.data = novo
    if me.users == 0: bpy.data.meshes.remove(me)


# ---------------------------------------------------------------- 1) fiação antiga fora
print("removendo fiação antiga...")
n_rem = 0; n_obj = 0
for ob in list(bpy.data.objects):
    if ob.type != 'MESH' or ob.name.startswith(("Morro", "inst24", "Mata_", "Vaso_")) or ob.get("caminho_unity", "").startswith(("MataEncosta/", "ChaoIrregular/", "ModelosCenario/", "Vasos/", "Escadas")): continue
    me = ob.data; nf = len(me.polygons)
    if nf == 0: continue
    mats = [m.name if m else "" for m in me.materials]
    e_poste = ob.name.startswith("PosteLuz_")
    if not e_poste and not any("222222" in m for m in mats) and ob.name != "Fios": continue
    lv, ls, lt, mi, co, uv = dados(me)
    M = np.array(ob.matrix_world); cow = co @ M[:3, :3].T + M[:3, 3]
    fl = np.repeat(np.arange(nf), lt); P = cow[lv]
    mn = np.full((nf, 3), 9e9); mx = np.full((nf, 3), -9e9)
    for k in range(3): np.minimum.at(mn[:, k], fl, P[:, k]); np.maximum.at(mx[:, k], fl, P[:, k])
    ext = np.hypot(mx[:, 0] - mn[:, 0], mx[:, 1] - mn[:, 1]); alt = mx[:, 2] - mn[:, 2]
    area = np.empty(nf, np.float32); me.polygons.foreach_get("area", area)
    fita = (ext >= 1.0) & (area / np.maximum(ext, 1e-3) <= 0.12)
    e222 = np.array([("222222" in mats[k]) if mats else False for k in mi])
    if e_poste: tirar = e222                                           # tocos de fio presos no poste
    elif ob.name == "Fios":
        cm = (mn + mx) / 2; alto = np.array([cm[f, 2] - chao(cm[f, 0], cm[f, 1]) > 5.0 for f in range(nf)]); tirar = fita & alto
    else:
        cm = (mn + mx) / 2; cand = np.nonzero(fita & e222)[0]
        alto = np.zeros(nf, bool)
        for f in cand: alto[f] = cm[f, 2] - chao(cm[f, 0], cm[f, 1]) > 4.0
        tirar = fita & e222 & alto
    if tirar.any():
        n_rem += int(tirar.sum()); n_obj += 1
        manter_faces(ob, np.nonzero(~tirar)[0])
        if len(ob.data.polygons) == 0: bpy.data.objects.remove(ob)
print(f"  faces de fio removidas: {n_rem} em {n_obj} objetos ({time.time()-T0:.0f}s)")

# ---------------------------------------------------------------- 2) postes novos: dados e rede
postes = []
for ob in sorted([o for o in bpy.data.objects if o.name.startswith("Poste_") and o.get("topo") is not None], key=lambda o: o.name):
    x, y = ob["poste_xy"]; postes.append({"ob": ob, "x": float(x), "y": float(y), "topo": float(ob["topo"]), "base": float(ob["topo"]) - 9.0})
n = len(postes); print("postes:", n)
P = np.array([[p["x"], p["y"]] for p in postes])
BXv = np.array([b["x"] for b in BL]); BZv = np.array([b["z"] for b in BL]); BSXv = np.array([b["sx"] for b in BL]); BSZv = np.array([b["sz"] for b in BL])
BY0v = np.array([b["y"] - b["sy"] / 2 for b in BL]); BY1v = np.array([b["y"] + b["sy"] / 2 for b in BL]); BAv = np.radians(np.array([b["yaw"] for b in BL])); CAv = np.cos(BAv); SAv = np.sin(BAv)
def em_casa(x, y, z, folga=0.2):
    dx = x - BXv; dz = y - BZv; lx = dx * CAv - dz * SAv; lz = dx * SAv + dz * CAv
    return bool(((z >= BY0v - folga) & (z <= BY1v + folga) & (np.abs(lx) <= BSXv / 2 - folga) & (np.abs(lz) <= BSZv / 2 - folga)).any())
def vao_livre(i, j):
    """o cabo mais baixo (telecom, topo-1.7, flecha 5 %) nao entra em casa e fica >= 4 m acima do chao/bloco"""
    a_, b_ = postes[i], postes[j]; L = D[i, j]
    pa = Vector((a_["x"], a_["y"], a_["topo"] - 1.7)); pb = Vector((b_["x"], b_["y"], b_["topo"] - 1.7))
    for k in range(1, 20):
        t = k / 20; q = pa.lerp(pb, t); q.z -= 4.0 * 0.05 * L * t * (1 - t)
        if k > 1 and k < 19 and em_casa(q.x, q.y, q.z): return False
        if q.z - chao(q.x, q.y) < 4.0: return False
    return True
D = np.hypot(P[:, None, 0] - P[None, :, 0], P[:, None, 1] - P[None, :, 1])
arestas = set(); grau = collections.Counter()
pares = sorted([(D[i, j], i, j) for i in range(n) for j in range(i + 1, n) if D[i, j] <= 24.0])
rejeitados = 0
for d, i, j in pares:
    if grau[i] >= 3 or grau[j] >= 3: continue
    if not vao_livre(i, j): rejeitados += 1; continue
    arestas.add((i, j)); grau[i] += 1; grau[j] += 1
pai = list(range(n))
def ach(q):
    while pai[q] != q: pai[q] = pai[pai[q]]; q = pai[q]
    return q
for i, j in arestas: pai[ach(i)] = ach(j)
for d, i, j in sorted([(D[i, j], i, j) for i in range(n) for j in range(i + 1, n)]):
    if ach(i) != ach(j) and d <= 80 and vao_livre(i, j): arestas.add((i, j)); pai[ach(i)] = ach(j); grau[i] += 1; grau[j] += 1
ilhas = len({ach(i) for i in range(n)})
arestas = sorted(arestas); print("vãos:", len(arestas), "rejeitados por casa/chao:", rejeitados, "circuitos separados:", ilhas, "comprimentos:", collections.Counter(int(D[i, j] // 10) * 10 for i, j in arestas))
for i in range(n):
    viz = [(D[i, j], j) for a_, b_ in arestas for j in ((b_,) if a_ == i else (a_,) if b_ == i else ())]
    v = P[max(viz)[1]] - P[i] if viz else np.array([1.0, 0.0]); postes[i]["ang"] = math.atan2(v[1], v[0]) + math.pi / 2   # perpendicular à linha

# ---------------------------------------------------------------- 4) materiais e geracao dos cabos
def material(nome, cor, rug=0.55):
    m = bpy.data.materials.get(nome)
    if m: return m
    m = bpy.data.materials.new(nome); m.use_nodes = True; b = m.node_tree.nodes["Principled BSDF"]
    b.inputs["Base Color"].default_value = (*cor, 1); b.inputs["Roughness"].default_value = rug; m.diffuse_color = (*cor, 1); return m
MAT_MT = material("Cabo_MT_aluminio", (0.32, 0.33, 0.34), 0.45); MAT_BT = material("Cabo_BT_preto", (0.02, 0.02, 0.022), 0.6); MAT_TEL = material("Cabo_telecom_preto", (0.03, 0.03, 0.03), 0.65)
col_f = bpy.data.collections.get("Fiacao") or bpy.data.collections.new("Fiacao")
if col_f.name not in sc.collection.children: sc.collection.children.link(col_f)
for o in list(col_f.objects): bpy.data.objects.remove(o)
cid = bpy.data.objects["Cidade_original"]

def catenaria(a, b, flecha, seg=14):
    pts = []
    for k in range(seg + 1):
        t = k / seg; pts.append(Vector((a[0] + (b[0] - a[0]) * t, a[1] + (b[1] - a[1]) * t, a[2] + (b[2] - a[2]) * t - 4.0 * flecha * t * (1 - t))))
    return pts

def tubo(bm, pts, raio, lados=6):
    aneis = []
    for k, p in enumerate(pts):
        d = (pts[min(k + 1, len(pts) - 1)] - pts[max(k - 1, 0)]).normalized()
        u = d.cross(Vector((0, 0, 1)));
        if u.length < 1e-4: u = Vector((1, 0, 0))
        u.normalize(); v = d.cross(u).normalized()
        aneis.append([bm.verts.new(p + (u * math.cos(2 * math.pi * q / lados) + v * math.sin(2 * math.pi * q / lados)) * raio) for q in range(lados)])
    for k in range(len(aneis) - 1):
        for q in range(lados):
            bm.faces.new((aneis[k][q], aneis[k][(q + 1) % lados], aneis[k + 1][(q + 1) % lados], aneis[k + 1][q]))

def objeto(nome, bm, mats):
    me = bpy.data.meshes.new(nome); bm.to_mesh(me); bm.free()
    for m in mats: me.materials.append(m)
    me.update(); me.validate(); me.polygons.foreach_set("use_smooth", [True] * len(me.polygons))
    ob = bpy.data.objects.new(nome, me); col_f.objects.link(ob); ob.parent = cid; return ob

def ponto_isolador(p, k):           # k = -1, 0, +1 (esquerda, centro, direita), no topo da travessa
    ang = p["ang"]; off = 1.0 * k
    return Vector((p["x"] + off * math.cos(ang), p["y"] + off * math.sin(ang), p["topo"] - 0.22))
def ponto_nivel(p, dz, lado):       # fixacao na haste (lado perpendicular a linha), dz abaixo do topo
    ang = p["ang"]; return Vector((p["x"] + 0.14 * lado * math.cos(ang), p["y"] + 0.14 * lado * math.sin(ang), p["topo"] - dz))

n_cabos = 0
for i, j in arestas:
    a_, b_ = postes[i], postes[j]; L = D[i, j]
    bm = bmesh.new()
    tubo(bm, catenaria(ponto_nivel(a_, 0.5, 1), ponto_nivel(b_, 0.5, 1), 0.035 * L), 0.018); n_cabos += 1        # BT multiplex
    tubo(bm, catenaria(ponto_nivel(a_, 1.4, -1), ponto_nivel(b_, 1.4, -1), 0.045 * L), 0.011); n_cabos += 1      # telecom 1
    tubo(bm, catenaria(ponto_nivel(a_, 1.7, -1), ponto_nivel(b_, 1.7, -1), 0.05 * L, 16), 0.009); n_cabos += 1   # telecom 2
    me_tmp = objeto(f"Fios_{a_['ob'].name[-2:]}_{b_['ob'].name[-2:]}", bm, [MAT_BT, MAT_TEL])
    nBT = 14 * 6
    for f in me_tmp.data.polygons: f.material_index = 0 if f.index < nBT else 1

# ---------------------------------------------------------------- 5) ramais de servico ate as casas
casas = []
for col in (bpy.data.collections.get("Casas").children if bpy.data.collections.get("Casas") else []):
    e = next((o for o in col.objects if o.type == 'EMPTY'), None)
    if not e or not e.get("blocos"): continue
    bl = [BD[b] for b in e["blocos"].split(",") if b in BD]
    if not bl or max(max(b["sx"], b["sz"]) for b in bl) < 2.5: continue      # degraus da escadaria de rua nao sao casas
    if max(b["y"] + b["sy"] / 2 for b in bl) - min(b["y"] - b["sy"] / 2 for b in bl) < 2.2: continue   # unidades baixas (degraus) tambem nao
    if not any(o.type == 'MESH' and ("Paredes" in o.name or "Tijolo" in o.name) for o in col.objects): continue   # sem parede = veiculo/mureta, nao e casa
    piso = min(b["y"] - b["sy"] / 2 for b in bl); topo = max(b["y"] + b["sy"] / 2 for b in bl)
    pe = [b for b in bl if b["y"] - b["sy"] / 2 < piso + 0.3]
    casas.append({"nome": col.name, "pe": pe, "piso": piso, "topo": topo})
def ponto_fachada(casa, px, py):
    """ponto na borda do bloco do pe mais proximo do poste, a 3 m do piso (ou 0,4 m abaixo do topo)"""
    melhor = None
    for b in casa["pe"]:
        a = math.radians(b["yaw"]); dx, dz = px - b["x"], py - b["z"]
        lx = dx * math.cos(a) - dz * math.sin(a); lz = dx * math.sin(a) + dz * math.cos(a)
        cx = max(-b["sx"] / 2, min(b["sx"] / 2, lx)); cz = max(-b["sz"] / 2, min(b["sz"] / 2, lz))
        if abs(lx) < b["sx"] / 2 and abs(lz) < b["sz"] / 2: continue      # poste dentro do bloco (nao deveria)
        wx = b["x"] + cx * math.cos(a) + cz * math.sin(a); wy = b["z"] - cx * math.sin(a) + cz * math.cos(a)
        d = math.hypot(wx - px, wy - py)
        if melhor is None or d < melhor[0]: melhor = (d, wx, wy)
    if melhor is None: return None
    z = min(casa["piso"] + 3.0, casa["topo"] - 0.4)
    return Vector((melhor[1], melhor[2], z)), melhor[0]
n_ram = 0
# 01/12/2026 (bug 6, APROVADO pelo Eduardo: "so fica poste a poste"): sem ramal de casa (Ramal_Casa_*). True = como antes.
RAMAIS_CASAS = globals().get("RAMAIS_CASAS", False)
# um ramal por CASA, do poste mais proximo (<= 22 m) cujo caminho esteja livre
for c in (casas if RAMAIS_CASAS else []):
    cands = []
    for p in postes:
        r_ = ponto_fachada(c, p["x"], p["y"])
        if r_ is None: continue
        pt, d = r_
        if d <= 22.0 and pt.z < p["topo"] - 1.2: cands.append((d, p, pt))
    cands.sort(key=lambda t: t[0])
    for d, p, pt in cands[:3]:
        a0 = ponto_nivel(p, 0.5, 1 if ((pt.x - p["x"]) * math.cos(p["ang"]) + (pt.y - p["y"]) * math.sin(p["ang"])) >= 0 else -1)
        livre = True
        for k in range(2, 9):
            t = k / 10; q = a0.lerp(pt, t); q.z -= 4.0 * 0.03 * d * t * (1 - t)
            if em_casa(q.x, q.y, q.z, 0.15) and not (pt - q).length < 1.5: livre = False; break
        if not livre: continue
        bm = bmesh.new(); tubo(bm, catenaria(a0, pt, 0.03 * d, 10), 0.008); n_ram += 1
        objeto(f"Ramal_{c['nome']}_{p['ob'].name[-2:]}", bm, [MAT_BT]); break
print(f"cabos entre postes: {n_cabos} em {len(arestas)} vãos; ramais: {n_ram} ({time.time()-T0:.0f}s)")
bpy.ops.wm.save_mainfile()
w = bpy.context.window_manager.windows[0]; a_ = [xx for xx in w.screen.areas if xx.type == 'VIEW_3D'][0]; r_ = [xx for xx in a_.regions if xx.type == 'WINDOW'][0]
sp = a_.spaces.active; rv = sp.region_3d
def foto(nome, loc, dist, dirv):
    rv.view_location = Vector(loc); rv.view_distance = dist; rv.view_rotation = Vector(dirv).normalized().to_track_quat('Z', 'Y')
    with bpy.context.temp_override(window=w, area=a_, region=r_): bpy.ops.render.opengl(view_context=True)
    bpy.data.images["Render Result"].save_render(os.path.join(PASTA, nome))
p0 = postes[5]
foto("x_cabeca.png", (p0["x"], p0["y"], p0["topo"] - 1.2), 7, (0.7, -0.6, 0.35))
foto("x_rua.png", (0, 45, 8), 70, (0.1, 0.9, 0.35))
foto("x_vao.png", (p0["x"] + 7, p0["y"], p0["topo"] - 1.5), 16, (0.3, -0.9, 0.25))
foto("x_geral.png", (0, -20, 10), 150, (0.3, 0.8, 0.55))
print("ok", round(time.time() - T0, 1), "s")
