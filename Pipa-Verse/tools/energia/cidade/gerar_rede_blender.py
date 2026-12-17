# [19/10/2026] Rede elétrica da Reelo City no Blender (planta APROVADA pelo Eduardo em 19/10: rede_nova.json).
# Roda dentro do Blender visível pela fila (rede.sh). Cada chamada define ETAPAS antes de dar exec neste arquivo:
#   base     -> chão (asfalto/calçada/canteiro de malha.json) + prédios como caixas cinza (só referência, não exporta)
#   modelos  -> malhas dos postes: modelo_poste.py (aprovado na Laje Nova) + braço com luminária LED (1 ou 2 braços)
#   postes   -> 843 postes nas posições da planta, virados pela linha, braço para o asfalto, trafo onde a planta manda
#   fios     -> vãos: primária 13,8 kV (3 cabos na cruzeta), BT multiplexada, 2 cabos de telecom (catenária)
#   ramais   -> ramal de cada casa (BT -> fachada a 3,2 m) com roldana; descida subterrânea + caixa de passagem
#   conferir -> fio dentro de prédio, altura mínima do fio sobre o chão, poste dentro de prédio
# Coordenadas: X = x do Unity, Y = z do Unity (as mesmas de malha.json / rede_nova.json), Z = altura.
import bpy, bmesh, json, math, os, re
from mathutils import Vector, Matrix
from mathutils.bvhtree import BVHTree

AQUI = r"D:\Pipa Verse\Pipa-Verse\tools\energia\cidade"
MALHA = r"D:\Pipa Verse\Pipa-Verse\tools\malha\malha.json"
MODELO = r"D:\Pipa Verse\Pipa-Verse\tools\energia\modelo_poste.py"
TOPO, Z_CRUZ, Z_BT, Z_TEL1, Z_TEL2 = 9.3, 9.0, 7.3, 6.2, 5.9      # iguais ao modelo_poste.py
Z_BRACO = 7.75
ETAPAS = globals().get("ETAPAS", [])
# 01/12/2026 (bug 6, APROVADO pelo Eduardo: "só fica poste a poste"): sem ramal de casa (Ramal_RE_####). A etapa "ramais" só
# refaz as descidas subterrâneas (Descida_RE_####: eletroduto no poste + caixa de passagem), que continuam. True = como antes.
RAMAIS_CASAS = globals().get("RAMAIS_CASAS", False)
R = json.load(open(os.path.join(AQUI, "rede_nova.json"), encoding="utf-8"))


def col(nome, pai=None):
    c = bpy.data.collections.get(nome)
    if not c:
        c = bpy.data.collections.new(nome); (pai or bpy.context.scene.collection).children.link(c)
    return c


def limpar(c):
    obs = list(c.all_objects)
    if obs: bpy.data.batch_remove(obs)


def mat_cor(nome, cor, rug=0.5, metal=0.0, emis=0.0, alfa=1.0):
    m = bpy.data.materials.get(nome)
    if m: return m
    m = bpy.data.materials.new(nome); m.use_nodes = True; b = m.node_tree.nodes["Principled BSDF"]
    b.inputs["Base Color"].default_value = (*cor, 1); b.inputs["Roughness"].default_value = rug; b.inputs["Metallic"].default_value = metal
    if emis:
        b.inputs["Emission Color"].default_value = (*cor, 1); b.inputs["Emission Strength"].default_value = emis
    if alfa < 1:
        b.inputs["Alpha"].default_value = alfa
        try: m.blend_method = 'BLEND'
        except Exception: pass
    m.diffuse_color = (*cor, alfa); return m


def raiz():
    return col("Rede_Eletrica")


def ref():
    return col("_Referencia_cidade")


# ------------------------------------------------------------------ chão e prédios (referência)
def bvh_de(nome):
    ob = bpy.data.objects.get(nome)
    if not ob: return None
    me = ob.data
    return BVHTree.FromPolygons([ob.matrix_world @ v.co for v in me.vertices], [tuple(p.vertices) for p in me.polygons])


