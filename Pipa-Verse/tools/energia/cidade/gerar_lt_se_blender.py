# [19/10/2026] Linha de transmissão 138 kV + Subestação Reelo 138/13,8 kV (planta aprovada 19/10, posição revista: a leste o
# terreno do jogo acaba em x 1100 -> SE ao norte da Perimetral em (810, 610), LT descendo o morro do nordeste).
# Roda no Blender da rede (fila rede.sh), depois de gerar_rede_blender.py (usa as funções e os materiais de lá).
# ETAPAS: terreno (referência: morro do Unity), torres (4 torres treliçadas + cabos), subestacao (pátio completo + acesso).
# Coordenadas: X = x Unity, Y = z Unity, Z = altura (iguais a malha.json / rede_nova.json).
import bpy, bmesh, json, math, os
import numpy as np
from mathutils import Vector, Matrix
from mathutils.bvhtree import BVHTree

AQUI = r"D:\Pipa Verse\Pipa-Verse\tools\energia\cidade"
_et = globals().get("ETAPAS", [])
G = {"ETAPAS": [], "__name__": "__lib__", "bpy": bpy}
exec(compile(open(os.path.join(AQUI, "gerar_rede_blender.py"), encoding="utf-8").read(), "gerar_rede_blender.py", "exec"), G)
col, limpar, mat_cor, tubo, caixa_bev, raiz, ref, catenaria = (G[k] for k in ("col", "limpar", "mat_cor", "tubo", "caixa_bev", "raiz", "ref", "catenaria"))
R = G["R"]; ETAPAS = _et

M_ACO = mat_cor("EN_Aco_Galvanizado", (0.62, 0.64, 0.66), 0.38, 0.9)
M_VIDRO = mat_cor("LT_Vidro_Isolador", (0.30, 0.52, 0.45), 0.05, 0.0)
M_PORC = mat_cor("SE_Porcelana_Marrom", (0.33, 0.17, 0.10), 0.2)
M_POLIM = mat_cor("SE_Polimero_Cinza", (0.55, 0.57, 0.58), 0.4)
M_CONC = bpy.data.materials.get("EN_Concreto") or mat_cor("EN_Concreto", (0.55, 0.55, 0.53), 0.85)
M_CABO = mat_cor("LT_Cabo_CAA", (0.55, 0.56, 0.57), 0.35, 0.85)
M_TANQUE = mat_cor("SE_Tanque_Cinza", (0.52, 0.56, 0.57), 0.5, 0.5)
M_BRITA = mat_cor("SE_Brita", (0.46, 0.45, 0.43), 1.0)
M_BLOCO = mat_cor("SE_Bloco_Pintado", (0.82, 0.80, 0.74), 0.85)
M_VERDE = mat_cor("SE_Faixa_Verde", (0.12, 0.42, 0.25), 0.7)
M_VIDRO_J = mat_cor("SE_Vidro_Janela", (0.22, 0.30, 0.34), 0.05, 0.3)
M_ASF = mat_cor("SE_Asfalto", (0.16, 0.165, 0.17), 0.9)
M_AMARELO = mat_cor("SE_Placa_Amarela", (0.95, 0.75, 0.05), 0.5)
M_PRETO = mat_cor("SE_Preto", (0.03, 0.03, 0.03), 0.6)
SE = Vector((R["SE"][0], R["SE"][1], 0)); SE_W, SE_H = 60.0, 44.0


def malha_obj(nome, bm, mats, c, liso=False):
    me = bpy.data.meshes.get(nome)
    if me: me.clear_geometry(); me.materials.clear()
    else: me = bpy.data.meshes.new(nome)
    for m in mats: me.materials.append(m)
    bm.to_mesh(me); bm.free()
    if liso: me.polygons.foreach_set("use_smooth", [True] * len(me.polygons))
    ob = bpy.data.objects.get(nome) or bpy.data.objects.new(nome, me)
    ob.data = me
    if ob.name not in c.objects: c.objects.link(ob)
    return ob


# ------------------------------------------------------------------ terreno (referência)
def etapa_terreno():
    d = np.load(os.path.join(AQUI, "terreno.npz")); V, T = d["v"], d["t"]
    me = bpy.data.meshes.get("Ref_Terreno") or bpy.data.meshes.new("Ref_Terreno"); me.clear_geometry()
    me.from_pydata([tuple(map(float, v)) for v in V], [], [tuple(map(int, t)) for t in T]); me.validate()
    me.materials.clear(); me.materials.append(mat_cor("REF_Terreno", (0.30, 0.42, 0.24), 1.0))
    ob = bpy.data.objects.get("Ref_Terreno") or bpy.data.objects.new("Ref_Terreno", me)
    if ob.name not in ref().objects: ref().objects.link(ob)
    ob.hide_select = True
    g = bpy.data.objects.get("Ref_Grama")
    if g: bpy.data.objects.remove(g)                      # o terreno do Unity substitui a grama plana
    print("terreno:", len(T), "triângulos")


_bvh_t = None
def chao(x, y):
    global _bvh_t
    if _bvh_t is None:
        ob = bpy.data.objects["Ref_Terreno"]; me = ob.data
        _bvh_t = BVHTree.FromPolygons([v.co.copy() for v in me.vertices], [tuple(p.vertices) for p in me.polygons])
    h = _bvh_t.ray_cast(Vector((x, y, 300)), Vector((0, 0, -1)))[0]
    return h.z if h is not None else 0.0


