# Tecidos e texturas realistas dos quartos do Prólogo (pedido do Eduardo, 15/10/2026: "tecido com aspecto de tecido, lençol
# bagunçado e travesseiro amarrotado"). Rodar DEPOIS de gerar_quartos.py, pela fila do Blender do Prólogo.
#  - texturas PBR do Poly Haven (CC0) em Texturas gratuitas/polyhaven: cor × AO, normal, rugosidade
#  - lençol, edredom, travesseiros e roupas por SIMULAÇÃO DE PANO (Cloth): caem sobre o colchão e enrugam de verdade;
#    o resultado é aplicado na malha (o Unity recebe a forma final, sem simulação)
import bpy, bmesh, math, os, random
from mathutils import Vector, Matrix

PH = r"D:\Pipa Verse\Pipa-Verse\Texturas gratuitas\polyhaven"
SAIDA = r"D:\Pipa Verse\Pipa-Verse\cenarios\prologo\Prologo_Quartos.blend"
random.seed(7)
cena = bpy.context.scene


# ------------------------------------------------------------------ materiais PBR
def mat_ph(nome, tex, escala=1.0, tinta=None, normal=1.0, brilho_tecido=0.0):
    m = bpy.data.materials.get(nome)
    if m:
        bpy.data.materials.remove(m)
    m = bpy.data.materials.new(nome)
    m.use_nodes = True
    nt = m.node_tree
    b = nt.nodes.get("Principled BSDF")
    coord = nt.nodes.new("ShaderNodeTexCoord")
    mp = nt.nodes.new("ShaderNodeMapping")
    mp.inputs["Scale"].default_value = (escala, escala, escala)
    nt.links.new(coord.outputs["UV"], mp.inputs["Vector"])

    def img(n, cor):
        p = os.path.join(PH, tex, n + ".jpg")
        if not os.path.exists(p):
            return None
        t = nt.nodes.new("ShaderNodeTexImage")
        t.image = bpy.data.images.load(p, check_existing=True)
        if not cor:
            t.image.colorspace_settings.name = "Non-Color"
        nt.links.new(mp.outputs["Vector"], t.inputs["Vector"])
        return t

    cor, ao = img("cor", True), img("ao", False)
    saida = cor.outputs["Color"]
    if ao:
        mx = nt.nodes.new("ShaderNodeMix"); mx.data_type = "RGBA"; mx.blend_type = "MULTIPLY"; mx.inputs["Factor"].default_value = 0.8
        nt.links.new(saida, mx.inputs[6]); nt.links.new(ao.outputs["Color"], mx.inputs[7]); saida = mx.outputs[2]
    if tinta:
        mx = nt.nodes.new("ShaderNodeMix"); mx.data_type = "RGBA"; mx.blend_type = "MULTIPLY"; mx.inputs["Factor"].default_value = 1.0
        nt.links.new(saida, mx.inputs[6]); mx.inputs[7].default_value = (*tinta, 1); saida = mx.outputs[2]
    nt.links.new(saida, b.inputs["Base Color"])
    r = img("rugosidade", False)
    if r:
        nt.links.new(r.outputs["Color"], b.inputs["Roughness"])
    n = img("normal", False)
    if n:
        nm = nt.nodes.new("ShaderNodeNormalMap"); nm.inputs["Strength"].default_value = normal
        nt.links.new(n.outputs["Color"], nm.inputs["Color"]); nt.links.new(nm.outputs["Normal"], b.inputs["Normal"])
    if brilho_tecido > 0:
        b.inputs["Sheen Weight"].default_value = brilho_tecido
        b.inputs["Sheen Roughness"].default_value = 0.6
    return m


def obj(nome):
    return bpy.data.objects.get(nome)


def objs_da(colecao, prefixo):
    return [o for o in bpy.data.collections[colecao].all_objects if o.name.startswith(prefixo)]


def pintar(colecao, prefixos, m):
    for p in prefixos:
        for o in objs_da(colecao, p):
            if o.type == "MESH":
                o.data.materials.clear(); o.data.materials.append(m)


# ------------------------------------------------------------------ paredes, pisos e madeira (realistas)
C, A = "Quarto_Crianca", "Quarto_Adulto"
pintar(C, ["Parede_"], mat_ph("PH_Parede_Amarela", "painted_plaster_wall", 0.5, tinta=(1.0, 0.84, 0.48), normal=0.7))
pintar(C, ["Piso"], mat_ph("PH_Piso_Vermelhao", "smooth_concrete_floor", 0.5, tinta=(0.62, 0.11, 0.07), normal=0.35))
pintar(C, ["Cama_Estrado", "Cama_Cabeceira", "Mesa_", "Banquinho", "Prateleira", "Espelho_Moldura", "GuardaRoupa_Divisao"],
       mat_ph("PH_Madeira_Gasta", "wood_table_worn", 1.0))
