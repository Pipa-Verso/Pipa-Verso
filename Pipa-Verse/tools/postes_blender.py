# Postes de luz (02/10/2026): cada poste vira um objeto proprio "PosteLuz_n" (haste + braco + luminaria), e os que estao
# dentro de predio (blocos de colisao do Unity) sao movidos para o ponto livre mais proximo, assentados no chao.
# Roda no Blender aberto via tools/bl.sh. Le tools/fila_blender/postes.json (saida de detectar_postes5.py).
import bpy, json, math, os, collections, numpy as np
from mathutils import Vector, Matrix
from mathutils.bvhtree import BVHTree

T = r"D:\Pipa Verse\Pipa-Verse\tools"; PASTA = os.path.join(T, "fila_blender")
BL = [b for b in json.load(open(os.path.join(T, "blocos_colisao.json"), encoding="utf-8-sig")) if b["n"] != "Cuboid_0" and max(b["sx"], b["sz"]) < 15 and b["sy"] < 30]
POSTES = json.load(open(os.path.join(PASTA, "postes.json")))
R_HASTE, R_CABECA, ALT_CABECA = 0.45, 2.6, 1.7
MARGEM = 0.9                     # distancia minima da haste a qualquer parede (m)


def dentro(x, y, margem=0.0):
    for b in BL:
        a = math.radians(b["yaw"]); dx, dz = x - b["x"], y - b["z"]
        lx = dx * math.cos(a) - dz * math.sin(a); lz = dx * math.sin(a) + dz * math.cos(a)
        if abs(lx) <= b["sx"] / 2 + margem and abs(lz) <= b["sz"] / 2 + margem: return b
    return None


dg = bpy.context.evaluated_depsgraph_get()
arv = {n: BVHTree.FromObject(bpy.data.objects[n], dg) for n in ("Morro_miolo", "Morro_anel", "inst24_1_tri_pedra_fff4e0_1_1_n")}
def chao(x, y):
    melhor = None
    for n, t in arv.items():
        h = t.ray_cast(Vector((x, y, 600)), Vector((0, 0, -1)))
        if h[0] is not None and (melhor is None or h[0].z > melhor): melhor = h[0].z
    return melhor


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


def malha_de(nome, d, faces_idx, materiais):
    lv, ls, lt, mi, co, uv = d
    loops = np.concatenate([np.arange(s, s + t) for s, t in zip(ls[faces_idx], lt[faces_idx])]) if len(faces_idx) else np.zeros(0, np.int32)
    vids = lv[loops]; uniq, inv = np.unique(vids, return_inverse=True)
    novo = bpy.data.meshes.new(nome)
    novo.vertices.add(len(uniq)); novo.vertices.foreach_set("co", co[uniq].ravel())
    novo.loops.add(len(loops)); novo.loops.foreach_set("vertex_index", inv.astype(np.int32))
    novo.polygons.add(len(faces_idx))
    if len(faces_idx):
        novo.polygons.foreach_set("loop_start", np.concatenate([[0], np.cumsum(lt[faces_idx])[:-1]]).astype(np.int32))
        novo.polygons.foreach_set("material_index", mi[faces_idx])
    if uv is not None:
        l = novo.uv_layers.new(name="UV"); l.data.foreach_set("uv", uv[loops].ravel())
    for m in materiais: novo.materials.append(m)
    novo.update(); novo.validate()
    return novo


# ---------------------------------------------------------------- 1) faces de cada poste, em todos os objetos
cands = [o for o in bpy.data.objects if o.type == 'MESH' and not o.name.startswith(("Morro", "inst24", "Vaso_", "PosteLuz_")) and o.data.materials
         and not o.get("caminho_unity", "").startswith(("MataEncosta/", "ChaoIrregular/", "ModelosCenario/", "Vasos/", "EscadasMao/", "EscadasLaje/", "EscadasFerro/", "EscadasBlender/"))]
cache = {}
for o in cands:
    me = o.data; nf = len(me.polygons)
    if nf == 0: continue
    d = dados(me); lv, ls, lt, mi, co, uv = d
    M = np.array(o.matrix_world); cow = co @ M[:3, :3].T + M[:3, 3]
    fl = np.repeat(np.arange(nf), lt); P = cow[lv]
    mn = np.full((nf, 3), 9e9); mx = np.full((nf, 3), -9e9)
    for k in range(3): np.minimum.at(mn[:, k], fl, P[:, k]); np.maximum.at(mx[:, k], fl, P[:, k])
    cache[o.name] = (o, d, mn, mx, [m.name if m else "" for m in me.materials])
