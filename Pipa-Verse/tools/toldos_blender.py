# Toldos (02/10/2026, Eduardo): remover TODOS os toldos listrados da vila e refazer, só nas lojas da avenida, toldos de lona
# retrátil realistas (lona lisa inclinada com leve barriga, sanefa ondulada na frente, braços/barra/tubo de alumínio).
# Toldo antigo = lajotas de metal pintado branco (e9e4da) + azul (3a9de3) com suportes de madeira clara (efe2c6).
# Loja da avenida = toldo cuja frente dá para a avenida (centro em Y 53..58, abrindo para +Y). Roda via tools/bl.sh.
import bpy, bmesh, json, math, os, random, collections, time
import numpy as np
from mathutils import Vector, Matrix

T0 = time.time(); random.seed(31)
RAIZ = r"D:\Pipa Verse\Pipa-Verse"; T = os.path.join(RAIZ, "tools"); PASTA = os.path.join(T, "fila_blender")
MAT_TOLDO = ("e9e4da", "3a9de3"); MAT_SUPORTE = "efe2c6"
AV_Y0, AV_Y1 = 53.0, 58.5
CORES = {"azul": (0.05, 0.12, 0.45), "vermelho": (0.55, 0.05, 0.05), "laranja": (0.75, 0.28, 0.05), "verde": (0.05, 0.30, 0.12), "amarelo": (0.80, 0.60, 0.05), "bordo": (0.35, 0.04, 0.10), "cinza": (0.22, 0.22, 0.24)}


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


# ---------------------------------------------------------------- 1) faces dos toldos antigos
faces = []   # (obj, f, cx, cy, z0, z1, mat)
sup = []     # suportes de madeira: (obj, f, cx, cy, z0, z1)
for ob in bpy.data.objects:
    if ob.type != 'MESH' or not ob.data.materials or ob.data.name.startswith(("PlantaGLB", "CaixaGLB", "PosteGLB")) or ob.name.startswith(("Morro", "Ramal", "Fios", "Poste", "inst24")): continue
    mats = [m.name if m else "" for m in ob.data.materials]
    e_toldo = [any(k in m for k in MAT_TOLDO) for m in mats]; e_sup = [MAT_SUPORTE in m for m in mats]
    if not any(e_toldo) and not any(e_sup): continue
    lv, ls, lt, mi, co, uv = dados(ob.data); nf = len(ob.data.polygons)
    M = np.array(ob.matrix_world); cow = co @ M[:3, :3].T + M[:3, 3]
    fl = np.repeat(np.arange(nf), lt); P = cow[lv]
    mn = np.full((nf, 3), 9e9); mx = np.full((nf, 3), -9e9)
    for k in range(3): np.minimum.at(mn[:, k], fl, P[:, k]); np.maximum.at(mx[:, k], fl, P[:, k])
    for f in range(nf):
        if e_toldo[mi[f]]: faces.append((ob, f, (mn[f, 0] + mx[f, 0]) / 2, (mn[f, 1] + mx[f, 1]) / 2, mn[f, 2], mx[f, 2], mats[mi[f]]))
        elif e_sup[mi[f]]: sup.append((ob, f, (mn[f, 0] + mx[f, 0]) / 2, (mn[f, 1] + mx[f, 1]) / 2, mn[f, 2], mx[f, 2]))
# agrupa faces de toldo por proximidade (0,7 m em XY, 0,5 m em Z)
grupos = []
for fc in faces:
    for g in grupos:
        if abs(g["z"] - fc[4]) < 0.5 and min(math.hypot(fc[2] - x, fc[3] - y) for x, y in g["pts"][-40:]) < 0.7:
            g["f"].append(fc); g["pts"].append((fc[2], fc[3])); break
    else: grupos.append({"z": fc[4], "f": [fc], "pts": [(fc[2], fc[3])]})
toldos = []
for g in grupos:
    xs = [p[0] for p in g["pts"]]; ys = [p[1] for p in g["pts"]]; mats_g = {fc[6][-14:-8] for fc in g["f"]}
    w_ = max(xs) - min(xs); d_ = max(ys) - min(ys)
    if len(mats_g) < 2 or max(w_, d_) < 0.8 or min(w_, d_) > 2.0: continue
    toldos.append({"x0": min(xs), "x1": max(xs), "y0": min(ys), "y1": max(ys), "z0": min(fc[4] for fc in g["f"]), "z1": max(fc[5] for fc in g["f"]), "f": g["f"]})
print(f"toldos antigos encontrados: {len(toldos)}")
# casa de cada toldo (pelo objeto da maioria das faces) e direção de abertura (lado curto, para fora da casa)
B = {b["n"]: b for b in json.load(open(os.path.join(T, "blocos_colisao.json"), encoding="utf-8-sig"))}
casa_centro = {}
for col in bpy.data.collections["Casas"].children:
    e = next((o for o in col.objects if o.type == 'EMPTY'), None)
    if e and e.get("blocos"):
        bl = [B[b] for b in e["blocos"].split(",") if b in B]
        if bl: casa_centro[col.name] = (np.mean([b["x"] for b in bl]), np.mean([b["z"] for b in bl]), e, col)