for o in objs_da(C, "GuardaRoupa"):
    if o.name == "GuardaRoupa":
        o.data.materials.clear(); o.data.materials.append(mat_ph("PH_Madeira_Escura", "dark_wood", 1.0))
pintar(A, ["Parede_"], mat_ph("PH_Parede_Cinza", "painted_plaster_wall", 0.5, tinta=(0.80, 0.82, 0.86), normal=0.7))
pintar(A, ["Armario"], mat_ph("PH_Armario_Carvalho", "oak_veneer_01", 1.0, tinta=(0.95, 0.80, 0.62)))   # madeira, nunca a textura da parede
pintar(A, ["Piso"], mat_ph("PH_Laminado", "laminate_floor_02", 0.45))
pintar(A, ["Escrivaninha"], mat_ph("PH_Carvalho_Preto", "black_oak_veneer", 1.0))
for o in objs_da(A, "Escrivaninha_Pe"):
    o.data.materials.clear(); o.data.materials.append(bpy.data.materials["Plastico_Preto"])

m_colchao = mat_ph("PH_Colchao_Algodao", "cotton_jersey", 3.0, tinta=(1.0, 1.0, 1.0), brilho_tecido=0.3)
pintar(C, ["Cama_Colchao"], m_colchao)
pintar(A, ["Cama_Colchao"], m_colchao)

# ------------------------------------------------------------------ tecidos antigos (caixas) saem
for n in ("Cama_Lencol", "Cama_Travesseiro", "Cama_Edredom", "Cama_Travesseiro0", "Cama_Travesseiro1"):
    for colec in (C, A):
        for o in list(bpy.data.collections[colec].objects):
            if o.name == n or o.name.startswith(n + "."):
                bpy.data.objects.remove(o, do_unlink=True)
for o in list(bpy.data.objects):
    if o.name.startswith(("Roupa_", "Lencol_", "Edredom_", "Travesseiro_")):
        bpy.data.objects.remove(o, do_unlink=True)


# ------------------------------------------------------------------ malhas de pano (colado no fim de tecidos.py)
# LEI do Eduardo (15/10/2026): nenhum tecido dentro de outro nem com aspecto de rasgado.
#  - assentar(): depois da simulação, empurra para fora todo ponto que entrou em colchão/lençol/travesseiro/outra peça
#  - roupas com contorno liso (borda encaixada no desenho da peça, não o degrau da grade)
#  - conferir(): mede ponto a ponto quantos pontos ficaram dentro de outro objeto, esticões (>35 % = parece rasgo) e
#    furos (bordas soltas além do contorno). Tudo tem que dar zero; senão o gerador avisa e NÃO salva.
from mathutils.bvhtree import BVHTree


def chaikin(pts, n=2):
    for _ in range(n):
        novo = []
        for i in range(len(pts)):
            a, b = pts[i], pts[(i + 1) % len(pts)]
            novo += [(0.75 * a[0] + 0.25 * b[0], 0.75 * a[1] + 0.25 * b[1]), (0.25 * a[0] + 0.75 * b[0], 0.25 * a[1] + 0.75 * b[1])]
        pts = novo
    return pts


def espelhar(meio):
    """meio = metade direita de cima para baixo começando no eixo; devolve o contorno fechado."""
    esq = [(-x, y) for (x, y) in reversed(meio) if x > 1e-6]
    return meio + esq


CONT_CAMISETA = chaikin(espelhar([(0.0, 0.40), (0.10, 0.48), (0.22, 0.47), (0.50, 0.30), (0.43, 0.08), (0.30, 0.19), (0.31, -0.50), (0.0, -0.50)]), 1)
CONT_BERMUDA = chaikin(espelhar([(0.0, 0.50), (0.40, 0.50), (0.46, 0.30), (0.50, -0.50), (0.08, -0.50), (0.0, 0.16)]), 1)


def dentro_poligono(x, y, pol):
    d = False
    j = len(pol) - 1
    for i in range(len(pol)):
        xi, yi = pol[i]; xj, yj = pol[j]
        if (yi > y) != (yj > y) and x < (xj - xi) * (y - yi) / (yj - yi + 1e-12) + xi:
            d = not d
        j = i
    return d


def mais_perto_no_contorno(x, y, pol):
    melhor, md = None, 1e9
    for i in range(len(pol)):
        ax, ay = pol[i]; bx, by = pol[(i + 1) % len(pol)]
        dx, dy = bx - ax, by - ay
        t = max(0.0, min(1.0, ((x - ax) * dx + (y - ay) * dy) / (dx * dx + dy * dy + 1e-12)))
        px, py = ax + t * dx, ay + t * dy
        d = (px - x) ** 2 + (py - y) ** 2
        if d < md:
            md, melhor = d, (px, py)
    return melhor