# ------------------------------------------------------------------ cantoneira (perfil L de aço)
def cantoneira(bm, a, b, w, t, dentro, mi=0):
    """L w x w x t de a até b; abas abrindo para o lado 'dentro' (vetor que aponta para o miolo da torre)"""
    d = (b - a)
    if d.length < 1e-4: return
    d.normalize()
    u = (dentro - d * dentro.dot(d))
    if u.length < 1e-5: u = d.orthogonal()
    u.normalize(); v = d.cross(u).normalized()
    if v.dot(dentro) < 0: v = -v
    perfil = [(0, 0), (w, 0), (w, t), (t, t), (t, w), (0, w)]
    aneis = [[bm.verts.new(p + u * x + v * y) for x, y in perfil] for p in (a, b)]
    for k in range(6):
        f = bm.faces.new((aneis[0][k], aneis[0][(k + 1) % 6], aneis[1][(k + 1) % 6], aneis[1][k])); f.material_index = mi
    f = bm.faces.new(aneis[0][::-1]); f.material_index = mi
    f = bm.faces.new(aneis[1]); f.material_index = mi


def isolador_cadeia(bm, topo, n_discos, eixo, mi_vidro, mi_aco):
    """cadeia de discos de vidro (Ø 254 mm, passo 146 mm) pendurada de 'topo' na direção 'eixo' (unitário)"""
    q = eixo.to_track_quat('Z', 'Y').to_matrix().to_4x4()
    def em(c, verts): bmesh.ops.transform(bm, matrix=Matrix.Translation(c) @ q, verts=verts)
    r = bmesh.ops.create_cone(bm, cap_ends=True, segments=10, radius1=0.02, radius2=0.02, depth=0.18); em(topo + eixo * 0.09, r["verts"])
    for f in {f for v in r["verts"] for f in v.link_faces}: f.material_index = mi_aco
    p = topo + eixo * 0.2
    for k in range(n_discos):
        c = p + eixo * (0.146 * k)
        for (r1, r2, h, dz, m) in ((0.127, 0.05, 0.035, 0.03, mi_vidro), (0.05, 0.03, 0.05, -0.01, mi_vidro), (0.115, 0.127, 0.012, 0.055, mi_vidro), (0.016, 0.016, 0.06, -0.05, mi_aco)):
            r = bmesh.ops.create_cone(bm, cap_ends=True, segments=20 if r1 > 0.1 else 10, radius1=r1, radius2=r2, depth=h)
            em(c + eixo * dz, r["verts"])
            for f in {f for v in r["verts"] for f in v.link_faces}: f.material_index = m
    fim = p + eixo * (0.146 * n_discos + 0.05)
    r = bmesh.ops.create_cone(bm, cap_ends=True, segments=10, radius1=0.035, radius2=0.035, depth=0.22)      # grampo de suspensão
    bmesh.ops.transform(bm, matrix=Matrix.Translation(fim + eixo * 0.06) @ eixo.orthogonal().normalized().to_track_quat('Z', 'Y').to_matrix().to_4x4(), verts=r["verts"])
    for f in {f for v in r["verts"] for f in v.link_faces}: f.material_index = mi_aco
    return fim + eixo * 0.06


# ------------------------------------------------------------------ torre 138 kV de suspensão, circuito simples
NIVEIS = [0.0, 4.5, 8.5, 12.0, 15.0, 18.0, 21.0]          # corpo (tronco de pirâmide)
CABECA = [21.0, 23.5, 26.5, 29.5, 33.0]                   # gaiola reta
B0, BW = 3.6, 0.8                                          # meia-base e meia-cintura


def meia(z):
    return BW if z >= 21.0 else B0 + (BW - B0) * (z / 21.0)