retirar = collections.defaultdict(set); lojas = []
for t in toldos:
    for fc in t["f"]: retirar[fc[0].name].add(fc[1])
    cx, cy = (t["x0"] + t["x1"]) / 2, (t["y0"] + t["y1"]) / 2
    # suportes de madeira logo abaixo do toldo e dentro da pegada (+0,4 m)
    for s in sup:
        if t["x0"] - 0.4 <= s[2] <= t["x1"] + 0.4 and t["y0"] - 0.4 <= s[3] <= t["y1"] + 0.4 and t["z0"] - 1.2 <= s[5] <= t["z1"] + 0.1: retirar[s[0].name].add(s[1])
    nome_casa = collections.Counter(fc[0].parent.name if fc[0].parent else "-" for fc in t["f"]).most_common(1)[0][0]
    if nome_casa not in casa_centro:   # toldo solto (Rua): casa mais próxima
        nome_casa = min(casa_centro, key=lambda n: math.hypot(casa_centro[n][0] - cx, casa_centro[n][1] - cy))
    ccx, ccy, e, col = casa_centro[nome_casa]
    larg_x = t["x1"] - t["x0"]; larg_y = t["y1"] - t["y0"]
    if larg_x >= larg_y: d = Vector((0, 1 if cy > ccy else -1, 0)); largura = larg_x; parede = t["y0"] if d.y > 0 else t["y1"]
    else: d = Vector((1 if cx > ccx else -1, 0, 0)); largura = larg_y; parede = t["x0"] if d.x > 0 else t["x1"]
    avenida = AV_Y0 <= cy <= AV_Y1 and d.y > 0
    if avenida: lojas.append({"casa": nome_casa, "e": e, "col": col, "cx": cx, "cy": cy, "d": d, "largura": largura + 0.5, "parede": parede, "z": t["z1"]})
n_faces = sum(len(v) for v in retirar.values())
for nome, fs in retirar.items():
    ob = bpy.data.objects[nome]; manter_faces(ob, set(range(len(ob.data.polygons))) - fs)
    if len(ob.data.polygons) == 0: bpy.data.objects.remove(ob)
print(f"faces de toldo/suporte removidas: {n_faces} em {len(retirar)} objetos; lojas da avenida: {len(lojas)}")

# ---------------------------------------------------------------- 2) toldos novos
def material(nome, cor, rug=0.75, metal=0.0):
    m = bpy.data.materials.get(nome)
    if m: return m
    m = bpy.data.materials.new(nome); m.use_nodes = True; b = m.node_tree.nodes["Principled BSDF"]
    b.inputs["Base Color"].default_value = (*cor, 1); b.inputs["Roughness"].default_value = rug; b.inputs["Metallic"].default_value = metal
    m.diffuse_color = (*cor, 1); return m
MAT_AL = material("Aluminio_toldo", (0.75, 0.76, 0.78), 0.35, 0.9)
for o in [o for o in bpy.data.objects if o.name.startswith("Toldo_")]: bpy.data.objects.remove(o)
cor_casa = {}
def caixa(bm, c, ex, ey, ez):
    vs = [bm.verts.new(c + Vector((sx * ex.x + sy * ey.x + sz * ez.x, sx * ex.y + sy * ey.y + sz * ez.y, sx * ex.z + sy * ey.z + sz * ez.z))) for sx in (-1, 1) for sy in (-1, 1) for sz in (-1, 1)]
    for q in ((0, 1, 3, 2), (4, 6, 7, 5), (0, 4, 5, 1), (2, 3, 7, 6), (0, 2, 6, 4), (1, 5, 7, 3)): bm.faces.new([vs[i] for i in q])
def tubo(bm, a, b, raio, lados=10):
    dd = (b - a).normalized(); u = dd.cross(Vector((0, 0, 1)))
    if u.length < 1e-4: u = Vector((1, 0, 0))
    u.normalize(); v = dd.cross(u).normalized()
    an = [[bm.verts.new(p + (u * math.cos(2 * math.pi * q / lados) + v * math.sin(2 * math.pi * q / lados)) * raio) for q in range(lados)] for p in (a, b)]
    for q in range(lados): bm.faces.new((an[0][q], an[0][(q + 1) % lados], an[1][(q + 1) % lados], an[1][q]))
    bm.faces.new(an[0][::-1]); bm.faces.new(an[1])