def grade(nome, colec, larg, comp, nx, ny, pos, contorno=None):
    """Grade plana larg×comp; com contorno, recorta a peça e ENCAIXA a borda no desenho (bainha lisa, sem degraus)."""
    bm = bmesh.new()
    bmesh.ops.create_grid(bm, x_segments=nx, y_segments=ny, size=0.5)
    for v in bm.verts:
        v.co.x *= larg; v.co.y *= comp
    if contorno:
        fora = [f for f in bm.faces if not dentro_poligono(f.calc_center_median().x / larg, f.calc_center_median().y / comp, contorno)]
        bmesh.ops.delete(bm, geom=fora, context="FACES")
        bmesh.ops.delete(bm, geom=[v for v in bm.verts if not v.link_faces], context="VERTS")
        # só uma peça (sem ilhas soltas)
        bm.verts.ensure_lookup_table()
        visto, pilha = set(), [bm.verts[0]]
        while pilha:
            v = pilha.pop()
            if v in visto:
                continue
            visto.add(v)
            for e in v.link_edges:
                pilha.append(e.other_vert(v))
        bmesh.ops.delete(bm, geom=[v for v in bm.verts if v not in visto], context="VERTS")
        # bainha lisa: a borda em degraus é alisada aos poucos ao longo dela mesma (sem triângulos minúsculos,
        # que deixavam a simulação instável e arremessavam a peça)
        borda = [v for v in bm.verts if any(e.is_boundary for e in v.link_edges)]
        for _ in range(8):
            novas = {}
            for v in borda:
                viz = [e.other_vert(v) for e in v.link_edges if e.is_boundary]
                if len(viz) == 2:
                    novas[v] = v.co * 0.5 + (viz[0].co + viz[1].co) * 0.25
            for v, c in novas.items():
                v.co = c
        # o miolo acompanha um pouco (evita triângulo espremido junto da bainha)
        borda_set = set(borda)
        for v in bm.verts:
            if v in borda_set:
                continue
            viz = [e.other_vert(v) for e in v.link_edges]
            if any(w in borda_set for w in viz):
                v.co = v.co * 0.6 + sum((w.co for w in viz), Vector()) / len(viz) * 0.4
    uv = bm.loops.layers.uv.new("UV")
    for f in bm.faces:
        for l in f.loops:
            l[uv].uv = (l.vert.co.x + 0.5, l.vert.co.y + 0.5)
    me = bpy.data.meshes.new(nome)
    bm.to_mesh(me); bm.free()
    o = bpy.data.objects.new(nome, me)
    bpy.data.collections[colec].objects.link(o)
    o.location = pos
    for p in me.polygons:
        p.use_smooth = True
    o["arestas_repouso"] = [(me.vertices[ed.vertices[0]].co - me.vertices[ed.vertices[1]].co).length for ed in me.edges]
    return o


def rugas(o, forte, tamanho, nome="rugas"):
    t = bpy.data.textures.get(f"Ruido_{nome}_{tamanho}") or bpy.data.textures.new(f"Ruido_{nome}_{tamanho}", "CLOUDS")
    t.noise_scale = tamanho; t.noise_depth = 2
    d = o.modifiers.new(nome, "DISPLACE")
    d.texture = t; d.strength = forte; d.mid_level = 0.5; d.direction = "Z"; d.texture_coords = "GLOBAL"
    return d


def pano(o, massa=0.15, tensao=8, flexao=0.05, gravidade=True, auto=True, expandir=0.0):
    c = o.modifiers.new("pano", "CLOTH")
    s = c.settings
    s.quality = 10; s.mass = massa
    s.tension_stiffness = tensao; s.compression_stiffness = tensao; s.shear_stiffness = tensao
    s.bending_stiffness = flexao
    s.air_damping = 4.0
    s.shrink_min = -expandir   # tecido cresce na queda e, sem espaço, franze (rugas de verdade)
    if not gravidade:
        s.effector_weights.gravity = 0.0
    cs = c.collision_settings
    cs.use_collision = True; cs.distance_min = 0.006; cs.collision_quality = 6
    # autocolisão menor que 1/4 da aresta (senão os vizinhos se empurram e a peça explode)
    me = o.data
    aresta = sum((me.vertices[e.vertices[0]].co - me.vertices[e.vertices[1]].co).length for e in me.edges) / max(1, len(me.edges))
    cs.use_self_collision = auto; cs.self_distance_min = min(0.005, aresta * 0.25)
    o["expandir"] = expandir
    return c