def torre(nome, base, dir_linha, c):
    """base = Vector no pé (média do terreno das 4 pernas); dir_linha = Vector XY; retorna os pontos de fixação dos cabos"""
    X = Vector((dir_linha.x, dir_linha.y, 0)).normalized(); Y = Vector((-X.y, X.x, 0)); Z = Vector((0, 0, 1))
    P = lambda sx, sy, z: base + X * (sx * meia(z)) + Y * (sy * meia(z)) + Z * z
    cantos = [(1, 1), (-1, 1), (-1, -1), (1, -1)]
    bm = bmesh.new()
    # pernas com extensão até o terreno de cada uma (pernas desniveladas, como no morro de verdade)
    for sx, sy in cantos:
        pe = P(sx, sy, 0); zt = chao(pe.x, pe.y) - base.z
        dentro = -(X * sx + Y * sy)
        cantoneira(bm, P(sx, sy, 0) + Z * min(zt, 0) - Z * 0.3, P(sx, sy, NIVEIS[1]), 0.15, 0.012, dentro)
        for z0, z1 in zip(NIVEIS[1:-1] + CABECA[:-1], NIVEIS[2:] + CABECA[1:]):
            cantoneira(bm, P(sx, sy, z0), P(sx, sy, z1), 0.15 if z0 < 21 else 0.10, 0.012 if z0 < 21 else 0.008, dentro)
        # fundação: bloco de concreto aparente + chapa
        f = P(sx, sy, 0) + Z * zt
        caixa_bev(bm, (f.x, f.y, f.z + 0.2), (0.9, 0.9, 0.6), 1, 0.03, 2)
    # contraventamentos (X em cada face) + horizontais
    faces = [((1, 1), (-1, 1)), ((-1, 1), (-1, -1)), ((-1, -1), (1, -1)), ((1, -1), (1, 1))]
    niveis = NIVEIS + CABECA[1:]
    for (a1, a2) in faces:
        nrm = -(X * (a1[0] + a2[0]) + Y * (a1[1] + a2[1])).normalized()
        for z0, z1 in zip(niveis[:-1], niveis[1:]):
            cantoneira(bm, P(*a1, z0), P(*a2, z1), 0.08, 0.006, nrm)
            cantoneira(bm, P(*a2, z0), P(*a1, z1), 0.08, 0.006, nrm)
            if z1 < 21:                                              # redundantes: meio da diagonal até o meio da horizontal
                m1 = (P(*a1, z0) + P(*a2, z1)) / 2; mh = (P(*a1, z0) + P(*a2, z0)) / 2
                cantoneira(bm, mh, m1, 0.05, 0.005, nrm)
        for z in niveis[1:]:
            cantoneira(bm, P(*a1, z), P(*a2, z), 0.07 if z < 21 else 0.06, 0.006, nrm)
    # diafragmas (horizontais em diagonal no plano) na cintura e no topo
    for z in (12.0, 21.0, 33.0):
        cantoneira(bm, P(1, 1, z), P(-1, -1, z), 0.07, 0.006, Z)
        cantoneira(bm, P(-1, 1, z), P(1, -1, z), 0.07, 0.006, Z)
    # mísulas (braços) treliçadas: duas embaixo (±Y, 4,2 m, z 21) e uma em cima (+Y, 3,6 m, z 26,5)
    fix = []
    for lado, z_b, L in ((1, 21.0, 4.2), (-1, 21.0, 4.2), (1, 26.5, 3.6)):
        ponta = base + Y * (lado * (BW + L)) + Z * z_b
        sup = [P(sx, lado, z_b + 2.2) for sx in (1, -1)]; inf = [P(sx, lado, z_b) for sx in (1, -1)]
        for s in sup + inf: cantoneira(bm, s, ponta + (Z * 0.0), 0.08, 0.006, -Y * lado)
        n_ = 5
        for k in range(1, n_):                                      # treliçado: montantes e diagonais ao longo do braço
            t = k / n_
            for sx in (1, -1):
                a = P(sx, lado, z_b).lerp(ponta, t); b = P(sx, lado, z_b + 2.2).lerp(ponta, t)
                cantoneira(bm, a, b, 0.05, 0.005, -X * sx)
                a2 = P(sx, lado, z_b).lerp(ponta, (k - 1) / n_)
                cantoneira(bm, a2, b, 0.05, 0.005, -X * sx)
            cantoneira(bm, P(1, lado, z_b).lerp(ponta, t), P(-1, lado, z_b).lerp(ponta, t), 0.05, 0.005, Z)
        fix.append(isolador_cadeia(bm, ponta - Z * 0.05, 10, -Z, 2, 0))
    # pico do para-raios (cabo guarda) no topo
    topo = base + Z * 33.0
    for sx, sy in cantos: cantoneira(bm, P(sx, sy, 33.0), topo + Z * 2.0, 0.06, 0.006, -(X * sx + Y * sy))
    pr = topo + Z * 2.0
    caixa_bev(bm, (pr.x, pr.y, pr.z + 0.08), (0.2, 0.2, 0.16), 0, 0.02, 2)
    fix.append(pr + Z * 0.15)
    # dispositivo antiescalada (grade com farpas a 4 m) + placa de perigo
    for (a1, a2) in faces:
        for dz in (3.8, 4.1, 4.4): cantoneira(bm, P(*a1, dz), P(*a2, dz), 0.04, 0.004, Z)
    pl = P(0, -1, 3.0) - Y * 0.05
    caixa_bev(bm, (pl.x, pl.y, pl.z), (0.4, 0.02, 0.3), 3, 0.004, 1, Matrix.Rotation(math.atan2(X.y, X.x), 3, 'Z'))
    ob = malha_obj(nome, bm, [M_ACO, M_CONC, M_VIDRO, M_AMARELO], c)
    ob["tipo"] = "torre_138kV_suspensao"
    return fix