def etapa_base():
    J = json.load(open(MALHA, encoding="utf-8"))
    c = ref(); limpar_menos = [o for o in c.all_objects if o.name != "Ref_Terreno"]
    if limpar_menos: bpy.data.batch_remove(limpar_menos)
    for nome, chaves, cor in (("Ref_Asfalto", ("Asfalto",), (0.16, 0.165, 0.17)), ("Ref_Calcada", ("Calcada",), (0.62, 0.6, 0.57)), ("Ref_Muros", ("Rampa_muros",), (0.7, 0.68, 0.64)),
                              ("Ref_Canteiro", ("Canteiros_centrais", "Ilhas_rotatorias"), (0.33, 0.45, 0.26))):
        vs, fs = [], []
        for k in J:
            if not k.startswith(chaves) or not isinstance(J[k], dict) or "v" not in J[k]: continue
            b = len(vs); vs += [tuple(v) for v in J[k]["v"]]; fs += [tuple(b + a for a in t) for t in J[k]["t"]]
        me = bpy.data.meshes.new(nome); me.from_pydata(vs, [], fs); me.validate()
        me.materials.append(mat_cor("REF_" + nome, cor, 0.9)); ob = bpy.data.objects.new(nome, me); c.objects.link(ob)
        print(nome, len(fs), "triângulos")
    # grama plana sob a cidade
    me = bpy.data.meshes.new("Ref_Grama"); me.from_pydata([(-260, -210, -0.1), (1640, -210, -0.1), (1640, 620, -0.1), (-260, 620, -0.1)], [], [(0, 1, 2, 3)])
    me.materials.append(mat_cor("REF_Grama", (0.36, 0.48, 0.28), 1.0)); c.objects.link(bpy.data.objects.new("Ref_Grama", me))
    # prédios: caixas das peças lidas da cena do Unity (mesmo filtro da planta)
    O = json.load(open(os.path.join(AQUI, "cena_objs.json"), encoding="utf-8"))
    NAO = re.compile(r"poste|fio|ramal|arvore|tree|veg|chao|terreno|grama|morro|floresta|planta|vaso|banco|lixeira|placa|pedra|arbusto|palmeira|muro|cerca|grade|canteiro|piso|degrau|escada|calcada|meio_fio|guia|lago|agua|deck|trilha|ponte|passarela", re.I)
    bm = bmesh.new(); n = 0
    for o in O:
        if not o["c"] or o["c"].startswith(("carro_", "Digo", "Fundo_lago", "MalhaViaria")): continue
        if o["y1"] - o["y0"] < 2.5 or NAO.search(o["n"]) or NAO.search(o["c"]): continue
        pe = o["pe"]
        a = abs((pe[1][0] - pe[0][0]) * (pe[3][1] - pe[0][1]) - (pe[1][1] - pe[0][1]) * (pe[3][0] - pe[0][0]))
        if not (6 < a < 4000): continue
        l1 = math.dist(pe[0], pe[1]); l2 = math.dist(pe[1], pe[2])
        if max(l1, l2) > 120: continue
        base = [bm.verts.new((x, y, o["y0"])) for x, y in pe]; topo = [bm.verts.new((x, y, o["y1"])) for x, y in pe]
        try:
            bm.faces.new(base[::-1]); bm.faces.new(topo)
            for k in range(4): bm.faces.new((base[k], base[(k + 1) % 4], topo[(k + 1) % 4], topo[k]))
        except ValueError: pass
        n += 1
    me = bpy.data.meshes.new("Ref_Predios"); bm.to_mesh(me); bm.free(); bmesh_normais(me)
    me.materials.append(mat_cor("REF_Predios", (0.78, 0.74, 0.68), 0.9)); c.objects.link(bpy.data.objects.new("Ref_Predios", me))
    print("prédios (caixas):", n)
    # postes que já existem no Unity (azul = com fio, Vila/Laje Nova; amarelo = só luz)
    bm = bmesh.new(); bm2 = bmesh.new()
    for p in R["existentes"]:
        if not p["ativo"]: continue
        alvo = bm if p["tipo"] == "energia" else bm2
        r = bmesh.ops.create_cone(alvo, cap_ends=True, segments=8, radius1=0.12, radius2=0.08, depth=9.0)
        bmesh.ops.translate(alvo, vec=(p["x"], p["y"], 4.5), verts=r["verts"])
    for nome, b_, cor in (("Ref_Postes_existentes_energia", bm, (0.1, 0.25, 0.75)), ("Ref_Postes_existentes_luz", bm2, (0.95, 0.72, 0.05))):
        me = bpy.data.meshes.new(nome); b_.to_mesh(me); b_.free(); me.materials.append(mat_cor("REF_" + nome, cor, 0.6))
        c.objects.link(bpy.data.objects.new(nome, me))
    for ob in c.objects: ob.hide_select = True