def colisor(o, dist=0.006):
    if o is None:
        return
    if not any(m.type == "COLLISION" for m in o.modifiers):
        o.modifiers.new("colisao", "COLLISION")
    o.collision.thickness_outer = dist; o.collision.cloth_friction = 45; o.collision.damping = 0.6


def sem_colisor(o):
    for m in list(o.modifiers):
        if m.type == "COLLISION":
            o.modifiers.remove(m)


def simular(objs, quadros):
    for c in bpy.data.objects:
        for m in c.modifiers:
            if m.type == "CLOTH":
                m.point_cache.frame_start = 1; m.point_cache.frame_end = quadros + 1
    cena.frame_start = 1; cena.frame_end = quadros + 1
    cena.frame_set(1)
    for f in range(1, quadros + 1):
        cena.frame_set(f)
    dg = bpy.context.evaluated_depsgraph_get()
    for o in objs:
        me = bpy.data.meshes.new_from_object(o.evaluated_get(dg))
        velho = o.data
        o.modifiers.clear()
        o.data = me
        bpy.data.meshes.remove(velho)
        for p in me.polygons:
            p.use_smooth = True
    cena.frame_set(1)


def bvh_mundo(o):
    dg = bpy.context.evaluated_depsgraph_get()
    ev = o.evaluated_get(dg)
    me = ev.to_mesh()
    mw = o.matrix_world
    vs = [mw @ v.co for v in me.vertices]
    ps = [list(p.vertices) for p in me.polygons]
    ev.to_mesh_clear()
    return BVHTree.FromPolygons(vs, ps)


def _paridade(bvh, p, d):
    n, o = 0, p.copy()
    for _ in range(60):
        h = bvh.ray_cast(o, d)
        if h[0] is None:
            break
        n += 1
        o = h[0] + d * 1e-5
    return n % 2 == 1


def dentro(bvh, p):
    """Dentro de verdade: maioria de 3 raios (dobras encostadas enganam um raio só) E do lado de dentro da superfície
    mais próxima."""
    votos = sum(_paridade(bvh, p, Vector(d).normalized()) for d in ((0.0123, 0.0217, 1.0), (1.0, 0.031, 0.017), (-0.023, 1.0, -0.041)))
    if votos < 2:
        return False
    loc, nor, _, dist = bvh.find_nearest(p)
    return loc is None or (p - loc).dot(nor) < 0


def assentar(o, colisores, margem, para_cima=()):
    """Empurra para fora (pela normal da superfície mais próxima) todo vértice que entrou ou ficou a menos de `margem`;
    depois suaviza a região mexida (sem pontas esticadas) e repete até nada ficar dentro.
    para_cima: colisores finos/abertos (lençol) cuja normal é tomada sempre para cima (o pano está por cima deles)."""
    alvos = [(bvh_mundo(c), c in para_cima) for c in colisores]
    mw, mi = o.matrix_world, o.matrix_world.inverted()
    me = o.data
    viz = [[] for _ in me.vertices]
    for e in me.edges:
        a0, b0 = e.vertices
        viz[a0].append(b0); viz[b0].append(a0)
    total = 0
    for it in range(12):
        pos = [mw @ v.co for v in me.vertices]
        mexidos = set()
        for i, p in enumerate(pos):
            for bvh, cima in alvos:
                loc, nor, _, d = bvh.find_nearest(p, 0.25)
                if loc is None:
                    continue
                if cima and nor.z < 0:
                    nor = -nor
                s = (p - loc).dot(nor)
                if cima:
                    precisa = d < 0.05 and s < margem          # pano aberto por baixo: vale o lado de cima
                else:
                    dentro_ = dentro(bvh, p)                    # sólido fechado: só o que está dentro de verdade
                    precisa = dentro_ or (d < margem and s < margem)
                    if dentro_ and s > 0:
                        nor, s = (loc - p).normalized() if d > 1e-6 else nor, -d
                if precisa:
                    p = p + nor * (margem - s)
                    mexidos.add(i)
            pos[i] = p
        total += len(mexidos)
        if not mexidos:
            break
        if it < 10:   # suaviza o anel em volta do que foi mexido (a próxima volta reempurra o que precisar)
            regiao = set(mexidos)
            for i in mexidos:
                regiao.update(viz[i])
            for _ in range(2):
                novo = {}
                for i in regiao:
                    if viz[i]:
                        m = sum((pos[j] for j in viz[i]), Vector()) / len(viz[i])
                        novo[i] = pos[i] * 0.5 + m * 0.5
                for i, c in novo.items():
                    pos[i] = c
        for i, v in enumerate(me.vertices):
            v.co = mi @ pos[i]
    me.update()
    return total


