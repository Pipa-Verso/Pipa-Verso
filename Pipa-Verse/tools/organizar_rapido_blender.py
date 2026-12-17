# Organização do mapa por objeto — versão RÁPIDA (02/10/2026, tarde). Mesma regra do organizar_mapa_blender.py
# (Eduardo: cada casa/caixa d'água/escada/poste é um grupo próprio), mas vetorizada: as malhas da cidade são milhares
# de quads soltos (nenhum vértice compartilhado), e a versão antiga fazia Python puro por componente × 1073 blocos
# (horas, travando o Blender). Aqui: rotulagem por propagação (numpy), atribuição a blocos vetorizada, soltos agrupados
# por caixa com numpy. Resultado: Casas/Casa_G<n> (Empty no pé da casa, pendurado em Cidade_original) > partes;
# Rua/Poste_n, Placa_n, Objeto_n, Fios. Roda no Blender aberto via tools/bl.sh. Coordenadas Blender (x, y, z) = Unity (x, z, y).
import bpy, json, math, os, re, collections, time
import numpy as np
from mathutils import Vector

T0 = time.time()
RAIZ = r"D:\Pipa Verse\Pipa-Verse"
T = os.path.join(RAIZ, "tools")
BLOCOS = json.load(open(os.path.join(T, "blocos_colisao.json"), encoding="utf-8-sig"))
LISTA = json.load(open(os.path.join(T, "predios_lista.json"), encoding="utf-8-sig"))
TODOS = [b for b in BLOCOS if b["n"] != "Cuboid_0" and max(b["sx"], b["sz"]) < 15]
BX = np.array([b["x"] for b in TODOS]); BZ = np.array([b["z"] for b in TODOS]); BSX = np.array([b["sx"] for b in TODOS]); BSZ = np.array([b["sz"] for b in TODOS])
BY = np.array([b["y"] for b in TODOS]); BSY = np.array([b["sy"] for b in TODOS]); BA = np.radians(np.array([b["yaw"] for b in TODOS])); CA = np.cos(BA); SA = np.sin(BA)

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
    """índice em TODOS do bloco a que a parte pertence (menor folga); -1 se não encaixa"""
    if spanxz > 14: return -1
    perto = (np.abs(cx - BX) <= BSX + 3) & (np.abs(cz - BZ) <= BSZ + 3)
    if not perto.any(): return -1
    i = np.nonzero(perto)[0]
    dx = cx - BX[i]; dz = cz - BZ[i]; lx = dx * CA[i] - dz * SA[i]; lz = dx * SA[i] + dz * CA[i]
    fx = np.maximum(0, np.abs(lx) - BSX[i] / 2); fz = np.maximum(0, np.abs(lz) - BSZ[i] / 2)
    topo = BY[i] + BSY[i] / 2; basep = BY[i] - BSY[i] / 2; fy = np.maximum(0, np.maximum(basep - cy, cy - topo))
    em_cima = (y0 >= topo - 0.15) & (fx < 0.05) & (fz < 0.05); fy = np.where(em_cima, np.maximum(0, fy - 2.0), fy)
    folga = np.maximum(np.maximum(fx, fz), fy); ok = (fx <= 0.9) & (fz <= 0.9) & (fy <= 0.6)
    if not ok.any(): return -1
    return int(i[np.argmin(np.where(ok, folga, 9e9))])


def dados_malha(me):
    nf = len(me.polygons)
    lv = np.empty(len(me.loops), np.int32); me.loops.foreach_get("vertex_index", lv)
    ls = np.empty(nf, np.int32); me.polygons.foreach_get("loop_start", ls); lt = np.empty(nf, np.int32); me.polygons.foreach_get("loop_total", lt)
    co = np.empty(len(me.vertices) * 3, np.float32); me.vertices.foreach_get("co", co); co = co.reshape(-1, 3)
    uv = None
    if me.uv_layers:
        uv = np.empty(len(me.loops) * 2, np.float32); me.uv_layers[0].data.foreach_get("uv", uv); uv = uv.reshape(-1, 2)
    return lv, ls, lt, co, uv