def bmesh_normais(me):
    bm = bmesh.new(); bm.from_mesh(me); bmesh.ops.recalc_face_normals(bm, faces=bm.faces); bm.to_mesh(me); bm.free()


# ------------------------------------------------------------------ modelos
def tubo(bm, pts, raio, mi, lados=8, tampa=False):
    aneis = []
    for k, p in enumerate(pts):
        d = (pts[min(k + 1, len(pts) - 1)] - pts[max(k - 1, 0)]).normalized()
        u = d.cross(Vector((0, 0, 1)))
        if u.length < 1e-4: u = Vector((1, 0, 0))
        u.normalize(); v = d.cross(u).normalized()
        aneis.append([bm.verts.new(p + (u * math.cos(2 * math.pi * q / lados) + v * math.sin(2 * math.pi * q / lados)) * raio) for q in range(lados)])
    for k in range(len(aneis) - 1):
        for q in range(lados):
            f = bm.faces.new((aneis[k][q], aneis[k][(q + 1) % lados], aneis[k + 1][(q + 1) % lados], aneis[k + 1][q])); f.material_index = mi
    if tampa:
        for anel, inv in ((aneis[0], True), (aneis[-1], False)):
            f = bm.faces.new(anel[::-1] if inv else anel); f.material_index = mi


def caixa_bev(bm, c, s, mi, larg_bev, seg=3, rot=None):
    """caixa com cantos arredondados (bevel de verdade, nada de caixa crua)"""
    n0 = len(bm.faces); bm.faces.ensure_lookup_table()
    r = bmesh.ops.create_cube(bm, size=1.0); vs = r["verts"]
    M = Matrix.Translation(Vector(c)) @ (rot.to_4x4() if rot else Matrix()) @ Matrix.Diagonal((*s, 1))
    bmesh.ops.transform(bm, matrix=M, verts=vs)
    es = list({e for v in vs for e in v.link_edges})
    bmesh.ops.bevel(bm, geom=vs + es, offset=larg_bev, segments=seg, affect='EDGES', profile=0.5)
    bm.faces.ensure_lookup_table()
    for f in bm.faces[n0:]: f.material_index = mi        # faces novas ficam no fim da tabela


def braco_luminaria(bm, lado, i_aco, i_corpo, i_lente):
    """braço BR de aço galvanizado (Ø 60 mm, projeção 2,6 m, sobe 0,9 m) + luminária LED de via pública na ponta.
    lado = +1/-1 no eixo Y local do poste (perpendicular à linha)."""
    ay = 0.09                                                                # face do poste a 7,75 m (meia-largura Y ≈ 0,075)
    pts = []
    for k in range(25):
        t = k / 24
        y = ay + 2.6 * t; z = Z_BRACO + 0.9 * (1 - (1 - t) ** 2.2)          # sobe saindo do poste e deita na ponta
        pts.append(Vector((0, lado * y, z)))
    tubo(bm, pts, 0.03, i_aco, 12, tampa=True)
    # abraçadeiras (2 cintas parafusadas no poste) + chapa de fixação
    for dz in (-0.12, 0.12):
        caixa_bev(bm, (0, lado * 0.075, Z_BRACO + dz), (0.24, 0.035, 0.05), i_aco, 0.008, 2)
    caixa_bev(bm, (0, lado * 0.085, Z_BRACO), (0.12, 0.02, 0.36), i_aco, 0.006, 2)
    # luminária LED: corpo de alumínio injetado, 0,72 x 0,32 x 0,11 m, inclinada 5°, aletas em cima, lente embaixo
    ponta = pts[-1]; cy = ponta.y + lado * 0.30
    rot = Matrix.Rotation(math.radians(5) * lado, 3, 'X')
    caixa_bev(bm, (0, cy, ponta.z - 0.02), (0.32, 0.72, 0.11), i_corpo, 0.035, 4, rot)
    caixa_bev(bm, (0, ponta.y + lado * 0.02, ponta.z), (0.12, 0.16, 0.09), i_corpo, 0.02, 3, rot)        # encaixe do braço
    for k in range(7):                                                                                  # aletas do dissipador
        x = -0.12 + k * 0.04
        caixa_bev(bm, (x, cy + lado * 0.05, ponta.z + 0.045), (0.008, 0.46, 0.035), i_corpo, 0.003, 1, rot)
    caixa_bev(bm, (0, cy + lado * 0.02, ponta.z - 0.077), (0.26, 0.52, 0.012), i_lente, 0.004, 2, rot)   # lente de policarbonato