def cabe_no_quarto(o, xmax, folga=0.02):
    """Pano nasce SEMPRE dentro do quarto: se a ponta passaria da parede (x = xmax), recua o pano inteiro."""
    bpy.context.view_layer.update()
    mx = max((o.matrix_world @ v.co).x for v in o.data.vertices)
    if mx > xmax - folga:
        o.location.x -= mx - (xmax - folga)
    bpy.context.view_layer.update()
    return max((o.matrix_world @ v.co).x for v in o.data.vertices)


def dobrar_para_tras(o, y0, r):
    """Edredom puxado para trás: a parte de cima (y > y0) dá a volta num rolo de raio r e deita por cima, ao contrário."""
    for v in o.data.vertices:
        d = v.co.y - y0
        if d <= 0:
            continue
        if d <= math.pi * r:
            a = d / r
            v.co.y, v.co.z = y0 + r * math.sin(a), v.co.z + r * (1 - math.cos(a))
        else:
            v.co.y, v.co.z = y0 - (d - math.pi * r), v.co.z + 2 * r
    o.data.update()


def espessura(o, e):
    s = o.modifiers.new("espessura", "SOLIDIFY"); s.thickness = e; s.offset = 0.0; s.use_rim = True


def sub(o, n=1):
    s = o.modifiers.new("suave", "SUBSURF"); s.levels = n; s.render_levels = n


def altura_embaixo(bvhs, x, y, z0=3.0):
    melhor = None
    for b in bvhs:
        h = b.ray_cast(Vector((x, y, z0)), Vector((0, 0, -1)))
        if h[0] is not None and (melhor is None or h[0].z > melhor):
            melhor = h[0].z
    return melhor


def travesseiro(nome, colec, L, W, H, pos_xy, rot, m, base, amassado=1.0, semente=0.0, inclina=0.0):
    """Travesseiro esculpido: estufado no meio, costura fina nas bordas, cantos franzidos, vinco da cabeça e rugas
    radiais saindo da costura. Assenta sobre `base` (lençol/colchão) sem entrar neles."""
    bm = bmesh.new()
    bmesh.ops.create_cube(bm, size=2.0)
    bmesh.ops.subdivide_edges(bm, edges=bm.edges[:], cuts=22, use_grid_fill=True)
    rnd = random.Random(semente)
    fase = [rnd.uniform(0, 6.28) for _ in range(3)]
    for v in bm.verts:
        u, w_, z = v.co.x, v.co.y, v.co.z
        t = max(0.0, (1 - abs(u) ** 4) * (1 - abs(w_) ** 4)) ** 0.55
        x = u * L / 2 * (1 - 0.07 * abs(w_) ** 6)
        y = w_ * W / 2 * (1 - 0.07 * abs(u) ** 6)
        zz = z * H / 2 * max(t, 0.05)
        ang = math.atan2(w_, u)
        borda = (1 - t) ** 1.5
        zz += math.copysign(1, z) * amassado * borda * (0.006 * math.sin(ang * 23 + fase[0]) + 0.004 * math.sin(ang * 41 + fase[1]))
        if z > 0:   # vinco onde a cabeça ficou
            zz -= amassado * 0.04 * H / 0.3 * math.exp(-((u - 0.12) ** 2 / 0.22 + (w_ + 0.05) ** 2 / 0.30))
            zz += amassado * 0.004 * math.sin(u * 9 + fase[2]) * math.sin(w_ * 7) * t
        v.co = Vector((x, y, zz))
    me = bpy.data.meshes.new(nome); bm.to_mesh(me); bm.free()
    o = bpy.data.objects.new(nome, me)
    bpy.data.collections[colec].objects.link(o)
    o.rotation_euler = (math.radians(inclina), 0, math.radians(rot))
    uvl = me.uv_layers.new(name="UV")
    for l in me.loops:
        co = me.vertices[l.vertex_index].co
        uvl.data[l.index].uv = (co.x * 1.6 + 0.5, co.y * 1.6 + (0.5 if co.z > 0 else 0.0))
    for p in me.polygons:
        p.use_smooth = True
    me.materials.append(m)
    # assenta: desce até o ponto mais baixo encostar no que está embaixo (+ folga)
    bvhs = [bvh_mundo(b) for b in base]
    o.location = (pos_xy[0], pos_xy[1], 2.0)
    bpy.context.view_layer.update()
    mw = o.matrix_world
    folga = 1e9
    for v in me.vertices:
        p = mw @ v.co
        s = altura_embaixo(bvhs, p.x, p.y)
        if s is not None:
            folga = min(folga, p.z - s)
    o.location.z -= folga - 0.010
    bpy.context.view_layer.update()
    return o


