# Organização do mapa por objeto (02/10/2026, Eduardo: "cada caixa d'água, cada vaso, cada escada, cada prédio, cada
# objeto agrupado somente com elementos que fazem parte dele"). A cidade veio do protótipo como UMA malha por material
# (todas as paredes laranja juntas, todas as caixas d'água juntas...). Aqui cada malha é separada em partes conexas e
# cada parte vai para a casa a que pertence (bloco de colisão em que encosta), virando:
#   Casas/Casa_G<grupo>  (Empty no pé da casa)  > Paredes_<cor>, Pedras, Janelas, Portas, Toldos, CaixaDagua_n, Pichacoes,
#                                                  Interior_*, EscadaLaje_2001, EscadaMao_4001 ...
#   Rua/Poste_n, Fios, Placa_n ...            (o que não pertence a casa nenhuma)
#   Mapa_ChaoIrregular, Mapa_EscadasBlender  ficam como estão
# Roda sobre o mapa ORIGINAL recém-carregado (mapa_blender_carregar.py). Coordenadas Blender (x, y, z) = Unity (x, z, y).
import bpy, json, math, os, re, collections
import numpy as np
from mathutils import Vector

RAIZ = r"D:\Pipa Verse\Pipa-Verse"
T = os.path.join(RAIZ, "tools")
BLOCOS = json.load(open(os.path.join(T, "blocos_colisao.json"), encoding="utf-8-sig"))
LISTA = json.load(open(os.path.join(T, "predios_lista.json"), encoding="utf-8-sig"))
TODOS = [b for b in BLOCOS if b["n"] != "Cuboid_0" and max(b["sx"], b["sz"]) < 15]
POR_NOME = {b["n"]: b for b in TODOS}

TIPO = [("tri_pedra_fff4e0", "Piso"), ("tri_pedra", "Pedras"), ("reboco", "Paredes"), ("tijolo", "Tijolo"), ("concreto_f3e9d6", "Laje"),
        ("textura_0dbff2ed", "CaixaDagua"), ("vidro", "Vidros"), ("madeira", "Madeira"), ("metal_pintado", "Metal"), ("telha", "Telhado"),
        ("textura_3a643b46", "Marcas"), ("liso_c9b17c", "Detalhe"), ("liso", "Liso"), ("grafite", "Pichacao"), ("textura", "Placa"), ("concreto", "Concreto")]


def tipo_de(nome_mat, nome_obj):
    for k, t in TIPO:
        if k in nome_mat or k in nome_obj: return t
    return "Parte"


def caixa_local(b, x, z):
    a = math.radians(b["yaw"]); dx, dz = x - b["x"], z - b["z"]
    return dx * math.cos(a) - dz * math.sin(a), dx * math.sin(a) + dz * math.cos(a)


# ---------------------------------------------------------------- unidades (casa = blocos empilhados + grupo de telhado)
def unidades():
    pai = {b["n"]: b["n"] for b in TODOS}
    def ach(a):
        while pai[a] != a: pai[a] = pai[pai[a]]; a = pai[a]
        return a
    def une(a, b):
        if a in pai and b in pai: pai[ach(a)] = ach(b)
    for g in LISTA:
        for n in g["nomes"][1:]: une(g["nomes"][0], n)
    for b in TODOS:
        base = b["y"] - b["sy"] / 2
        for o in TODOS:
            if o is b: continue
            lx, lz = caixa_local(o, b["x"], b["z"])
            if abs(o["y"] + o["sy"] / 2 - base) < 0.35 and abs(lx) <= o["sx"] / 2 + 0.5 and abs(lz) <= o["sz"] / 2 + 0.5: une(b["n"], o["n"])
    U = collections.defaultdict(list)
    for b in TODOS: U[ach(b["n"])].append(b)
    grupo_de = {n: g["id"] for g in LISTA for n in g["nomes"]}
    out = {}
    for k, bl in U.items():
        gid = next((grupo_de[b["n"]] for b in bl if b["n"] in grupo_de), None)
        base = min(bl, key=lambda b: (b["y"] - b["sy"] / 2, -b["sx"] * b["sz"]))
        nome = f"Casa_G{gid}" if gid is not None else f"Casa_{base['n'].replace('Cuboid_', 'C')}"
        out[nome] = bl
    return out