def etapa_modelos():
    exec(compile(open(MODELO, encoding="utf-8").read(), MODELO, "exec"), {"__name__": "__modelo__", "bpy": bpy})   # PosteEnergia_simples / _trafo
    M_ACO = mat_cor("EN_Aco_Galvanizado", (0.62, 0.64, 0.66), 0.38, 0.9)
    M_CORPO = mat_cor("EN_Luminaria_Corpo", (0.30, 0.32, 0.34), 0.45, 0.6)
    M_LENTE = mat_cor("EN_Luminaria_Lente", (0.95, 0.93, 0.85), 0.15, 0.0, emis=0.0)
    for base, lados in (("PosteEnergia_simples", (1,)), ("PosteEnergia_trafo", (1,)), ("PosteEnergia_simples", (1, -1)), ("PosteEnergia_trafo", (1, -1))):
        nome = base.replace("PosteEnergia", "PosteRE") + ("_lum" if len(lados) == 1 else "_canteiro")
        src = bpy.data.meshes[base]; bm = bmesh.new(); bm.from_mesh(src)
        nb = len(src.materials)
        for l_ in lados: braco_luminaria(bm, l_, nb, nb + 1, nb + 2)
        me = bpy.data.meshes.get(nome) or bpy.data.meshes.new(nome); me.clear_geometry(); me.materials.clear()
        for m in list(src.materials) + [M_ACO, M_CORPO, M_LENTE]: me.materials.append(m)
        bm.to_mesh(me); bm.free()
        # UV: as faces que vieram do poste mantêm o UV; o resto ganha projeção cúbica
        print(nome, len(me.polygons), "faces")


# ------------------------------------------------------------------ postes
def chao_z(bvh, x, y, z0=60.0):
    hit = bvh.ray_cast(Vector((x, y, z0)), Vector((0, 0, -1)))
    return hit[0].z if hit[0] is not None else 0.15


def quadros():
    """frame de cada poste: X = direção da linha (média dos vãos), Y = perpendicular; lado do braço = asfalto"""
    P = R["postes"]; viz = [[] for _ in P]
    for a, b, *_ in R["vaos"]: viz[a].append(b); viz[b].append(a)
    bvh_c = bvh_de("Ref_Calcada"); bvh_a = bvh_de("Ref_Asfalto"); bvh_k = bvh_de("Ref_Canteiro")
    out = []
    for i, p in enumerate(P):
        o = Vector((p["x"], p["y"])); d = Vector((0, 0))
        for j in viz[i]:
            v = (Vector((P[j]["x"], P[j]["y"])) - o).normalized()
            if d.length > 1e-6 and v.dot(d) < 0: v = -v
            d += v
        d = d.normalized() if d.length > 1e-6 else Vector((1, 0)); n = Vector((-d.y, d.x))
        zs = [h.z for h in (bvh.ray_cast(Vector((p["x"], p["y"], 80)), Vector((0, 0, -1)))[0] for bvh in (bvh_c, bvh_k, bvh_a) if bvh) if h is not None]
        z = max(zs) if zs else 0.15
        # braço para o lado do asfalto (ponto a 3 m)
        def asf(s):
            q = o + n * 3.0 * s; h = bvh_a.ray_cast(Vector((q.x, q.y, 80)), Vector((0, 0, -1)))[0]
            return h is not None and abs(h.z - z) < 1.5
        lado = 1 if asf(1) or not asf(-1) else -1
        if lado < 0: d, n = -d, -n                                   # gira 180°: o braço (+Y local) fica do lado da rua
        out.append({"p": Vector((p["x"], p["y"], z)), "x": Vector((d.x, d.y, 0)), "y": Vector((n.x, n.y, 0))})
    return out