def componentes(lv, ls, lt, co):
    """rótulo de componente por face (vértice compartilhado) + bbox por componente"""
    nf = len(ls); nv = len(co)
    face_do_loop = np.repeat(np.arange(nf), lt)
    lab = np.arange(nv)
    for _ in range(300):
        m = np.full(nf, nv, dtype=np.int64); np.minimum.at(m, face_do_loop, lab[lv])
        novo = lab.copy(); np.minimum.at(novo, lv, m[face_do_loop])
        if np.array_equal(novo, lab): break
        lab = novo
    comp_face = lab[lv[ls]]
    uniq, inv = np.unique(comp_face, return_inverse=True)
    P = co[lv]; invl = inv[face_do_loop]
    mn = np.full((len(uniq), 3), 9e9); mx = np.full((len(uniq), 3), -9e9)
    for k in range(3):
        np.minimum.at(mn[:, k], invl, P[:, k]); np.maximum.at(mx[:, k], invl, P[:, k])
    return inv, mn, mx


def recortar(ob, dados, faces_idx, nome, col):
    lv, ls, lt, co, uv = dados; me = ob.data
    loops = np.concatenate([np.arange(ls[f], ls[f] + lt[f]) for f in faces_idx]) if len(faces_idx) < 2000 else \
        np.concatenate([np.arange(s, s + t) for s, t in zip(ls[faces_idx], lt[faces_idx])])
    vids = lv[loops]; uniq, inv = np.unique(vids, return_inverse=True)
    novo = bpy.data.meshes.new(nome)
    novo.vertices.add(len(uniq)); novo.vertices.foreach_set("co", co[uniq].ravel())
    novo.loops.add(len(loops)); novo.loops.foreach_set("vertex_index", inv.astype(np.int32))
    novo.polygons.add(len(faces_idx))
    novo.polygons.foreach_set("loop_start", np.concatenate([[0], np.cumsum(lt[faces_idx])[:-1]]).astype(np.int32))
    mi = np.empty(len(me.polygons), np.int32); me.polygons.foreach_get("material_index", mi)
    novo.polygons.foreach_set("material_index", mi[faces_idx])
    if uv is not None:
        l = novo.uv_layers.new(name="UV"); l.data.foreach_set("uv", uv[loops].ravel())
    for m in me.materials: novo.materials.append(m)
    novo.update(); novo.validate()
    o = bpy.data.objects.new(nome, novo); col.objects.link(o); o.matrix_world = ob.matrix_world.copy()
    return o


def colecao(nome, pai=None):
    c = bpy.data.collections.get(nome)
    if c is None:
        c = bpy.data.collections.new(nome); (pai or bpy.context.scene.collection).children.link(c)
    return c