n = 0
for L in lojas:
    d = L["d"]; t = Vector((-d.y, d.x, 0)); W = max(1.6, min(L["largura"], 6.0)); PROF = 1.7; QUEDA = 0.55
    zw = L["z"] + 0.15                     # fixação na parede (um pouco acima do toldo antigo)
    # ponto da parede: projeta o centro do toldo antigo na linha da parede
    base = Vector((L["cx"], L["cy"], zw))
    if d.y: base.y = L["parede"]
    else: base.x = L["parede"]
    base = base + d * 0.03
    if L["casa"] not in cor_casa: cor_casa[L["casa"]] = random.choice(list(CORES))
    cor = cor_casa[L["casa"]]; mat_l = material("Lona_" + cor, CORES[cor], 0.8)
    # lona: grade 10 x 5 com barriga (sag) entre os braços e caimento
    bm = bmesh.new(); NW, ND = 10, 5; grade = []
    for i in range(NW + 1):
        u = i / NW; lin = []
        for j in range(ND + 1):
            v = j / ND
            p = base + t * ((u - 0.5) * W) + d * (v * PROF) + Vector((0, 0, -v * QUEDA))
            sag = 0.05 * math.sin(math.pi * u) * math.sin(math.pi * v) + 0.02 * math.sin(math.pi * v)
            lin.append(bm.verts.new(p - Vector((0, 0, sag))))
        grade.append(lin)
    for i in range(NW):
        for j in range(ND): bm.faces.new((grade[i][j], grade[i + 1][j], grade[i + 1][j + 1], grade[i][j + 1]))
    # sanefa ondulada na frente (altura 0,26 m, uma onda a cada 0,32 m: 2 segmentos por onda)
    NS = max(6, int(W / 0.16)); frente = base + d * PROF + Vector((0, 0, -QUEDA)); topo_s = []; base_s = []
    for i in range(NS + 1):
        u = i / NS; p = frente + t * ((u - 0.5) * W) - Vector((0, 0, 0.02 * math.sin(math.pi * u)))
        topo_s.append(bm.verts.new(p))
        onda = 0.07 * (0.5 - 0.5 * math.cos(math.pi * i))          # 0 nas pontas da onda, 0,07 no meio
        base_s.append(bm.verts.new(p - Vector((0, 0, 0.26 - onda))))
    for i in range(NS): bm.faces.new((topo_s[i], topo_s[i + 1], base_s[i + 1], base_s[i]))
    me = bpy.data.meshes.new("Toldo_lona"); bm.to_mesh(me); bm.free(); me.materials.append(mat_l)
    me.polygons.foreach_set("use_smooth", [True] * len(me.polygons)); me.update()
    ob = bpy.data.objects.new(f"Toldo_{L['casa']}_lona", me); L["col"].objects.link(ob); ob.parent = L["e"]; ob.matrix_world = Matrix.Identity(4)
    # estrutura de alumínio: tubo na parede, barra da frente, 2 braços, 2 suportes de parede
    bm = bmesh.new()
    tubo(bm, base + t * (-W / 2) + Vector((0, 0, 0.06)), base + t * (W / 2) + Vector((0, 0, 0.06)), 0.075)
    fr = frente + Vector((0, 0, 0.0))
    caixa(bm, (fr + t * 0) , t * (W / 2 + 0.03), d * 0.025, Vector((0, 0, 0.025)))
    for s in (-1, 1):
        a = base + t * (s * (W / 2 - 0.25)) - Vector((0, 0, 0.02)); b = fr + t * (s * (W / 2 - 0.25))
        tubo(bm, a, b, 0.022, 8)
        caixa(bm, a - d * 0.03, t * 0.05, d * 0.03, Vector((0, 0, 0.08)))
    me2 = bpy.data.meshes.new("Toldo_estrutura"); bm.to_mesh(me2); bm.free(); me2.materials.append(MAT_AL); me2.update()
    ob2 = bpy.data.objects.new(f"Toldo_{L['casa']}_estrutura", me2); L["col"].objects.link(ob2); ob2.parent = L["e"]; ob2.matrix_world = Matrix.Identity(4)
    n += 1
print(f"toldos novos: {n}; cores: {collections.Counter(cor_casa.values())} ({time.time()-T0:.1f}s)")
bpy.ops.wm.save_mainfile()
w = bpy.context.window_manager.windows[0]; a_ = [xx for xx in w.screen.areas if xx.type == 'VIEW_3D'][0]; r_ = [xx for xx in a_.regions if xx.type == 'WINDOW'][0]
sp = a_.spaces.active; rv = sp.region_3d
def foto(nome, loc, dist, dirv):
    rv.view_location = Vector(loc); rv.view_distance = dist; rv.view_rotation = Vector(dirv).normalized().to_track_quat('Z', 'Y')
    with bpy.context.temp_override(window=w, area=a_, region=r_): bpy.ops.render.opengl(view_context=True)
    bpy.data.images["Render Result"].save_render(os.path.join(PASTA, nome))
if lojas:
    L = lojas[len(lojas) // 2]; foto("toldo_novo.png", (L["cx"], L["cy"] + 1, L["z"]), 7, (0.35, 0.85, 0.3)); foto("toldo_novo2.png", (L["cx"], L["cy"] + 1, L["z"] - 0.5), 9, (-0.5, 0.8, 0.15))
foto("toldo_rua.png", (0, 50, 3), 60, (0.1, 0.9, 0.35))
foto("toldo_vila.png", (0, -30, 8), 100, (0.3, 0.8, 0.6))
print("ok")