# ------------------------------------------------------------------ conferidor (lei: nada dentro de nada, nada rasgado)
def no_lugar(panos, colchao):
    """Cada tecido tem que estar NA CAMA: centro dentro do colchão (x, y) e acima do tampo (roupa/travesseiro) ou,
    no caso de lençol/edredom, com a maior parte em cima do colchão."""
    bb = [colchao.matrix_world @ Vector(c) for c in colchao.bound_box]
    x0, x1 = min(p.x for p in bb), max(p.x for p in bb); y0, y1 = min(p.y for p in bb), max(p.y for p in bb)
    tampo = max(p.z for p in bb)
    erros, rel = 0, []
    for o in panos:
        vs = [o.matrix_world @ v.co for v in o.data.vertices]
        c = sum(vs, Vector()) / len(vs)
        em_cima = sum(1 for p in vs if x0 <= p.x <= x1 and y0 <= p.y <= y1 and p.z >= tampo - 0.02) / len(vs)
        precisa = 0.55 if o.name.startswith(("Lencol", "Edredom")) else 0.97
        ok = x0 <= c.x <= x1 and y0 <= c.y <= y1 and em_cima >= precisa
        rel.append(f"  LUGAR {'ok ' if ok else 'ERRADO'}: {o.name} {em_cima * 100:.0f}% em cima do colchão (mín {precisa * 100:.0f}%)")
        erros += 0 if ok else 1
    return erros, rel


def conferir(panos, solidos):
    """Conta, em cada par, os vértices (malha final, com espessura e suavização) de um objeto dentro do outro."""
    dg = bpy.context.evaluated_depsgraph_get()
    malhas = {}
    for o in set(panos) | set(solidos):
        ev = o.evaluated_get(dg); me = ev.to_mesh()
        malhas[o] = [o.matrix_world @ v.co for v in me.vertices]
        ev.to_mesh_clear()
    bvhs = {o: bvh_mundo(o) for o in set(panos) | set(solidos)}
    erros = 0
    rel = []
    for a in panos:
        for b in list(panos) + list(solidos):
            if a is b:
                continue
            caixa_b = [min(v.x for v in malhas[b]), max(v.x for v in malhas[b]), min(v.y for v in malhas[b]), max(v.y for v in malhas[b]),
                       min(v.z for v in malhas[b]), max(v.z for v in malhas[b])]
            n = 0
            for p in malhas[a]:
                if caixa_b[0] <= p.x <= caixa_b[1] and caixa_b[2] <= p.y <= caixa_b[3] and caixa_b[4] <= p.z <= caixa_b[5] and dentro(bvhs[b], p):
                    n += 1
            if n:
                rel.append(f"  DENTRO: {a.name} tem {n} pontos dentro de {b.name}")
                erros += n
    for a in panos:
        me = a.data
        if "arestas_repouso" in a:
            rep = list(a["arestas_repouso"])
            fx = 1.0 + float(a.get("expandir", 0.0))   # crescimento proposital do tecido não conta como esticão
            rep = [r * fx for r in rep]
            est = [(me.vertices[e.vertices[0]].co - me.vertices[e.vertices[1]].co).length / max(rep[i], 1e-6)
                   for i, e in enumerate(me.edges) if i < len(rep)]
            dl = [(me.vertices[e.vertices[0]].co - me.vertices[e.vertices[1]].co).length - rep[i] for i, e in enumerate(me.edges) if i < len(rep)]
            ruins = sum(1 for r, d in zip(est, dl) if r > 1.35 and d > 0.004)
            rel.append(f"  {a.name}: esticão máx {max(est):.2f} (arestas >1,35: {ruins})")
            erros += ruins
        cont = {}
        for pol in me.polygons:
            for k in pol.edge_keys:
                cont[k] = cont.get(k, 0) + 1
        bordas = [e for e in me.edges if cont.get(e.key, 0) == 1]
        # furos: componentes de borda além do contorno externo (travesseiro fechado = 0, pano aberto = 1)
        adj = {}
        for e in bordas:
            a0, b0 = e.vertices
            adj.setdefault(a0, []).append(b0); adj.setdefault(b0, []).append(a0)
        visto, laços = set(), 0
        for v0 in adj:
            if v0 in visto:
                continue
            laços += 1
            pilha = [v0]
            while pilha:
                v = pilha.pop()
                if v in visto:
                    continue
                visto.add(v); pilha += adj[v]
        esperado = 0 if a.name.startswith("Travesseiro") else 1
        if laços > esperado:
            rel.append(f"  FURO: {a.name} tem {laços - esperado} buraco(s) na malha")
            erros += laços - esperado
    return erros, rel