def etapa_postes():
    c = col("Postes", raiz()); limpar(c)
    Q = quadros(); P = R["postes"]; trafos = set(R["trafos"])
    for i, (p, q) in enumerate(zip(P, Q)):
        tr = "trafo" if i in trafos else "simples"
        me = bpy.data.meshes[f"PosteRE_{tr}_{'canteiro' if p['canteiro'] else 'lum'}"]
        ob = bpy.data.objects.new(f"Poste_RE_{i:04d}", me); c.objects.link(ob)
        ob.matrix_world = Matrix.Translation(q["p"]) @ Matrix.Rotation(math.atan2(q["x"].y, q["x"].x), 4, 'Z')
        ob["rede"] = "MT" if any(v[2] == "MT" and i in v[:2] for v in R["vaos"]) else "BT"
        ob["trafo"] = i in trafos; ob["canteiro"] = bool(p["canteiro"])
    json.dump([{"p": list(q["p"]), "x": list(q["x"]), "y": list(q["y"])} for q in Q], open(os.path.join(AQUI, "quadros_postes.json"), "w"))
    print("postes:", len(P), "com trafo:", len(trafos))


# ------------------------------------------------------------------ fios
def larg(z):
    t = max(0.0, z) / TOPO
    return 0.16 + (0.07 - 0.16) * t


def ponto(pp, qual, k=0):
    p, X, Y = pp["p"], pp["x"], pp["y"]
    if qual == "mt": return p + X * (larg(Z_CRUZ) + 0.05) + Y * (0.85 * k) + Vector((0, 0, Z_CRUZ + 0.255))
    if qual == "bt": return p - X * (larg(Z_BT) + 0.07) + Vector((0, 0, Z_BT + 0.1))
    if qual == "tel1": return p - X * (larg(Z_TEL1) + 0.07) + Vector((0, 0, Z_TEL1))
    if qual == "tel2": return p - X * (larg(Z_TEL2) + 0.07) + Vector((0, 0, Z_TEL2))


def catenaria(a, b, flecha, seg=16):
    return [a.lerp(b, k / seg) - Vector((0, 0, 4.0 * flecha * (k / seg) * (1 - k / seg))) for k in range(seg + 1)]


def carregar_quadros():
    return [{"p": Vector(q["p"]), "x": Vector(q["x"]), "y": Vector(q["y"])} for q in json.load(open(os.path.join(AQUI, "quadros_postes.json")))]


def mats_cabos():
    return (mat_cor("Cabo_MT_aluminio", (0.32, 0.33, 0.34), 0.45, 0.7), mat_cor("Cabo_BT_preto", (0.02, 0.02, 0.022), 0.6),
            mat_cor("Cabo_telecom_preto", (0.03, 0.03, 0.03), 0.65))


def objeto(nome, bm, c):
    me = bpy.data.meshes.new(nome)
    for m in mats_cabos(): me.materials.append(m)
    bm.to_mesh(me); bm.free(); me.polygons.foreach_set("use_smooth", [True] * len(me.polygons))
    ob = bpy.data.objects.new(nome, me); c.objects.link(ob); return ob