def etapa_torres():
    c = col("Linha_Transmissao", raiz()); limpar(c)
    pts = [Vector((x, y, 0)) for x, y in R["LT"]]
    portico = SE + Vector((SE_W / 2 - 4, SE_H / 2 - 9, 0))                 # pórtico de entrada no canto NE da subestação
    seq = [pts[0] + (pts[0] - pts[1]).normalized() * 70] + pts + [portico]  # 1º ponto: cabo seguindo para fora do mapa
    fixs = []
    for i, p in enumerate(pts):
        d = ((seq[i + 2] - seq[i + 1]).normalized() + (seq[i + 1] - seq[i]).normalized())
        zs = [chao(p.x + dx, p.y + dy) for dx in (-3.6, 3.6) for dy in (-3.6, 3.6)]
        base = Vector((p.x, p.y, max(zs)))                                  # pé no canto mais alto; as outras pernas descem
        fixs.append(torre(f"Torre_LT_{i + 1}", base, d, c))
        print(f"Torre_LT_{i + 1}", [round(v, 1) for v in base], "desnível das pernas", round(max(zs) - min(zs), 1))
    # pontos do pórtico (feitos na etapa da subestação; aqui só a posição) e do "fora do mapa"
    zp = 11.5; dp = (pts[-1] - portico).normalized(); Yp = Vector((0, 1, 0))
    fim_portico = [portico + Vector((0, -3.0, zp)), portico + Vector((0, 3.0, zp)), portico + Vector((0, 0.0, zp)), portico + Vector((0, 0, zp + 3.5))]
    fora = seq[0]; zf = chao(min(fora.x, 1099), min(fora.y, 751)) + 20
    fim_fora = [fora + Vector((0, 0, zf + 1)), fora + Vector((0, 0, zf + 1)), fora + Vector((0, 0, zf + 6)), fora + Vector((0, 0, zf + 14))]
    ordem = [[2, 0, 1, 3]]                                                 # (sem troca de fase)
    bm = bmesh.new()
    cadeia = [fim_fora] + fixs + [fim_portico]
    for a, b in zip(cadeia[:-1], cadeia[1:]):
        for k in range(4):
            A, B = a[k], b[k]; L = (A - B).length
            tubo(bm, catenaria(A, B, (0.03 if k < 3 else 0.025) * L, 28), 0.0105 if k < 3 else 0.0048, 0 if k < 3 else 1, 8)
    malha_obj("Cabos_LT_138kV", bm, [M_CABO, M_ACO], c, liso=True)
    # esferas de sinalização (vermelho/branco) no cabo guarda do vão mais alto, como manda a norma aeronáutica
    bm = bmesh.new(); a, b = cadeia[1][3], cadeia[2][3]; L = (a - b).length; cat = catenaria(a, b, 0.025 * L, 28)
    for k, t in enumerate((0.33, 0.66)):
        q = cat[int(t * 28)] - Vector((0, 0, 0.35)); r = bmesh.ops.create_uvsphere(bm, u_segments=20, v_segments=12, radius=0.3)
        bmesh.ops.translate(bm, vec=q, verts=r["verts"])
        for f in {f for v in r["verts"] for f in v.link_faces}: f.material_index = k % 2
    malha_obj("Esferas_sinalizacao_LT", bm, [mat_cor("LT_Esfera_Laranja", (0.95, 0.35, 0.05), 0.4), mat_cor("LT_Esfera_Branca", (0.92, 0.92, 0.9), 0.4)], c, liso=True)


# ------------------------------------------------------------------ subestação
def bucha(bm, base, h, r, n_saias, mi, mi_aco):
    """bucha/isolador de coluna com saias (porcelana ou polímero)"""
    r_ = bmesh.ops.create_cone(bm, cap_ends=True, segments=16, radius1=r * 0.6, radius2=r * 0.5, depth=h)
    bmesh.ops.translate(bm, vec=base + Vector((0, 0, h / 2)), verts=r_["verts"])
    for f in {f for v in r_["verts"] for f in v.link_faces}: f.material_index = mi
    for k in range(n_saias):
        z = 0.12 * h + (0.8 * h) * k / max(1, n_saias - 1)
        rr = bmesh.ops.create_cone(bm, cap_ends=True, segments=20, radius1=r * (1.6 if k % 2 == 0 else 1.3), radius2=r * 0.6, depth=0.04)
        bmesh.ops.translate(bm, vec=base + Vector((0, 0, z)), verts=rr["verts"])
        for f in {f for v in rr["verts"] for f in v.link_faces}: f.material_index = mi
    for z, rr_ in ((0.0, r * 1.2), (h, r * 1.0)):                                     # flanges
        rr = bmesh.ops.create_cone(bm, cap_ends=True, segments=16, radius1=rr_, radius2=rr_, depth=0.06)
        bmesh.ops.translate(bm, vec=base + Vector((0, 0, z)), verts=rr["verts"])
        for f in {f for v in rr["verts"] for f in v.link_faces}: f.material_index = mi_aco
    return base + Vector((0, 0, h + 0.05))


def suporte(bm, base, h, mi):
    """suporte tubular de equipamento (coluna Ø 0,27 m + chapa de base + chapa de topo)"""
    tubo(bm, [base, base + Vector((0, 0, h))], 0.135, mi, 16, tampa=True)
    caixa_bev(bm, (base.x, base.y, base.z + 0.03), (0.6, 0.6, 0.06), mi, 0.01, 1)
    caixa_bev(bm, (base.x, base.y, base.z + h), (0.5, 0.5, 0.04), mi, 0.01, 1)
    return base + Vector((0, 0, h + 0.02))