def bloco_de(cx, cy, cz, y0, y1, spanxz):
    """bloco a que uma parte pertence (menor folga); None se não encaixa em nenhum"""
    if spanxz > 14: return None
    melhor, folga_m = None, 9e9
    for b in TODOS:
        if abs(cx - b["x"]) > b["sx"] + 3 or abs(cz - b["z"]) > b["sz"] + 3: continue
        lx, lz = caixa_local(b, cx, cz)
        fx = max(0.0, abs(lx) - b["sx"] / 2); fz = max(0.0, abs(lz) - b["sz"] / 2)
        topo, basep = b["y"] + b["sy"] / 2, b["y"] - b["sy"] / 2
        fy = max(0.0, basep - cy, cy - topo)
        em_cima = y0 >= topo - 0.15 and fx < 0.05 and fz < 0.05          # apoiado no telhado (caixa d'água, mureta)
        if em_cima: fy = max(0.0, fy - 2.0)
        folga = max(fx, fz, fy)
        if fx <= 0.9 and fz <= 0.9 and fy <= 0.6 and folga < folga_m: melhor, folga_m = b, folga
    return melhor


# ---------------------------------------------------------------- partes conexas de uma malha (por vértice compartilhado)
def componentes(me):
    nf = len(me.polygons)
    if nf == 0: return np.zeros(0, np.int64), np.zeros((0, 3)), np.zeros((0, 3))
    lv = np.empty(len(me.loops), np.int32); me.loops.foreach_get("vertex_index", lv)
    ls = np.empty(nf, np.int32); me.polygons.foreach_get("loop_start", ls); lt = np.empty(nf, np.int32); me.polygons.foreach_get("loop_total", lt)
    face_do_loop = np.repeat(np.arange(nf), lt)
    pai = np.arange(nf)
    def ach(a):
        r = a
        while pai[r] != r: r = pai[r]
        while pai[a] != r: pai[a], a = r, pai[a]
        return r
    ordem = np.argsort(lv, kind="stable"); vs = lv[ordem]; fs = face_do_loop[ordem]
    cortes = np.nonzero(np.diff(vs))[0] + 1
    for grp in np.split(fs, cortes):
        if len(grp) < 2: continue
        r0 = ach(int(grp[0]))
        for f in grp[1:]:
            r = ach(int(f))
            if r != r0: pai[r] = r0
    lab = np.array([ach(int(i)) for i in range(nf)])
    co = np.empty(len(me.vertices) * 3, np.float32); me.vertices.foreach_get("co", co); co = co.reshape(-1, 3)
    P = co[lv]                                                        # por loop
    labl = lab[face_do_loop]
    uniq, inv = np.unique(labl, return_inverse=True)
    mn = np.full((len(uniq), 3), 9e9); mx = np.full((len(uniq), 3), -9e9)
    for k in range(3):
        np.minimum.at(mn[:, k], inv, P[:, k]); np.maximum.at(mx[:, k], inv, P[:, k])
    comp_da_face = np.searchsorted(uniq, lab)
    return comp_da_face, mn, mx


def recortar(ob, faces_idx, nome, col):
    """novo objeto só com essas faces (mantém UV e material)"""
    me = ob.data
    lv = np.empty(len(me.loops), np.int32); me.loops.foreach_get("vertex_index", lv)
    ls = np.empty(len(me.polygons), np.int32); me.polygons.foreach_get("loop_start", ls); lt = np.empty(len(me.polygons), np.int32); me.polygons.foreach_get("loop_total", lt)
    co = np.empty(len(me.vertices) * 3, np.float32); me.vertices.foreach_get("co", co); co = co.reshape(-1, 3)
    uv = None
    if me.uv_layers:
        uv = np.empty(len(me.loops) * 2, np.float32); me.uv_layers[0].data.foreach_get("uv", uv); uv = uv.reshape(-1, 2)
    loops = np.concatenate([np.arange(ls[f], ls[f] + lt[f]) for f in faces_idx])
    vids = lv[loops]; uniq, inv = np.unique(vids, return_inverse=True)
    novo = bpy.data.meshes.new(nome)
    novo.vertices.add(len(uniq)); novo.vertices.foreach_set("co", co[uniq].ravel())
    novo.loops.add(len(loops)); novo.loops.foreach_set("vertex_index", inv.astype(np.int32))
    novo.polygons.add(len(faces_idx))
    novo.polygons.foreach_set("loop_start", np.concatenate([[0], np.cumsum(lt[faces_idx])[:-1]]).astype(np.int32))
    if uv is not None:
        l = novo.uv_layers.new(name="UV"); l.data.foreach_set("uv", uv[loops].ravel())
    for m in me.materials: novo.materials.append(m)
    novo.update(); novo.validate()
    o = bpy.data.objects.new(nome, novo); col.objects.link(o); o.matrix_world = ob.matrix_world.copy()
    return o