def etapa_fios():
    c = col("Fiacao", raiz()); limpar(c)
    Q = carregar_quadros(); P = R["postes"]; n = {"MT": 0, "BT": 0}
    for v in R["vaos"]:
        a, b, tipo = v[0], v[1], v[2]
        A, B = Q[a], Q[b]; L = (A["p"] - B["p"]).length; bm = bmesh.new()
        so_mt = P[a]["canteiro"] and P[b]["canteiro"]
        if tipo == "MT":
            sinal = 1 if A["y"].dot(B["y"]) >= 0 else -1
            for k in (-1, 0, 1): tubo(bm, catenaria(ponto(A, "mt", k), ponto(B, "mt", k * sinal), 0.015 * L), 0.007, 0, 6)
        if tipo == "BT" or not so_mt:   # I08 (30/11/2026): vão BT entre 2 postes de canteiro saía VAZIO (50 nós sem malha no RE_Fiacao.glb)
            tubo(bm, catenaria(ponto(A, "bt"), ponto(B, "bt"), 0.025 * L), 0.018, 1, 8)
            tubo(bm, catenaria(ponto(A, "tel1"), ponto(B, "tel1"), 0.02 * L), 0.011, 2, 6)
            tubo(bm, catenaria(ponto(A, "tel2"), ponto(B, "tel2"), 0.02 * L), 0.009, 2, 6)
        ob = objeto(f"Fios_RE_{a:04d}_{b:04d}", bm, c); ob["tipo"] = tipo; ob["alimentador"] = v[3] if len(v) > 3 else ""
        n[tipo] += 1
    # ligação com as redes de hoje (Vila / Laje Nova): BT + telecom até o poste existente
    for l in R["ligacoes_existentes"]:
        A = Q[l["de"]]; x, y = l["ate"]; bvh = bvh_de("Ref_Calcada"); z = chao_z(bvh, x, y)
        fim = Vector((x, y, z + Z_BT)); L = (A["p"] - fim).length; bm = bmesh.new()
        tubo(bm, catenaria(ponto(A, "bt"), fim, 0.025 * L), 0.018, 1, 8)
        objeto(f"Fios_RE_ligacao_{l['rede'].replace(' ', '')}", bm, c)
    print("vãos:", n, "ligações:", len(R["ligacoes_existentes"]))


# ------------------------------------------------------------------ ramais
def etapa_ramais():
    c = col("Ramais", raiz()); limpar(c)
    Q = carregar_quadros(); bvh_c = bvh_de("Ref_Calcada"); bvh_g = bvh_de("Ref_Asfalto")
    M_CONC = bpy.data.materials.get("EN_Concreto"); M_PVC = mat_cor("EN_Eletroduto_PVC", (0.12, 0.12, 0.12), 0.5)
    for i, r in enumerate(R["ramais"] if RAMAIS_CASAS else []):     # 01/12/2026 (bug 6): sem ramal de casa
        A = Q[r["de"]]; x, y = r["ate"]
        zc = max(chao_z(bvh_c, x, y), 0.0)
        a0 = ponto(A, "bt"); fim = Vector((x, y, zc + 3.2))
        dh = Vector((fim.x - a0.x, fim.y - a0.y, 0)); d = dh.length
        nrm = -dh.normalized() if d > 1e-3 else Vector((1, 0, 0))
        bm = bmesh.new(); tubo(bm, catenaria(a0, fim, 0.03 * (fim - a0).length, 12), 0.008 if not r["grande"] else 0.016, 1, 6)
        rr = bmesh.ops.create_cone(bm, cap_ends=True, segments=10, radius1=0.03, radius2=0.03, depth=0.08)             # roldana na parede
        bmesh.ops.transform(bm, matrix=Matrix.Translation(fim - nrm * 0.1) @ nrm.to_track_quat('Z', 'Y').to_matrix().to_4x4(), verts=rr["verts"])
        cb = bmesh.ops.create_cube(bm, size=1.0)                                                                       # mão-francesa
        bmesh.ops.transform(bm, matrix=Matrix.Translation(fim - nrm * 0.06) @ nrm.to_track_quat('Z', 'Y').to_matrix().to_4x4() @ Matrix.Diagonal((0.03, 0.03, 0.12, 1)), verts=cb["verts"])
        objeto(f"Ramal_RE_{i:04d}", bm, c)
    # descidas subterrâneas (prédios no miolo + saídas da subestação): eletroduto no poste + caixa de passagem
    desc = {s["de"] for s in R["subterraneos"]} | set(R["saidas"].values())
    for j in sorted(desc):
        A = Q[j]; bm = bmesh.new(); base = A["p"] - A["y"] * 0.12
        tubo(bm, [base + Vector((0, 0, -0.3)), base + Vector((0, 0, Z_BT - 0.4))], 0.05, 0, 12, tampa=True)
        for z in (1.0, 3.0, 5.0): caixa_bev(bm, (base.x, base.y, A["p"].z + z), (0.13, 0.13, 0.03), 1, 0.005, 1)          # cintas
        cx = A["p"] - A["y"] * 0.9
        caixa_bev(bm, (cx.x, cx.y, A["p"].z + 0.02), (0.6, 0.6, 0.06), 2, 0.01, 2)                                     # tampa da caixa de passagem
        me = bpy.data.meshes.new(f"Descida_RE_{j:04d}"); me.materials.append(M_PVC); me.materials.append(bpy.data.materials["EN_Aco_Galvanizado"]); me.materials.append(M_CONC)
        bm.to_mesh(me); bm.free(); c.objects.link(bpy.data.objects.new(me.name, me))
    print("ramais:", len(R["ramais"]) if RAMAIS_CASAS else "0 (RAMAIS_CASAS = False, 01/12/2026)", "descidas subterrâneas:", len(desc))