def transformador(bm, c, nome_lado):
    """transformador de força 25 MVA 138/13,8 kV: tanque, tampa, 4 bancos de radiadores, conservador, buchas AT/BT, comutador"""
    m = dict(tq=0, aco=1, porc=2, conc=3, pret=4, polim=5)
    x, y, z = c
    caixa_bev(bm, (x, y, z + 0.25), (6.5, 4.4, 0.5), m["conc"], 0.03, 2)                                # base de concreto
    for sx in (-1, 1):                                                                                   # bacia de contenção (mureta)
        caixa_bev(bm, (x + sx * 3.4, y, z + 0.15), (0.2, 5.0, 0.3), m["conc"], 0.02, 1)
    for sy in (-1, 1):
        caixa_bev(bm, (x, y + sy * 2.5, z + 0.15), (7.0, 0.2, 0.3), m["conc"], 0.02, 1)
    zt = z + 0.5
    caixa_bev(bm, (x, y, zt + 1.6), (4.2, 2.6, 3.2), m["tq"], 0.08, 3)                                   # tanque
    caixa_bev(bm, (x, y, zt + 3.25), (4.4, 2.8, 0.12), m["tq"], 0.03, 2)                                 # tampa
    for k in range(5):                                                                                   # nervuras do tanque
        caixa_bev(bm, (x - 1.8 + k * 0.9, y + 1.32, zt + 1.6), (0.12, 0.08, 3.0), m["tq"], 0.02, 1)
        caixa_bev(bm, (x - 1.8 + k * 0.9, y - 1.32, zt + 1.6), (0.12, 0.08, 3.0), m["tq"], 0.02, 1)
    for sx in (-1, 1):                                                                                   # radiadores: 2 bancos por lado
        for b in (-0.65, 0.65):
            cx = x + sx * 2.6
            tubo(bm, [Vector((x + sx * 2.1, y + b, zt + 2.7)), Vector((cx, y + b, zt + 2.7))], 0.08, m["tq"], 12)
            tubo(bm, [Vector((x + sx * 2.1, y + b, zt + 0.5)), Vector((cx, y + b, zt + 0.5))], 0.08, m["tq"], 12)
            for k in range(12):
                caixa_bev(bm, (cx + sx * 0.04 * 0, y + b - 0.5 + k * 0.09, zt + 1.6), (0.5, 0.012, 2.4), m["tq"], 0.004, 1)
    tubo(bm, [Vector((x - 1.2, y + 0.9, zt + 4.4)), Vector((x + 1.2, y + 0.9, zt + 4.4))], 0.42, m["tq"], 24, tampa=True)   # conservador
    for sx in (-1, 1):
        tubo(bm, [Vector((x + sx * 1.0, y + 0.9, zt + 3.3)), Vector((x + sx * 1.0, y + 0.9, zt + 4.0))], 0.06, m["aco"], 10)
    tubo(bm, [Vector((x + 0.2, y + 0.9, zt + 4.0)), Vector((x + 0.2, y + 0.3, zt + 3.3))], 0.035, m["aco"], 10)                # tubulação do relé Buchholz
    caixa_bev(bm, (x - 2.2, y - 0.6, zt + 1.2), (0.25, 1.0, 1.4), m["tq"], 0.03, 2)                        # comutador sob carga
    caixa_bev(bm, (x + 1.5, y - 1.45, zt + 1.3), (0.9, 0.3, 1.1), m["tq"], 0.03, 2)                        # painel de controle
    at, bt = [], []
    for k, dy in enumerate((-0.8, 0.0, 0.8)):                                                            # buchas AT 138 kV (inclinadas p/ fora)
        at.append(bucha(bm, Vector((x - 1.3, y + dy, zt + 3.3)), 2.6, 0.13, 12, m["porc"], m["aco"]))
        bt.append(bucha(bm, Vector((x + 1.4, y + dy, zt + 3.3)), 0.8, 0.09, 5, m["porc"], m["aco"]))   # buchas BT 13,8 kV
    bucha(bm, Vector((x + 1.4, y + 1.0, zt + 3.3)), 0.6, 0.07, 4, m["porc"], m["aco"])                    # neutro
    for k, p in enumerate(at):                                                                           # para-raios de AT junto do trafo
        s = suporte(bm, Vector((x - 3.6, y - 0.8 + 0.8 * k, z + 0.5)), 3.2, m["aco"])
        bucha(bm, s, 1.6, 0.1, 10, m["polim"], m["aco"])
    return at, bt


def portico(bm, base, vao, h):
    """pórtico treliçado de entrada da linha (2 colunas quadradas 0,8 m + viga treliçada)"""
    colunas = []
    for sy in (-1, 1):
        b = base + Vector((0, sy * vao / 2, 0)); colunas.append(b)
        s = 0.4; cs = [(1, 1), (-1, 1), (-1, -1), (1, -1)]
        for sx_, sy_ in cs: cantoneira(bm, b + Vector((sx_ * s, sy_ * s, 0)), b + Vector((sx_ * s * 0.6, sy_ * s * 0.6, h)), 0.08, 0.006, -Vector((sx_, sy_, 0)))
        niv = [0, 1.5, 3, 4.5, 6, 7.5, 9, 10.5, h]
        for (a1, a2) in zip(cs, cs[1:] + cs[:1]):
            for z0, z1 in zip(niv[:-1], niv[1:]):
                k0 = s * (1 - 0.4 * z0 / h); k1 = s * (1 - 0.4 * z1 / h)
                cantoneira(bm, b + Vector((a1[0] * k0, a1[1] * k0, z0)), b + Vector((a2[0] * k1, a2[1] * k1, z1)), 0.05, 0.005, Vector((0, 0, 1)))
                cantoneira(bm, b + Vector((a1[0] * k1, a1[1] * k1, z1)), b + Vector((a2[0] * k1, a2[1] * k1, z1)), 0.05, 0.005, Vector((0, 0, 1)))
        caixa_bev(bm, (b.x, b.y, b.z + 0.25), (1.2, 1.2, 0.5), 1, 0.03, 2)
        tubo(bm, [b + Vector((0, 0, h)), b + Vector((0, 0, h + 3.5))], 0.07, 0, 12, tampa=True)   # mastro do cabo guarda
    # viga: 4 banzos + treliça
    z = h; s = 0.35
    for sx_, sz_ in ((1, 1), (-1, 1), (1, -1), (-1, -1)):
        cantoneira(bm, colunas[0] + Vector((sx_ * s, 0, z + sz_ * s)), colunas[1] + Vector((sx_ * s, 0, z + sz_ * s)), 0.07, 0.006, Vector((-sx_, 0, -sz_)))
    n_ = int(vao / 1.0)
    for k in range(n_):
        a = colunas[0].lerp(colunas[1], k / n_); b = colunas[0].lerp(colunas[1], (k + 1) / n_)
        for sx_ in (1, -1):
            cantoneira(bm, a + Vector((sx_ * s, 0, z - s)), b + Vector((sx_ * s, 0, z + s)), 0.04, 0.004, Vector((-sx_, 0, 0)))
        for sz_ in (1, -1):
            cantoneira(bm, a + Vector((s, 0, z + sz_ * s)), b + Vector((-s, 0, z + sz_ * s)), 0.04, 0.004, Vector((0, 0, -sz_)))