# ---------------------------------------------------------------- principal
def colecao(nome, pai=None):
    c = bpy.data.collections.get(nome)
    if c is None:
        c = bpy.data.collections.new(nome); (pai or bpy.context.scene.collection).children.link(c)
    return c


def gerar():
    U = unidades(); bloco_para_casa = {b["n"]: nome for nome, bl in U.items() for b in bl}
    col_casas = colecao("Casas"); col_rua = colecao("Rua")
    empties = {}
    def empty_da(nome):
        if nome in empties: return empties[nome]
        bl = U[nome]; xs = [b["x"] for b in bl]; zs = [b["z"] for b in bl]; piso = min(b["y"] - b["sy"] / 2 for b in bl)
        c = colecao(nome, col_casas)
        e = bpy.data.objects.new(nome, None); e.empty_display_type = 'PLAIN_AXES'; e.empty_display_size = 1.0
        e.location = (float(np.mean(xs)), float(np.mean(zs)), piso); c.objects.link(e); empties[nome] = e
        e.parent = bpy.data.objects.get("Cidade_original")
        e["blocos"] = ",".join(b["n"] for b in bl)
        return e
    def pendurar(o, nome_casa):
        e = empty_da(nome_casa); c = bpy.data.collections[nome_casa]
        for cc in list(o.users_collection): cc.objects.unlink(o)
        c.objects.link(o); mw = o.matrix_world.copy(); o.parent = e; o.matrix_world = mw
    n_partes = 0; n_rua = 0; conta = collections.Counter()
    soltos = []                                                        # (obj, bbox) do que não é de casa
    for ob in [o for o in bpy.data.objects if o.type == 'MESH' and o.get("caminho_unity", "").startswith("ReeloCity/")]:
        cam = ob["caminho_unity"]
        me = ob.data; mats = [m.name if m else "" for m in me.materials]
        if any(k in "".join(mats) for k in ("grama", "asfalto", "calcada", "terra_ffffff", "concreto_ffffff")) or ob.name == "Panorama": continue
        comp, mn, mx = componentes(me)
        if len(mn) == 0: continue
        # Unity: x = x, y = z_blender, z = y_blender
        por_casa = collections.defaultdict(list); por_solto = []
        for k in range(len(mn)):
            cx, cz, cy = (mn[k, 0] + mx[k, 0]) / 2, (mn[k, 1] + mx[k, 1]) / 2, (mn[k, 2] + mx[k, 2]) / 2
            span = max(mx[k, 0] - mn[k, 0], mx[k, 1] - mn[k, 1])
            b = bloco_de(cx, cy, cz, mn[k, 2], mx[k, 2], span)
            if b is None: por_solto.append(k)
            else: por_casa[bloco_para_casa[b["n"]]].append(k)
        tipo = tipo_de(mats[0] if mats else "", ob.name)
        cor = re.search(r"_([0-9a-f]{6})(?:_|$)", mats[0] if mats else "")
        for casa, ks in por_casa.items():
            faces = np.nonzero(np.isin(comp, ks))[0]
            if tipo == "CaixaDagua":                                   # uma caixa d'água = um objeto
                for j, k in enumerate(ks):
                    o = recortar(ob, np.nonzero(comp == k)[0], f"{casa}_CaixaDagua_{j + 1}", col_casas); pendurar(o, casa); n_partes += 1
                continue
            nm = f"{casa}_{tipo}" + (f"_{cor.group(1)}" if cor and tipo in ("Paredes", "Madeira", "Metal", "Liso") else "")
            o = recortar(ob, faces, nm, col_casas); pendurar(o, casa); n_partes += 1; conta[tipo] += 1
        for k in por_solto:
            o = recortar(ob, np.nonzero(comp == k)[0], f"{tipo}", col_rua); soltos.append((o, mn[k], mx[k])); n_rua += 1
        bpy.data.objects.remove(ob)
    # soltos: fios (compridos e finos) num objeto só; o resto agrupado por encosto (poste + luminária...)
    fios = [i for i, (o, a, b) in enumerate(soltos) if max(b[0] - a[0], b[1] - a[1]) > 10 and (b[2] - a[2]) < 3]
    pai = list(range(len(soltos)))
    def ach(a):
        while pai[a] != a: pai[a] = pai[pai[a]]; a = pai[a]
        return a
    ns = [i for i in range(len(soltos)) if i not in set(fios)]
    for ii, i in enumerate(ns):
        oi, a1, b1 = soltos[i]
        for j in ns[ii + 1:]:
            oj, a2, b2 = soltos[j]
            if (a1 <= b2 + 0.15).all() and (a2 <= b1 + 0.15).all(): pai[ach(i)] = ach(j)
    grupos = collections.defaultdict(list)
    for i in ns: grupos[ach(i)].append(i)
    n_obj = 0
    for g, idx in grupos.items():
        objs = [soltos[i][0] for i in idx]
        base = min(soltos[i][1][2] for i in idx); cx = np.mean([(soltos[i][1][0] + soltos[i][2][0]) / 2 for i in idx]); cz = np.mean([(soltos[i][1][1] + soltos[i][2][1]) / 2 for i in idx])
        tipos = {o.name.split(".")[0] for o in objs}
        nome = "Poste" if any(t in ("Liso", "Metal") for t in tipos) and (max(soltos[i][2][2] for i in idx) - base) > 4 else "Placa" if "Placa" in tipos else "Objeto"
        n_obj += 1; nome = f"{nome}_{n_obj}"
        e = bpy.data.objects.new(nome, None); e.empty_display_type = 'PLAIN_AXES'; e.empty_display_size = 0.5; e.location = (cx, cz, base); col_rua.objects.link(e)
        e.parent = bpy.data.objects.get("Cidade_original")
        for o in objs:
            mw = o.matrix_world.copy(); o.parent = e; o.matrix_world = mw; o.name = f"{nome}_{o.name.split('.')[0]}"
    if fios:
        import bmesh
        bm = bmesh.new()
        for i in fios: bm.from_mesh(soltos[i][0].data)
        me = bpy.data.meshes.new("Fios"); bm.to_mesh(me); bm.free(); me.materials.append(soltos[fios[0]][0].data.materials[0])
        o = bpy.data.objects.new("Fios", me); col_rua.objects.link(o); o.parent = bpy.data.objects.get("Cidade_original")
        for i in fios: bpy.data.objects.remove(soltos[i][0])
    # interiores e escadas das casas: já são objetos; só penduram na casa certa
    n_int = n_esc = 0
    for ob in [o for o in bpy.data.objects if o.type == 'MESH' and o.get("caminho_unity", "").startswith("Interiores/")]:
        bb = [ob.matrix_world @ Vector(c) for c in ob.bound_box]; cx = np.mean([v.x for v in bb]); cz = np.mean([v.y for v in bb]); cy = np.mean([v.z for v in bb])
        b = bloco_de(cx, cy, cz, min(v.z for v in bb), max(v.z for v in bb), 0)
        if b: pendurar(ob, bloco_para_casa[b["n"]]); ob.name = f"{bloco_para_casa[b['n']]}_Interior_{ob.name}"; n_int += 1
    planos = {}
    for arq, pref in (("escadas_laje_plano.json", "EscadaLaje_"), ("escadas_ferro_plano.json", "EscadaFerro_"), ("escadas_mao_plano.json", "EscadaMao_")):
        for e in json.load(open(os.path.join(T, arq), encoding="utf-8-sig"))["escadas"]:
            planos[pref + str(e["id"])] = e["predio"]; planos["VaoMureta_" + str(e["id"])] = e["predio"]
    for ob in [o for o in bpy.data.objects if o.type == 'MESH' and o.get("caminho_unity", "").startswith(("EscadasLaje/", "EscadasFerro/", "EscadasMao/"))]:
        chave = ob["caminho_unity"].split("/")[1]
        pr = planos.get(chave)
        if pr and pr in bloco_para_casa:
            casa = bloco_para_casa[pr]; pendurar(ob, casa); ob.name = f"{casa}_{chave}" + (f"_{ob.name}" if "/" in ob["caminho_unity"][len(ob['caminho_unity'].split('/')[0]) + 1:] and ob.name != chave else ""); n_esc += 1
    # coleções vazias antigas somem
    for c in list(bpy.data.collections):
        if c.name.startswith("Mapa_") and not c.objects and not c.children: bpy.data.collections.remove(c)
    return [f"casas: {len(empties)} (de {len(U)} unidades); partes de casa: {n_partes} ({dict(conta)})",
            f"rua: {n_rua} partes soltas -> {n_obj} objetos + {'Fios' if fios else 'sem fios'}; interiores pendurados: {n_int}; escadas penduradas: {n_esc}"]


if __name__ == "__main__":
    print("\n".join(gerar()))
