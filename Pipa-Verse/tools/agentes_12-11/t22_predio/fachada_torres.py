# t22 (12/11/2026) — Eduardo: "Esse prédio ta todo bugado." (torre bege do Centro, faixas cinza lisas no lugar das janelas)
# Causa: as torres de estilo "bege_bandas"/"vidro_cinza" (tools/centro/gerar_centro_blender.py, torre()) têm as janelas como UMA faixa
# de vidro plana colada na parede (quad a 2 cm), sem esquadria, sem peitoril, sem profundidade. No Unity essa malha é a
# Janelas_elev do Torre_Tn.fbx (elevadores 09/10), que também desfez a fachada de 07/10.
# Este script (Blender, via MCP) faz a FACHADA REAL dessas torres, em arquivo de aprovação separado:
#   - importa o Torre_Tn.fbx exato que está no Unity (tools/elevador/unity), só para referência/encaixe;
#   - Janelas_elev: mantém as pilastras (já cortadas na entrada do elevador) e APAGA as faixas de vidro planas;
#   - Fachada_Tn: vigas/peitoris salientes 0,25 m entre os andares (vidro recuado), pingadeira de granito, esquadria de alumínio
#     de correr (2 folhas por módulo de ~1,5 m, folhas em trilhos diferentes, bandeira fixa em cima), vidro semitransparente,
#     fundo de ambiente (sala escura / persiana / cortina) atrás do vidro, algumas folhas abertas, splits de ar-condicionado;
#   - Fachada_Tn_LOD1: a mesma volumetria sem esquadria (para longe).
# Nada é colocado dentro do corpo nem flutuando: tudo apoiado na face do Corpo (out >= 0).
import bpy, bmesh, random, math
from mathutils import Vector
from mathutils.bvhtree import BVHTree

ORIG = r"D:\Pipa Verse\Pipa-Verse\tools\elevador\unity"
H_TERREO, HP_ANDAR, JAN_Z, JAN_H = 4.2, 3.3, 0.9, 1.7
TORRES = {  # nome: (andares, estilo) — de tools/centro/planta_centro.py
    "T1": (28, "bege"), "T4": (20, "bege"), "T6": (24, "bege"), "T10": (20, "bege"), "T11": (16, "bege"),
    "T2": (15, "cinza"), "T7": (15, "cinza"),
}
D = 0.25          # saliência da viga/peitoril sobre a face do Corpo (o vidro fica recuado)
MOD = 1.5         # largura alvo do módulo da esquadria
OUT_FUNDO, OUT_VIDRO_A, OUT_VIDRO_B = 0.02, 0.07, 0.10
EQ = 0.05         # perfil de alumínio


def mat(nome, cor, rug=0.5, metal=0.0, alfa=1.0, emis=None):
    m = bpy.data.materials.get(nome)
    if m: return m
    m = bpy.data.materials.new(nome); m.use_nodes = True
    b = m.node_tree.nodes.get("Principled BSDF")
    b.inputs["Base Color"].default_value = (*cor, 1); b.inputs["Roughness"].default_value = rug; b.inputs["Metallic"].default_value = metal
    if alfa < 1:
        b.inputs["Alpha"].default_value = alfa
        try: m.surface_render_method = 'BLENDED'
        except Exception: m.blend_method = 'BLEND'
    m.diffuse_color = (*cor, alfa)
    return m


def materiais(estilo):
    parede = None
    for nm in (("Parede_torre_bege",) if estilo == "bege" else ("Parede_torre_cinza",)):
        parede = next((m for m in bpy.data.materials if m.name.startswith(nm)), None)
    if parede is None: parede = mat("Parede_torre_" + estilo, (0.78, 0.70, 0.55) if estilo == "bege" else (0.55, 0.56, 0.57), 0.85)
    esq = next((m for m in bpy.data.materials if m.name.startswith("Esquadria")), None) or mat("Esquadria", (0.62, 0.64, 0.66), 0.35, 0.8)
    return dict(
        parede=parede, esq=esq,
        vidro=mat("Vidro_fachada", (0.16, 0.24, 0.26), 0.04, 0.0, 0.38),
        escuro=mat("Fundo_sala_escura", (0.035, 0.035, 0.04), 0.9),
        persiana=mat("Fundo_persiana", (0.72, 0.69, 0.62), 0.7),
        cortina=mat("Fundo_cortina", (0.55, 0.47, 0.38), 0.95),
        granito=mat("Peitoril_granito", (0.30, 0.29, 0.28), 0.35),
        ar=mat("Ar_condicionado", (0.86, 0.86, 0.84), 0.45),
        grade=mat("Ar_condicionado_grade", (0.10, 0.10, 0.11), 0.6, 0.3),
    )