def seccionadora(bm, base, sentido):
    """chave seccionadora de abertura central (2 colunas de isoladores + lâmina) sobre base de aço"""
    caixa_bev(bm, (base.x, base.y, base.z + 2.6), (2.2, 0.35, 0.25), 1, 0.02, 2)
    suporte(bm, base, 2.45, 1)
    tops = []
    for s in (-0.8, 0.8):
        b = base + sentido * s + Vector((0, 0, 2.75)); tops.append(bucha(bm, b, 1.4, 0.09, 9, 2, 1))
    tubo(bm, [tops[0] + Vector((0, 0, 0.05)), tops[1] + Vector((0, 0, 0.05))], 0.035, 1, 10, tampa=True)
    return tops


def disjuntor(bm, base):
    """disjuntor SF6 tanque vivo (pólo: coluna isolante + câmara)"""
    s = suporte(bm, base, 2.3, 1)
    caixa_bev(bm, (s.x, s.y, s.z + 0.35), (0.7, 0.7, 0.7), 1, 0.04, 2)                # caixa do mecanismo
    t = bucha(bm, s + Vector((0, 0, 0.7)), 1.6, 0.14, 10, 2, 1)
    return bucha(bm, t, 1.2, 0.16, 7, 2, 1)


def casa_comando(bm, c, w, d, h):
    """casa de comando e painéis 13,8 kV: alvenaria pintada, faixa verde, platibanda, porta de aço, janelas com grade, ar-condicionado"""
    x, y, z = c
    caixa_bev(bm, (x, y, z + 0.15), (w + 0.6, d + 0.6, 0.3), 3, 0.02, 1)                 # calçada/radier
    caixa_bev(bm, (x, y, z + 0.3 + h / 2), (w, d, h), 0, 0.02, 2)                        # corpo
    caixa_bev(bm, (x, y, z + 0.3 + 0.5), (w + 0.04, d + 0.04, 1.0), 4, 0.01, 1)          # faixa verde
    caixa_bev(bm, (x, y, z + 0.3 + h + 0.45), (w + 0.1, d + 0.1, 0.9), 0, 0.02, 2)        # platibanda
    caixa_bev(bm, (x, y, z + 0.3 + h + 0.82), (w + 0.2, d + 0.2, 0.08), 3, 0.01, 1)       # rufo
    for k, dx in enumerate((-w / 2 + 2.5, w / 2 - 2.5)):                                   # 2 portas de aço duplas na frente (sul)
        caixa_bev(bm, (x + dx, y - d / 2 - 0.03, z + 0.3 + 1.2), (2.0, 0.08, 2.4), 1, 0.01, 1)
        caixa_bev(bm, (x + dx, y - d / 2 - 0.08, z + 0.3 + 1.2), (0.02, 0.04, 2.3), 5, 0.005, 1)
    for k in range(4):                                                                      # janelas altas com grade
        dx = -w / 2 + 4.5 + k * (w - 9) / 3
        caixa_bev(bm, (x + dx, y - d / 2 - 0.02, z + 0.3 + h - 1.0), (1.4, 0.06, 0.8), 6, 0.01, 1)
        for g in range(6): caixa_bev(bm, (x + dx - 0.6 + g * 0.24, y - d / 2 - 0.07, z + 0.3 + h - 1.0), (0.02, 0.02, 0.8), 1, 0.003, 1)
    for k in range(3):                                                                      # condensadoras de ar-condicionado
        dx = -w / 2 + 3 + k * 2.2
        caixa_bev(bm, (x + dx, y + d / 2 + 0.4, z + 0.3 + 2.2), (0.9, 0.35, 0.65), 7, 0.03, 2)
        tubo(bm, [Vector((x + dx, y + d / 2 + 0.58, z + 0.3 + 2.2)), Vector((x + dx, y + d / 2 + 0.6, z + 0.3 + 2.2))], 0.22, 5, 20, tampa=True)
    # placa da SE na fachada
    caixa_bev(bm, (x, y - d / 2 - 0.04, z + 0.3 + h - 0.1), (4.0, 0.05, 0.7), 4, 0.01, 1)