# ======================================================================= CRIANÇA: lençol de linho azul, travesseiro, roupas
cx, cy, topo = 2.70, 1.55, 0.48
colchaoC, estrado, cabeceira = obj("Cama_Colchao"), obj("Cama_Estrado"), obj("Cama_Cabeceira")
paredeD, pisoC = obj("Parede_Direita"), obj("Piso")
for o in (colchaoC, estrado, cabeceira, paredeD, pisoC):
    colisor(o)

m_linho = mat_ph("PH_Lencol_Linho_Azul", "rough_linen", 2.5, brilho_tecido=0.5)
lencol = grade("Lencol_Crianca", C, 1.10, 1.80, 50, 76, (cx - 0.07, cy - 0.04, topo + 0.06))
print("lençol criança: borda até x =", round(cabe_no_quarto(lencol, 3.2), 3), "(parede 3,2)")
lencol.data.materials.append(m_linho)
rugas(lencol, 0.06, 0.35, "dobras"); rugas(lencol, 0.018, 0.08, "rugas")
pano(lencol, massa=0.12, tensao=8, flexao=0.02, expandir=0.08)
simular([lencol], 80)
for o in (colchaoC, estrado, cabeceira, paredeD, pisoC):
    sem_colisor(o)
n = assentar(lencol, [colchaoC, estrado, cabeceira, paredeD], 0.006)
print("lençol criança: pontos reassentados", n)

m_fronha = mat_ph("PH_Fronha_Algodao", "cotton_jersey", 3.0, tinta=(0.95, 0.95, 0.97), brilho_tecido=0.5)
tv = travesseiro("Travesseiro_Crianca", C, 0.56, 0.36, 0.17, (cx + 0.02, cy + 0.68), 6, m_fronha, [lencol, colchaoC], 1.7, 3.0)

# roupas de criança, em 3 fileiras separadas (nada por cima de nada): camiseta à esquerda, bermuda à direita
roupas = []
pecas = [((0.82, 0.16, 0.14), "jersey_melange"), ((0.98, 0.78, 0.15), "cotton_jersey"), ((0.22, 0.62, 0.38), "cotton_jersey")]
bermudas = [("denim_fabric_03", None), ("jogging_melange", (0.30, 0.30, 0.33)), ("cotton_jersey", (0.55, 0.42, 0.28))]
for o in (lencol, tv, colchaoC, estrado, pisoC):
    colisor(o, 0.006)
for i in range(3):
    y = cy + 0.28 - i * 0.45
    mc = mat_ph(f"PH_Camiseta_{i + 1}", pecas[i][1], 4.0, tinta=pecas[i][0], brilho_tecido=0.6)
    c = grade(f"Roupa_{i + 1}_Camiseta", C, 0.36, 0.38, 44, 46, (cx - 0.19, y, topo + 0.30), CONT_CAMISETA)
    c.rotation_euler = (math.radians(random.choice((-1, 1)) * random.uniform(35, 50)), math.radians(random.uniform(-20, 20)), math.radians(90 + random.uniform(-7, 7)))
    c.data.materials.append(mc); rugas(c, 0.010, 0.10)
    pano(c, massa=0.05, tensao=15, flexao=0.01, auto=True, expandir=0.06)
    mb = mat_ph(f"PH_Bermuda_{i + 1}", bermudas[i][0], 4.0, tinta=bermudas[i][1], brilho_tecido=0.3)
    b = grade(f"Roupa_{i + 1}_Bermuda", C, 0.28, 0.30, 36, 38, (cx + 0.22, y, topo + 0.28), CONT_BERMUDA)
    b.rotation_euler = (math.radians(random.choice((-1, 1)) * random.uniform(30, 45)), math.radians(random.uniform(-15, 15)), math.radians(90 + random.uniform(-7, 7)))
    b.data.materials.append(mb); rugas(b, 0.008, 0.10)
    pano(b, massa=0.08, tensao=18, flexao=0.02, auto=True, expandir=0.06)
    roupas += [c, b]
simular(roupas, 90)
for o in (lencol, tv, colchaoC, estrado, pisoC):
    sem_colisor(o)
for o in roupas:
    n = assentar(o, [lencol, tv], 0.008, para_cima=(lencol,))
    if n:
        print(o.name, "reassentados", n)
for o in roupas:
    espessura(o, 0.003)
espessura(lencol, 0.003)   # sem suavização nos panos de baixo: ela levantaria vales para dentro de quem está por cima
sub(tv, 1)

# ======================================================================= ADULTO: lençol, edredom amontoado, 2 travesseiros
O = 6.0
bx, by, topoA = O + 2.65, 1.30, 0.53
achar = lambda pre: [o for o in bpy.data.collections[A].objects if o.name.startswith(pre)][0]
colchaoA, baseA, paredeDA, pisoA = achar("Cama_Colchao"), achar("Cama_Base"), achar("Parede_Direita"), achar("Piso")
for o in (colchaoA, baseA, paredeDA, pisoA):
    colisor(o)