def gerar():
    cidade = bpy.data.objects.get("Cidade_original")
    U = unidades(); bloco_para_casa = {b["n"]: nome for nome, bl in U.items() for b in bl}
    casa_do_idx = [bloco_para_casa[b["n"]] for b in TODOS]
    col_casas = colecao("Casas"); col_rua = colecao("Rua")
    empties = {}
    def empty_da(nome):
        if nome in empties: return empties[nome]
        bl = U[nome]; xs = [b["x"] for b in bl]; zs = [b["z"] for b in bl]; piso = min(b["y"] - b["sy"] / 2 for b in bl)
        c = colecao(nome, col_casas)
        e = bpy.data.objects.new(nome, None); e.empty_display_type = 'PLAIN_AXES'; e.empty_display_size = 1.0
        e.location = (float(np.mean(xs)), float(np.mean(zs)), piso); c.objects.link(e); empties[nome] = e
        e.parent = cidade; e["blocos"] = ",".join(b["n"] for b in bl)
        return e
    def pendurar(o, nome_casa):
        e = empty_da(nome_casa); c = bpy.data.collections[nome_casa]
        for cc in list(o.users_collection): cc.objects.unlink(o)
        c.objects.link(o); mw = o.matrix_world.copy(); o.parent = e; o.matrix_world = mw
    n_partes = 0; conta = collections.Counter()
    soltos = []                                                        # (ob, dados, tipo, k, mn, mx)
    fontes = [o for o in bpy.data.objects if o.type == 'MESH' and o.get("caminho_unity", "").startswith("ReeloCity/")
              and "inst24_1" not in o.name and "tri_pedra_fff4e0" not in "".join(m.name for m in o.data.materials if m)]   # bloco dos patamares fica intacto
    for ob in fontes:
        me = ob.data; mats = [m.name if m else "" for m in me.materials]
        if any(k in "".join(mats) for k in ("grama", "asfalto", "calcada", "terra_ffffff", "concreto_ffffff")) or ob.name == "Panorama": continue
        if len(me.polygons) == 0: continue
        dados = dados_malha(me); lv, ls, lt, co, uv = dados
        comp, mn, mx = componentes(lv, ls, lt, co)
        tipo = tipo_de(mats[0] if mats else "", ob.name)
        cor = re.search(r"_([0-9a-f]{6})(?:_|$)", mats[0] if mats else "")
        # Unity: x = x, y = z_blender, z = y_blender
        c = (mn + mx) / 2; span = np.maximum(mx[:, 0] - mn[:, 0], mx[:, 1] - mn[:, 1])
        dono = np.array([bloco_de(c[k, 0], c[k, 2], c[k, 1], mn[k, 2], mx[k, 2], span[k]) for k in range(len(mn))])
        por_casa = collections.defaultdict(list)
        for k in np.nonzero(dono >= 0)[0]: por_casa[casa_do_idx[dono[k]]].append(k)
        for casa, ks in por_casa.items():
            if tipo == "CaixaDagua":                                   # uma caixa d'água = um objeto
                for j, k in enumerate(ks):
                    o = recortar(ob, dados, np.nonzero(comp == k)[0], f"{casa}_CaixaDagua_{j + 1}", col_casas); pendurar(o, casa); n_partes += 1
                continue
            faces = np.nonzero(np.isin(comp, ks))[0]
            nm = f"{casa}_{tipo}" + (f"_{cor.group(1)}" if cor and tipo in ("Paredes", "Madeira", "Metal", "Liso") else "")
            o = recortar(ob, dados, faces, nm, col_casas); pendurar(o, casa); n_partes += 1; conta[tipo] += 1
        for k in np.nonzero(dono < 0)[0]: soltos.append((ob, dados, tipo, int(k), mn[k], mx[k], comp))
    # soltos: fios (compridos e finos) num objeto só; o resto agrupado por encosto (poste + luminária...)
    A = np.array([s[4] for s in soltos]) if soltos else np.zeros((0, 3)); B = np.array([s[5] for s in soltos]) if soltos else np.zeros((0, 3))
    ehfio = np.zeros(len(soltos), bool)
    if len(soltos):
        ehfio = (np.maximum(B[:, 0] - A[:, 0], B[:, 1] - A[:, 1]) > 10) & ((B[:, 2] - A[:, 2]) < 3)
    ns = np.nonzero(~ehfio)[0]
    pai = np.arange(len(soltos))
    def ach(a):
        while pai[a] != a: pai[a] = pai[pai[a]]; a = pai[a]
        return a
    An = A[ns]; Bn = B[ns]
    for ii in range(len(ns)):
        viz = np.nonzero(((An[ii] <= Bn + 0.15).all(1)) & ((An <= Bn[ii] + 0.15).all(1)))[0]
        for jj in viz:
            if jj > ii: pai[ach(ns[ii])] = ach(ns[jj])
    grupos = collections.defaultdict(list)
    for i in ns: grupos[ach(i)].append(i)
    n_obj = 0; n_rua = 0
    for g, idx in grupos.items():
        base = min(soltos[i][4][2] for i in idx); cx = np.mean([(soltos[i][4][0] + soltos[i][5][0]) / 2 for i in idx]); cz = np.mean([(soltos[i][4][1] + soltos[i][5][1]) / 2 for i in idx])
        tipos = {soltos[i][2] for i in idx}
        nome = "Poste" if any(t in ("Liso", "Metal") for t in tipos) and (max(soltos[i][5][2] for i in idx) - base) > 4 else "Placa" if "Placa" in tipos else "Objeto"
        n_obj += 1; nome = f"{nome}_{n_obj}"
        e = bpy.data.objects.new(nome, None); e.empty_display_type = 'PLAIN_AXES'; e.empty_display_size = 0.5; e.location = (cx, cz, base); col_rua.objects.link(e)
        e.parent = cidade
        por_fonte = collections.defaultdict(list)
        for i in idx: por_fonte[id(soltos[i][0])].append(i)
        for _, ids in por_fonte.items():
            ob, dados, tipo, _, _, _, comp = soltos[ids[0]]
            faces = np.nonzero(np.isin(comp, [soltos[i][3] for i in ids]))[0]
            o = recortar(ob, dados, faces, f"{nome}_{tipo}", col_rua); mw = o.matrix_world.copy(); o.parent = e; o.matrix_world = mw; n_rua += 1
    fios = np.nonzero(ehfio)[0]
    if len(fios):
        import bmesh
        bm = bmesh.new(); mat = None
        por_fonte = collections.defaultdict(list)
        for i in fios: por_fonte[id(soltos[i][0])].append(i)
        for _, ids in por_fonte.items():
            ob, dados, tipo, _, _, _, comp = soltos[ids[0]]
            faces = np.nonzero(np.isin(comp, [soltos[i][3] for i in ids]))[0]
            o = recortar(ob, dados, faces, "fio_tmp", col_rua); bm.from_mesh(o.data); mat = mat or (o.data.materials[0] if o.data.materials else None)
            bpy.data.objects.remove(o)
        me = bpy.data.meshes.new("Fios"); bm.to_mesh(me); bm.free()
        if mat: me.materials.append(mat)
        o = bpy.data.objects.new("Fios", me); col_rua.objects.link(o); o.parent = cidade
    for ob in fontes:
        if ob.name in bpy.data.objects: bpy.data.objects.remove(ob)
    # interiores e escadas das casas: já são objetos; só penduram na casa certa
    n_int = n_esc = 0
    for ob in [o for o in bpy.data.objects if o.type == 'MESH' and o.get("caminho_unity", "").startswith("Interiores/")]:
        bb = [ob.matrix_world @ Vector(c) for c in ob.bound_box]; cx = np.mean([v.x for v in bb]); cz = np.mean([v.y for v in bb]); cy = np.mean([v.z for v in bb])
        b = bloco_de(cx, cy, cz, min(v.z for v in bb), max(v.z for v in bb), 0)
        if b >= 0: casa = casa_do_idx[b]; pendurar(ob, casa); ob.name = f"{casa}_Interior_{ob.name}"; n_int += 1
    planos = {}
    for arq, pref in (("escadas_laje_plano.json", "EscadaLaje_"), ("escadas_ferro_plano.json", "EscadaFerro_"), ("escadas_mao_plano.json", "EscadaMao_")):
        try:
            for e in json.load(open(os.path.join(T, arq), encoding="utf-8-sig"))["escadas"]:
                planos[pref + str(e["id"])] = e["predio"]; planos["VaoMureta_" + str(e["id"])] = e["predio"]
        except Exception as ex:
            print("plano", arq, ex)
    for ob in [o for o in bpy.data.objects if o.get("caminho_unity", "").startswith(("EscadasLaje/", "EscadasFerro/", "EscadasMao/"))]:
        chave = ob["caminho_unity"].split("/")[1]
        pr = planos.get(chave)
        if pr and pr in bloco_para_casa and ob.parent is not None and ob.parent.name == "Cidade_original":
            casa = bloco_para_casa[pr]
            # pendura o Empty/objeto de topo da escada (com seus filhos junto)
            pendurar(ob, casa); ob.name = f"{casa}_{chave}"; n_esc += 1
    for c in list(bpy.data.collections):
        if c.name.startswith("Mapa_") and not c.objects and not c.children: bpy.data.collections.remove(c)
    return [f"casas: {len(empties)} (de {len(U)} unidades); partes de casa: {n_partes} ({dict(conta)})",
            f"rua: {len(soltos)} partes soltas -> {n_obj} objetos ({n_rua} malhas) + {'Fios' if len(fios) else 'sem fios'}; interiores pendurados: {n_int}; escadas penduradas: {n_esc}"]


print("\n".join(gerar()))
print(f"tempo {time.time()-T0:.0f}s")
bpy.ops.wm.save_mainfile()