def gerar(T):
    andares, estilo = TORRES[T]
    M = materiais(estilo)
    col = bpy.data.collections.get(f"Torre_{T}")
    corpo = next(o for o in col.all_objects if o.name.startswith("Corpo_elev"))
    jan = next(o for o in col.all_objects if o.name.startswith("Janelas_elev"))
    # caixa do corpo (o corpo é uma caixa reta + platibanda; usar a malha no meio da altura)
    vs = [corpo.matrix_world @ v.co for v in corpo.data.vertices]
    z0 = min(v.z for v in vs)
    X0, X1 = min(v.x for v in vs), max(v.x for v in vs); Y0, Y1 = min(v.y for v in vs), max(v.y for v in vs)
    H = H_TERREO + HP_ANDAR * (andares - 1)
    # obstáculos: recepção/portal/letreiro do elevador e marquise (nada da fachada nova pode entrar neles)
    obst = []
    dg = bpy.context.evaluated_depsgraph_get()
    for o in col.all_objects:
        if o.type != 'MESH' or o in (corpo, jan) or o.name.startswith(("Fachada_",)): continue
        if not any(k in o.name for k in ("Recepcao", "Marquise")): continue
        bm = bmesh.new(); bm.from_object(o, dg); bm.transform(o.matrix_world); obst.append(BVHTree.FromBMesh(bm)); bm.free()

    def livre(c, raio):
        return all(t.find_nearest(c, raio)[0] is None for t in obst)

    # 1) faixas planas de vidro da Janelas_elev: apagar (fica pilastra/peças com profundidade)
    bm = bmesh.new(); bm.from_mesh(jan.data)
    vid = [i for i, s in enumerate(jan.material_slots) if s.material and s.material.name.lower().startswith("vidro")]
    apagar = [f for f in bm.faces if f.material_index in vid]
    nfaixas = len(apagar)
    bmesh.ops.delete(bm, geom=apagar, context='FACES')
    loose = [v for v in bm.verts if not v.link_faces]; bmesh.ops.delete(bm, geom=loose, context='VERTS')
    bm.to_mesh(jan.data); bm.free(); jan.data.update()
    # pilastras (para os vãos): caixas finas salientes 0,3 m na Janelas_elev, por face
    jv = [jan.matrix_world @ v.co for v in jan.data.vertices]

    rnd = random.Random(sum(ord(c) * 31 ** i for i, c in enumerate(T)))
    lista = [M["parede"], M["esq"], M["vidro"], M["escuro"], M["persiana"], M["cortina"], M["granito"], M["ar"], M["grade"]]
    det = bmesh.new(); lod = bmesh.new(); ix = {id(m): i for i, m in enumerate(lista)}
    stats = dict(modulos=0, abertas=0, ar=0, pulados=0)

    def face_lado(lado):
        # sistema da face: origem no canto, eixo u ao longo da face (da esquerda para a direita olhando de fora), n para fora
        if lado == "S": return Vector((X0, Y0, 0)), Vector((1, 0, 0)), Vector((0, -1, 0)), X1 - X0
        if lado == "N": return Vector((X1, Y1, 0)), Vector((-1, 0, 0)), Vector((0, 1, 0)), X1 - X0
        if lado == "O": return Vector((X0, Y1, 0)), Vector((0, -1, 0)), Vector((-1, 0, 0)), Y1 - Y0
        return Vector((X1, Y0, 0)), Vector((0, 1, 0)), Vector((1, 0, 0)), Y1 - Y0

    for lado in "SNOL":
        O, U, N, L = face_lado(lado)
        P = lambda u, o, z: O + U * u + N * o + Vector((0, 0, z))

        def caixa(b, u0, u1, o0, o1, za, zb, m, fundo=False):
            c = [P(u0, o0, za), P(u1, o0, za), P(u1, o1, za), P(u0, o1, za), P(u0, o0, zb), P(u1, o0, zb), P(u1, o1, zb), P(u0, o1, zb)]
            v = [b.verts.new(p) for p in c]
            fs = [(0, 1, 2, 3)[::-1], (4, 5, 6, 7), (3, 2, 6, 7), (0, 3, 7, 4), (1, 5, 6, 2)]
            if fundo: fs.append((0, 4, 5, 1))
            for f in fs:
                ff = b.faces.new([v[i] for i in f]); ff.material_index = ix[id(m)]

        def plano(b, u0, u1, o, za, zb, m):
            ff = b.faces.new([b.verts.new(P(u0, o, za)), b.verts.new(P(u1, o, za)), b.verts.new(P(u1, o, zb)), b.verts.new(P(u0, o, zb))])
            ff.material_index = ix[id(m)]

        # pilastras desta face = blocos da Janelas_elev a 0,3 m fora da face
        us = sorted({round((v - O).dot(U), 2) for v in jv if abs((v - O).dot(N) - 0.3) < 0.02 and -0.01 < (v - O).dot(U) < L + 0.01})
        pil = []
        for u in us:
            if pil and u - pil[-1][1] < 0.55: pil[-1][1] = u
            else: pil.append([u, u])
        pil = [(a, b) for a, b in pil if 0.3 < b - a < 0.8]
        # vãos entre as pilastras (margem de 0,5 nos cantos como era)
        cortes = [0.5] + [x for a, b in pil for x in (a, b)] + [L - 0.5]
        vaos = [(cortes[i], cortes[i + 1]) for i in range(0, len(cortes) - 1, 2) if cortes[i + 1] - cortes[i] > 0.6]

        ext = D if lado in "SN" else 0.0      # faces S/N cobrem a quina das vigas de O/L
        zrows = [z0 + H_TERREO + HP_ANDAR * (a - 1) + JAN_Z for a in range(1, andares)]
        # vigas/peitoris (contínuos na face toda): marquise -> 1ª janela, entre janelas, última janela -> topo
        faixas = [(z0 + H_TERREO, zrows[0])] + [(zrows[i] + JAN_H, zrows[i + 1]) for i in range(len(zrows) - 1)] + [(zrows[-1] + JAN_H, z0 + H)]
        for za, zb in faixas:
            for b in (det, lod): caixa(b, -ext, L + ext, 0, D, za, zb, M["parede"], fundo=True)
        for zr in zrows:
            for (va, vb) in vaos:
                W = vb - va; n = max(1, round(W / MOD)); mw = W / n
                # LOD1: fundo + vidro únicos no vão
                plano(lod, va, vb, OUT_FUNDO, zr, zr + JAN_H, M["escuro"]); plano(lod, va, vb, OUT_VIDRO_A, zr, zr + JAN_H, M["vidro"])
                # peitoril de granito (pingadeira) sobre a viga, 4 cm além dela, só no vão (não entra na pilastra)
                caixa(det, va, vb, 0, D + 0.04, zr - 0.02, zr + 0.015, M["granito"], fundo=True)
                # contramarco: travessas de cima e de baixo e montantes laterais (perfil EQ, de OUT_FUNDO a D-0.10)
                o0, o1 = OUT_FUNDO, OUT_VIDRO_B + 0.03
                caixa(det, va, vb, o0, o1, zr + 0.015, zr + 0.015 + EQ, M["esq"])
                caixa(det, va, vb, o0, o1, zr + JAN_H - EQ, zr + JAN_H, M["esq"])
                zt = zr + 1.18                        # travessa da bandeira fixa
                caixa(det, va, vb, o0, o1, zt, zt + 0.04, M["esq"])
                for k in range(n + 1):
                    u = va + mw * k
                    a_, b_ = (u, u + EQ) if k == 0 else ((u - EQ, u) if k == n else (u - EQ / 2, u + EQ / 2))
                    caixa(det, a_, b_, o0, o1, zr + 0.015 + EQ, zr + JAN_H - EQ, M["esq"])
                for k in range(n):
                    ua, ub = va + mw * k + EQ / 2, va + mw * (k + 1) - EQ / 2
                    c = P((ua + ub) / 2, D + 0.4, zr + JAN_H / 2)
                    if not livre(c, 0.9): stats["pulados"] += 1; continue
                    stats["modulos"] += 1
                    r = rnd.random()
                    fundo = M["escuro"] if r < 0.58 else (M["persiana"] if r < 0.85 else M["cortina"])
                    plano(det, ua, ub, OUT_FUNDO, zr + 0.015 + EQ, zr + JAN_H - EQ, fundo)
                    # bandeira fixa
                    plano(det, ua, ub, OUT_VIDRO_B, zt + 0.04, zr + JAN_H - EQ, M["vidro"])
                    # 2 folhas de correr em trilhos diferentes; às vezes uma aberta (desliza por cima da outra)
                    meio = (ua + ub) / 2; aberta = rnd.random() < 0.14
                    desl = (meio - ua) * 0.75 if aberta else 0.0
                    stats["abertas"] += aberta
                    zb0, zb1 = zr + 0.015 + EQ, zt
                    fa = (ua, meio + 0.02); fb = (meio - 0.02 - desl, ub - desl)
                    plano(det, fa[0], fa[1], OUT_VIDRO_A, zb0, zb1, M["vidro"])
                    plano(det, fb[0], fb[1], OUT_VIDRO_B, zb0, zb1, M["vidro"])
                    caixa(det, fa[1] - 0.035, fa[1], OUT_VIDRO_A - 0.012, OUT_VIDRO_A + 0.012, zb0, zb1, M["esq"])    # montante de encontro
                    caixa(det, fb[0], fb[0] + 0.035, OUT_VIDRO_B - 0.012, OUT_VIDRO_B + 0.012, zb0, zb1, M["esq"])
                    # split de ar-condicionado na viga, embaixo da janela (sala escura ou persiana), ~7%
                    if zr > z0 + H_TERREO + 2 and rnd.random() < 0.07 and ub - ua > 1.0:
                        cu = (ua + ub) / 2 + rnd.uniform(-0.15, 0.15)
                        za, zb = zr - 0.80, zr - 0.25
                        if livre(P(cu, D + 0.2, (za + zb) / 2), 0.5):
                            caixa(det, cu - 0.40, cu + 0.40, D, D + 0.30, za, zb, M["ar"], fundo=False)
                            plano(det, cu - 0.30, cu + 0.18, D + 0.302, za + 0.07, zb - 0.07, M["grade"])
                            caixa(det, cu - 0.35, cu - 0.31, 0.0 + D, D + 0.30, za - 0.04, za, M["esq"])        # mão-francesa
                            caixa(det, cu + 0.31, cu + 0.35, 0.0 + D, D + 0.30, za - 0.04, za, M["esq"])
                            stats["ar"] += 1

    objs = []
    for nome, b in ((f"Fachada_{T}", det), (f"Fachada_{T}_LOD1", lod)):
        bmesh.ops.remove_doubles(b, verts=b.verts, dist=0.0005)
        me = bpy.data.meshes.new(nome); b.to_mesh(me); b.free()
        for m in lista: me.materials.append(m)
        o = bpy.data.objects.new(nome, me); col.objects.link(o)
        # UV em metros (projeção de caixa, 3 m por repetição — igual ao gerador do Centro)
        uv = me.uv_layers.new(name="UVMap")
        for p in me.polygons:
            nrm = p.normal
            for li in p.loop_indices:
                co = me.vertices[me.loops[li].vertex_index].co
                if abs(nrm.z) > 0.7: q = (co.x, co.y)
                elif abs(nrm.x) > abs(nrm.y): q = (co.y, co.z)
                else: q = (co.x, co.z)
                uv.data[li].uv = (q[0] / 3.0, q[1] / 3.0)
        objs.append(o)
    if len(objs) > 1: objs[1].hide_set(True)
    stats.update(T=T, faixas_planas_apagadas=nfaixas, tri=sum(len(p.vertices) - 2 for p in objs[0].data.polygons),
                 tri_lod1=sum(len(p.vertices) - 2 for p in objs[1].data.polygons), caixa=[round(X0, 2), round(X1, 2), round(Y0, 2), round(Y1, 2), round(z0, 2), round(z0 + H, 2)])
    return stats


def importar(T):
    if bpy.data.collections.get(f"Torre_{T}"): return
    antes = set(bpy.data.objects)
    bpy.ops.import_scene.fbx(filepath=fr"{ORIG}\Torre_{T}.fbx")
    novos = [o for o in bpy.data.objects if o not in antes]
    col = bpy.data.collections.new(f"Torre_{T}"); bpy.context.scene.collection.children.link(col)
    for o in novos:
        for c in list(o.users_collection): c.objects.unlink(o)
        col.objects.link(o)


def refazer(T):
    col = bpy.data.collections.get(f"Torre_{T}")
    if col:
        for o in list(col.all_objects): bpy.data.objects.remove(o)
        bpy.data.collections.remove(col)
    importar(T)
    return gerar(T)