m_lencolA = mat_ph("PH_Lencol_Terlenka", "terlenka", 2.5, tinta=(0.92, 0.90, 0.86), brilho_tecido=0.5)
lencolA = grade("Lencol_Adulto", A, 1.70, 2.05, 68, 78, (bx - 0.125, by - 0.02, topoA + 0.10))
print("lençol adulto: borda até x =", round(cabe_no_quarto(lencolA, O + 3.4), 3), "(parede", O + 3.4, ")")
lencolA.data.materials.append(m_lencolA)
rugas(lencolA, 0.06, 0.4, "dobras"); rugas(lencolA, 0.018, 0.08, "rugas")
pano(lencolA, massa=0.12, tensao=8, flexao=0.02, expandir=0.06)
simular([lencolA], 70)
for o in (colchaoA, baseA, paredeDA, pisoA):
    sem_colisor(o)
print("lençol adulto reassentados", assentar(lencolA, [colchaoA, baseA, paredeDA], 0.006))

m_fronhaA = mat_ph("PH_Fronha_Cinza", "cotton_jersey", 3.0, tinta=(0.62, 0.64, 0.68), brilho_tecido=0.5)
tA1 = travesseiro("Travesseiro_Adulto_1", A, 0.60, 0.40, 0.18, (bx - 0.36, by + 0.72), -3, m_fronhaA, [lencolA, colchaoA], 1.6, 5.0)
tA2 = travesseiro("Travesseiro_Adulto_2", A, 0.60, 0.40, 0.18, (bx + 0.33, by + 0.69), 6, m_fronhaA, [lencolA, colchaoA], 1.4, 9.0, inclina=6)
# o segundo travesseiro não pode entrar no primeiro
print("travesseiro 2 reassentados", assentar(tA2, [tA1], 0.004))

m_edredom = mat_ph("PH_Edredom_Moletom", "jogging_melange", 2.0, tinta=(0.55, 0.57, 0.62), brilho_tecido=0.6)
edredom = grade("Edredom_Adulto", A, 1.30, 1.15, 64, 56, (bx - 0.02, by - 0.20, topoA + 0.40))
dobrar_para_tras(edredom, 0.12, 0.035)
edredom.rotation_euler = (0, 0, math.radians(8))
print("edredom: borda até x =", round(cabe_no_quarto(edredom, O + 3.4, 0.05), 3))
edredom.data.materials.append(m_edredom)
rugas(edredom, 0.18, 0.45, "dobras"); rugas(edredom, 0.03, 0.12, "rugas")
pano(edredom, massa=0.4, tensao=15, flexao=0.05, auto=True, expandir=0.10)
edredom.modifiers["pano"].collision_settings.distance_min = 0.016
for o in (lencolA, tA1, tA2, colchaoA, baseA, paredeDA, pisoA):
    colisor(o, 0.02)
simular([edredom], 80)
for o in (lencolA, tA1, tA2, colchaoA, baseA, paredeDA, pisoA):
    sem_colisor(o)
print("edredom reassentados", assentar(edredom, [lencolA, tA1, tA2, colchaoA, baseA, paredeDA], 0.021, para_cima=(lencolA,)))
espessura(edredom, 0.020)
bpy.context.view_layer.update()
print("lençol adulto x edredom (com espessura) reassentados", assentar(lencolA, [edredom], 0.004))
espessura(lencolA, 0.003)
sub(tA1, 1); sub(tA2, 1)

# ------------------------------------------------------------------ conferência final (lei) — só salva se tudo der zero
bpy.context.view_layer.update()
eC, rC = conferir([lencol, tv] + roupas, [colchaoC, estrado, cabeceira, paredeD, pisoC])
eA, rA = conferir([lencolA, tA1, tA2, edredom], [colchaoA, baseA, paredeDA, pisoA])
lC, rlC = no_lugar([lencol, tv] + roupas, colchaoC); eC += lC; rC += rlC
lA, rlA = no_lugar([lencolA, tA1, tA2, edredom], colchaoA); eA += lA; rA += rlA
print("CONFERÊNCIA criança:", eC); print("\n".join(rC))
print("CONFERÊNCIA adulto:", eA); print("\n".join(rA))
if eC + eA == 0:
    bpy.ops.wm.save_as_mainfile(filepath=SAIDA)
    print("APROVADO NO CONFERIDOR — salvo", SAIDA)
else:
    print("REPROVADO NO CONFERIDOR — não salvo")