col_rua = bpy.data.collections.get("Rua") or bpy.data.collections.new("Rua")
cid = bpy.data.objects["Cidade_original"]
retirar = collections.defaultdict(set)      # obj -> faces a tirar
novos = []
for i, p in enumerate(POSTES):
    x, y, z0, z1 = p["x"], p["y"], p["z0"], p["z1"]
    partes = []   # (obj, face)
    for nome, (o, d, mn, mx, mats) in cache.items():
        cx = (mn[:, 0] + mx[:, 0]) / 2; cy = (mn[:, 1] + mx[:, 1]) / 2; ext = np.maximum(mx[:, 0] - mn[:, 0], mx[:, 1] - mn[:, 1])
        r = np.hypot(cx - x, cy - y)
        haste = (r <= R_HASTE) & (mn[:, 2] >= z0 - 0.15) & (mx[:, 2] <= z1 + 0.4) & (ext <= 1.2)
        cab = (r <= R_CABECA) & (mn[:, 2] >= z1 - ALT_CABECA) & (mx[:, 2] <= z1 + 0.8) & (ext <= 2.8)
        mat_ok = np.array([("liso" in mats[k] or "0dbff2ed" in mats[k] or "madeira" in mats[k] or "metal" in mats[k]) for k in d[3]]) if len(mats) else np.zeros(len(mn), bool)
        sel = np.nonzero(haste | (cab & mat_ok))[0]
        for f in sel: partes.append((o, int(f)))
    if not partes: continue
    por_obj = collections.defaultdict(list)
    for o, f in partes: por_obj[o.name].append(f)
    # novo objeto do poste: junta as faces (todas em espaco de mundo => matriz identidade)
    import bmesh
    bm = bmesh.new(); mats_poste = []
    for nome, fs in por_obj.items():
        o, d, mn, mx, mats = cache[nome]
        me_tmp = malha_de("tmp_poste", d, np.array(sorted(set(fs))), o.data.materials)
        # vertices para espaco de mundo e remapeia materiais
        M = o.matrix_world
        base = len(mats_poste)
        for m in o.data.materials: mats_poste.append(m)
        me_tmp.transform(M)
        for pol in me_tmp.polygons: pol.material_index += base
        bm.from_mesh(me_tmp); bpy.data.meshes.remove(me_tmp)
        retirar[nome].update(fs)
    me_p = bpy.data.meshes.new(f"PosteLuz_{i + 1:02d}"); bm.to_mesh(me_p); bm.free()
    for m in mats_poste: me_p.materials.append(m)
    ob_p = bpy.data.objects.new(f"PosteLuz_{i + 1:02d}", me_p); col_rua.objects.link(ob_p); ob_p.parent = cid
    ob_p["poste_xy"] = [x, y]
    novos.append((ob_p, p))
# tira as faces dos objetos de origem
for nome, fs in retirar.items():
    o, d, mn, mx, mats = cache[nome]
    manter = np.array(sorted(set(range(len(mn))) - fs), dtype=np.int64)
    novo = malha_de(o.data.name + "_s", d, manter, o.data.materials)
    velho = o.data; o.data = novo
    if velho.users == 0: bpy.data.meshes.remove(velho)
print(f"postes separados: {len(novos)} (faces retiradas de {len(retirar)} objetos)")

# ---------------------------------------------------------------- 2) reposiciona os que estao dentro de predio
ocupados = [(p["x"], p["y"]) for _, p in novos]
movidos = []
for ob_p, p in novos:
    x, y, z0 = p["x"], p["y"], p["z0"]
    b = dentro(x, y, 0.3)
    if b is None: continue
    melhor = None
    for rr in np.arange(1.0, 14.01, 0.5):
        for ang in np.arange(0, 360, 10):
            nx = x + rr * math.cos(math.radians(ang)); ny = y + rr * math.sin(math.radians(ang))
            if dentro(nx, ny, MARGEM): continue
            if any(math.hypot(nx - ox, ny - oy) < 3.0 for ox, oy in ocupados if (ox, oy) != (x, y)): continue
            zc = chao(nx, ny)
            if zc is None or abs(zc - z0) > 3.5: continue        # fica no mesmo patamar (nao cai/sobe mais de um nivel)
            custo = rr + 1.5 * abs(ny - y)                       # prefere ficar na mesma linha dos postes
            if melhor is None or custo < melhor[0]: melhor = (custo, nx, ny, zc)
        if melhor is not None and melhor[0] <= rr: break
    if melhor is None:
        print("  sem lugar livre para o poste em", round(x, 1), round(y, 1)); continue
    _, nx, ny, zc = melhor
    ob_p.matrix_world = Matrix.Translation((nx - x, ny - y, zc - z0))
    ob_p["poste_xy"] = [nx, ny]; ocupados.append((nx, ny)); ocupados.remove((x, y))
    movidos.append((ob_p.name, round(x, 1), round(y, 1), round(nx, 1), round(ny, 1), round(zc - z0, 2), b["n"]))
print(f"postes movidos: {len(movidos)}")
for m in movidos: print("  ", m)
# verificacao final
rest = [ob.name for ob, _ in novos if dentro(ob["poste_xy"][0], ob["poste_xy"][1], 0.3)]
print("postes ainda dentro de predio:", len(rest), rest)
bpy.ops.wm.save_mainfile()
w = bpy.context.window_manager.windows[0]; a = [xx for xx in w.screen.areas if xx.type == 'VIEW_3D'][0]; r = [xx for xx in a.regions if xx.type == 'WINDOW'][0]
sp = a.spaces.active; rv = sp.region_3d
def foto(nome, loc, dist, dirv):
    rv.view_location = Vector(loc); rv.view_distance = dist; rv.view_rotation = Vector(dirv).normalized().to_track_quat('Z', 'Y')
    with bpy.context.temp_override(window=w, area=a, region=r): bpy.ops.render.opengl(view_context=True)
    bpy.data.images["Render Result"].save_render(os.path.join(PASTA, nome))
for k, m in enumerate(movidos[:3]):
    foto(f"u_movido{k}.png", (m[3], m[4], chao(m[3], m[4]) + 4), 18, (0.6, -0.7, 0.45))
print("ok")