# ------------------------------------------------------------------ conferir
def etapa_conferir():
    bvh_p = bvh_de("Ref_Predios"); bvh_c = bvh_de("Ref_Calcada"); bvh_a = bvh_de("Ref_Asfalto")
    def chao_sob(q):
        zs = [h.z for h in (b.ray_cast(q, Vector((0, 0, -1)))[0] for b in (bvh_c, bvh_a)) if h is not None and h.z < q.z]
        return max(zs) if zs else 0.0
    ruins, baixos, minimo = [], [], 99.0
    for ob in bpy.data.collections["Fiacao"].objects:
        me = ob.data; vs = [ob.matrix_world @ v.co for v in list(me.vertices)[::7]]
        for v in vs:
            h = v.z - chao_sob(v); minimo = min(minimo, h)
            if h < 4.5: baixos.append(ob.name); break
        bate = False
        for k in range(0, len(me.vertices) - 8, 8):
            a = ob.matrix_world @ me.vertices[k].co; b = ob.matrix_world @ me.vertices[k + 8].co
            d = b - a
            if d.length > 1e-3 and bvh_p.ray_cast(a, d.normalized(), d.length)[0] is not None: bate = True; break
        if bate: ruins.append(ob.name)
    dentro = []
    for ob in bpy.data.collections["Postes"].objects:
        p = ob.matrix_world.translation
        h = bvh_p.ray_cast(p + Vector((0, 0, 0.5)), Vector((0, 0, 1)), 8.0)[0]
        if h is not None: dentro.append(ob.name)
    Q = carregar_quadros(); arq = os.path.join(AQUI, "vaos_proibidos.json")
    proib = json.load(open(arq)) if os.path.exists(arq) else []
    for nome in set(ruins) | set(baixos):
        if nome.count("_") != 3: continue
        a, b = int(nome.split("_")[2]), int(nome.split("_")[3])
        proib.append([[round(Q[a]["p"].x, 1), round(Q[a]["p"].y, 1)], [round(Q[b]["p"].x, 1), round(Q[b]["p"].y, 1)]])
    json.dump(proib, open(arq, "w")); print("vãos proibidos acumulados:", len(proib))
    print("vãos que batem em prédio:", len(ruins), ruins[:15])
    print("vãos com cabo < 4,5 m do chão:", len(set(baixos)), sorted(set(baixos))[:15], "menor altura:", round(minimo, 2))
    print("postes sob/dentro de prédio:", len(dentro), dentro[:15])


for e in ETAPAS:
    globals()["etapa_" + e]()
    print("etapa", e, "ok")