def concertina(bm, a, b, mi):
    """arame farpado em espiral (concertina) sobre o muro"""
    d = b - a; L = d.length; d.normalize(); u = d.cross(Vector((0, 0, 1))).normalized(); v = Vector((0, 0, 1))
    n = int(L / 0.25) * 6; r = 0.22
    pts = [a + d * (L * k / n) + (u * math.cos(k * math.pi / 3) + v * math.sin(k * math.pi / 3)) * r + v * r for k in range(n + 1)]
    tubo(bm, pts, 0.004, mi, 4)


def etapa_subestacao():
    c = col("Subestacao", raiz()); limpar(c)
    zp = 0.8                                                                     # cota do pátio (corte de até ~2 m no morro)
    x0, x1, y0, y1 = SE.x - SE_W / 2, SE.x + SE_W / 2, SE.y - SE_H / 2, SE.y + SE_H / 2
    O = Vector((SE.x, SE.y, zp))
    # 1) pátio de brita + acesso asfaltado até a Perimetral + calçada interna
    bm = bmesh.new()
    caixa_bev(bm, (SE.x, SE.y, zp - 0.25), (SE_W, SE_H, 0.5), 0, 0.02, 1)
    caixa_bev(bm, (SE.x - 14, y0 - 3.6, zp - 0.12), (7.0, 7.5, 0.24), 1, 0.02, 1)          # acesso (portão em x-14)
    caixa_bev(bm, (SE.x - 14, SE.y - 8, zp + 0.05), (6.0, 28.0, 0.12), 1, 0.01, 1)          # via interna até a casa de comando/trafos
    malha_obj("SE_Patio", bm, [M_BRITA, M_ASF], c)
    # 2) muro de blocos 2,5 m com pilares, concertina e portão de correr
    bm = bmesh.new(); hm = 2.5
    lados = [((x0, y0), (SE.x - 17.2, y0)), ((SE.x - 10.8, y0), (x1, y0)), ((x1, y0), (x1, y1)), ((x1, y1), (x0, y1)), ((x0, y1), (x0, y0))]
    for (ax, ay), (bx, by) in lados:
        a = Vector((ax, ay, zp)); b = Vector((bx, by, zp)); L = (b - a).length; d = (b - a).normalized()
        caixa_bev(bm, ((a + b) / 2 + Vector((0, 0, hm / 2))), (L if abs(d.x) > 0.5 else 0.19, L if abs(d.y) > 0.5 else 0.19, hm), 0, 0.01, 1)
        for k in range(int(L / 3.0) + 1):                                     # pilares a cada 3 m
            p = a + d * min(L, k * 3.0)
            caixa_bev(bm, (p.x, p.y, zp + hm / 2 + 0.05), (0.3, 0.3, hm + 0.1), 0, 0.015, 1)
        concertina(bm, a + Vector((0, 0, hm + 0.05)), b + Vector((0, 0, hm + 0.05)), 1)
    gx = SE.x - 14
    for k in range(9):                                                         # portão de correr de tela + quadro
        caixa_bev(bm, (gx - 3 + k * 0.75, y0, zp + 1.15), (0.04, 0.04, 2.2), 1, 0.004, 1)
    for z in (0.1, 1.15, 2.2): caixa_bev(bm, (gx, y0, zp + z), (6.4, 0.05, 0.06), 1, 0.005, 1)
    caixa_bev(bm, (gx + 4.2, y0 - 0.05, zp + 1.8), (0.8, 0.03, 0.6), 2, 0.005, 1)            # placa "PERIGO – ALTA TENSÃO"
    malha_obj("SE_Muro", bm, [M_BLOCO, M_ACO, M_AMARELO], c)
    # 3) casa de comando (oeste)
    bm = bmesh.new(); casa_comando(bm, (x0 + 9.0, SE.y - 6.0, zp), 14.0, 8.0, 4.0)
    malha_obj("SE_Casa_Comando", bm, [M_BLOCO, M_ACO, M_PORC, M_CONC, M_VERDE, M_PRETO, M_VIDRO_J, mat_cor("SE_Condensadora", (0.88, 0.88, 0.86), 0.5)], c)
    # 4) dois transformadores de força + parede corta-fogo
    bm = bmesh.new()
    tfs = [transformador(bm, (SE.x + 2, SE.y + 6.5 + dy, zp), "TF") for dy in (-9.0, 0.0)]
    caixa_bev(bm, (SE.x + 2, SE.y + 2.0, zp + 3.5), (8.0, 0.3, 7.0), 3, 0.02, 1)
    malha_obj("SE_Transformadores", bm, [M_TANQUE, M_ACO, M_PORC, M_CONC, M_PRETO, M_POLIM], c)
    # 5) setor 138 kV: pórtico de entrada (NE) -> para-raios -> seccionadora de linha -> disjuntor -> seccionadora -> barra -> trafos
    bm = bmesh.new()
    pb = Vector((x1 - 4, y1 - 9, zp)); portico(bm, pb, 12.0, 11.5)
    # cadeias de ancoragem no pórtico (horizontais, vindas da linha) + descidas
    for dy in (-3.0, 0.0, 3.0):
        topo = pb + Vector((0, dy, 11.5 - 0.35))
        isolador_cadeia(bm, topo, 10, Vector((1, 0, 0)), 2, 0)
    eqs = {}
    xs = {"pr": x1 - 8.0, "sl": x1 - 12.0, "dj": x1 - 17.0, "sb": x1 - 22.0}
    for dy in (-3.0, 0.0, 3.0):
        y = pb.y + dy
        s = suporte(bm, Vector((xs["pr"], y, zp)), 3.0, 0); bucha(bm, s, 1.7, 0.1, 11, 5, 0)                        # para-raios de linha
        eqs.setdefault("sl", []).append(seccionadora(bm, Vector((xs["sl"], y, zp)), Vector((1, 0, 0))))
        eqs.setdefault("dj", []).append(disjuntor(bm, Vector((xs["dj"], y, zp))))
        s = suporte(bm, Vector((xs["dj"] + 2.2, y, zp)), 2.6, 0); bucha(bm, s, 1.3, 0.12, 8, 2, 0)                  # TC
        eqs.setdefault("sb", []).append(seccionadora(bm, Vector((xs["sb"], y, zp)), Vector((1, 0, 0))))
    # barramento rígido (tubo de alumínio Ø 100 mm) em pórtico baixo de 7 m, de onde descem as conexões para os 2 trafos
    zb = zp + 7.0
    for k, dy in enumerate((-3.0, 0.0, 3.0)):
        y = pb.y + dy
        tubo(bm, [Vector((xs["sb"] - 1.5, y, zb)), Vector((SE.x - 3.0, y - 6.0, zb))], 0.05, 6, 16, tampa=True)
    for xb in (xs["sb"] - 1.5, SE.x - 3.0):
        for yb in (pb.y - 5.0, pb.y - 11.0):
            s = suporte(bm, Vector((xb, yb, zp)), 6.4, 0)
    # cabos flexíveis (CAA) entre equipamentos e para as buchas AT dos trafos
    for k, dy in enumerate((-3.0, 0.0, 3.0)):
        y = pb.y + dy; ch = pb + Vector((0.2 + 1.6, dy, 11.5 - 0.35))
        pontos = [ch, Vector((xs["pr"], y, zp + 4.8)), eqs["sl"][k][0], eqs["sl"][k][1], eqs["dj"][k], eqs["sb"][k][0], eqs["sb"][k][1], Vector((xs["sb"] - 1.5, y, zb))]
        for a, b in zip(pontos[:-1], pontos[1:]):
            if (a - b).length > 0.3: tubo(bm, catenaria(a, b, 0.04 * (a - b).length, 10), 0.012, 6, 8)
        for at, bt in tfs:
            alvo = at[k]; ori = Vector((SE.x - 3.0, y - 6.0, zb)).lerp(Vector((xs["sb"] - 1.5, y, zb)), 0.3)
            tubo(bm, catenaria(ori, alvo, 0.05 * (ori - alvo).length, 12), 0.012, 6, 8)
    malha_obj("SE_Setor_138kV", bm, [M_ACO, M_CONC, M_PORC, M_VIDRO, M_AMARELO, M_POLIM, M_CABO], c, liso=False)
    # 6) setor 13,8 kV: cabos isolados das buchas BT descem em eletroduto até a canaleta -> casa de comando -> 4 saídas subterrâneas (sul)
    bm = bmesh.new()
    xc = x0 + 16.5
    caixa_bev(bm, (((SE.x + 2) + xc) / 2, SE.y - 3.0, zp + 0.05), ((SE.x + 2) - xc, 0.8, 0.15), 0, 0.01, 1)   # tampa da canaleta de cabos
    for at, bt in tfs:
        for p in bt:
            tubo(bm, [p, p + Vector((0.6, 0, 0.2)), Vector((p.x + 1.0, p.y, zp + 0.2))], 0.025, 1, 10)
    for k in range(4):                                                         # saídas dos alimentadores: eletrodutos para o sul
        xk = SE.x - 20 + 12 * k
        caixa_bev(bm, (xk, y0 + 1.0, zp + 0.05), (0.8, 0.8, 0.1), 0, 0.01, 1)
    malha_obj("SE_Setor_13kV", bm, [M_CONC, mat_cor("SE_Cabo_Isolado", (0.05, 0.05, 0.05), 0.6)], c)
    # 7) iluminação do pátio (4 postes de 9 m com refletor LED) + placa de identificação na entrada
    bm = bmesh.new()
    for (px, py) in ((x0 + 2, y1 - 2), (x1 - 2, y0 + 2), (x0 + 2, y0 + 12), (x1 - 2, y1 - 20)):
        tubo(bm, [Vector((px, py, zp)), Vector((px, py, zp + 9))], 0.08, 0, 16, tampa=True)
        caixa_bev(bm, (px, py, zp + 9.1), (0.5, 0.25, 0.35), 1, 0.03, 2)
    caixa_bev(bm, (gx - 5, y0 - 0.6, zp + 1.6), (2.4, 0.08, 1.2), 2, 0.01, 1)
    malha_obj("SE_Iluminacao_Placas", bm, [M_ACO, mat_cor("EN_Luminaria_Corpo", (0.30, 0.32, 0.34), 0.45, 0.6), M_VERDE], c)
    print("subestação montada em", [round(v, 1) for v in SE], "cota", zp)


for e in ETAPAS:
    globals()["etapa_" + e]()
    print("etapa", e, "ok")
