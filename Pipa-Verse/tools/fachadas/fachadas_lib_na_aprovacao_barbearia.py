# Biblioteca das placas 3D das lojas (Pipaverso_Guia_3D_Fachadas_Estabelecimentos.html, 07/10).
# Convenção local de cada placa: X = direita, Z = cima, frente da placa = −Y (no Unity vira +Z, para a rua).
# Medidas em metros. Profundidades do guia: moldura 10–18 cm, fundo 6–12 cm, letras 8–15 cm, ícones 5–18 cm.
import bpy, bmesh, math
from mathutils import Vector, Matrix, Euler

FONTES = r"D:\Pipa Verse\Pipa-Verse\tools\fachadas\fontes" + "\\"

def fonte(nome):
    f = bpy.data.fonts.get(nome)
    if f is None:
        f = bpy.data.fonts.load(FONTES + nome + ".ttf"); f.name = nome
    return f

def cor_hex(h):
    h = h.lstrip("#"); c = [int(h[i:i + 2], 16) / 255 for i in (0, 2, 4)]
    return tuple((x / 12.92) if x <= 0.04045 else ((x + 0.055) / 1.055) ** 2.4 for x in c) + (1.0,)

def mat(nome, hexcor, rug=0.75, metal=0.0):
    m = bpy.data.materials.get(nome)
    if m is None:
        m = bpy.data.materials.new(nome); m.use_nodes = True
    b = m.node_tree.nodes.get("Principled BSDF")
    b.inputs["Base Color"].default_value = cor_hex(hexcor); b.inputs["Roughness"].default_value = rug; b.inputs["Metallic"].default_value = metal
    m.diffuse_color = cor_hex(hexcor)
    return m

def colecao(nome, pai=None):
    c = bpy.data.collections.get(nome)
    if c is None:
        c = bpy.data.collections.new(nome); (pai or bpy.context.scene.collection).children.link(c)
    return c

def limpar_colecao(c):
    for o in list(c.all_objects): bpy.data.objects.remove(o, do_unlink=True)
    for f in list(c.children): limpar_colecao(f); bpy.data.collections.remove(f)

def vazio(nome, col, pai=None, loc=(0, 0, 0)):
    o = bpy.data.objects.new(nome, None); col.objects.link(o); o.parent = pai; o.location = loc; o.empty_display_size = 0.2
    return o

def ligar(o, col, pai, m):
    col.objects.link(o); o.parent = pai
    if m is not None:
        o.data.materials.clear(); o.data.materials.append(m)
    return o

def caixa_bevel(nome, col, pai, tam, loc, m, bevel=0.02, seg=2, rot=(0, 0, 0)):
    """Caixa (tam = largura X, profundidade Y, altura Z) com quinas arredondadas."""
    bm = bmesh.new(); bmesh.ops.create_cube(bm, size=1.0)
    for v in bm.verts: v.co = Vector((v.co.x * tam[0], v.co.y * tam[1], v.co.z * tam[2]))
    if bevel > 0:
        bmesh.ops.bevel(bm, geom=bm.edges[:], offset=min(bevel, min(tam) * 0.45), segments=seg, affect='EDGES', profile=0.5)
    me = bpy.data.meshes.new(nome); bm.to_mesh(me); bm.free()
    o = bpy.data.objects.new(nome, me); o.location = loc; o.rotation_euler = rot
    return ligar(o, col, pai, m)

def cilindro(nome, col, pai, r, h, loc, m, rot=(0, 0, 0), seg=24, bevel=0.0):
    bm = bmesh.new(); bmesh.ops.create_cone(bm, cap_ends=True, segments=seg, radius1=r, radius2=r, depth=h)
    if bevel > 0:
        bmesh.ops.bevel(bm, geom=[e for e in bm.edges if len(e.link_faces) == 2 and abs(e.link_faces[0].normal.z) != abs(e.link_faces[1].normal.z)], offset=bevel, segments=2, affect='EDGES')
    me = bpy.data.meshes.new(nome); bm.to_mesh(me); bm.free()
    o = bpy.data.objects.new(nome, me); o.location = loc; o.rotation_euler = rot
    return ligar(o, col, pai, m)

def poligono(nome, col, pai, pts, prof, loc, m, bevel=0.008, rot=(0, 0, 0)):
    """Polígono 2D (x, z) extrudado em −Y com profundidade prof (frente em y = −prof), quinas chanfradas."""
    bm = bmesh.new()
    vs = [bm.verts.new((x, 0.0, z)) for x, z in pts]
    f = bm.faces.new(vs)
    if f.normal.y > 0: f.normal_flip()
    r = bmesh.ops.extrude_face_region(bm, geom=[f])
    for v in [e for e in r["geom"] if isinstance(e, bmesh.types.BMVert)]: v.co.y -= prof
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces[:])
    if bevel > 0:
        bmesh.ops.bevel(bm, geom=[e for e in bm.edges if e.calc_face_angle(0) > 0.6], offset=bevel, segments=1, affect='EDGES')
    me = bpy.data.meshes.new(nome); bm.to_mesh(me); bm.free()
    o = bpy.data.objects.new(nome, me); o.location = loc; o.rotation_euler = rot
    return ligar(o, col, pai, m)

def texto(nome, col, pai, s, fnt, tam, prof, loc, m, bevel=0.012, offset=0.0, rot=(0, 0, 0), espaco=1.0, alinhar='CENTER', res=3):
    """Texto 3D: em pé no plano XZ, frente para −Y. prof = extrusão total; offset > 0 engorda (camada de contorno)."""
    cu = bpy.data.curves.new(nome, 'FONT'); cu.body = s; cu.font = fonte(fnt); cu.size = tam
    cu.align_x = alinhar; cu.align_y = 'CENTER'; cu.space_character = espaco
    cu.extrude = prof * 0.5; cu.bevel_depth = bevel; cu.bevel_resolution = 1 if offset == 0 else 0; cu.offset = offset; cu.resolution_u = res
    o = bpy.data.objects.new(nome, cu); o.location = loc
    o.rotation_euler = (math.radians(90) + rot[0], rot[1], rot[2])
    return ligar(o, col, pai, m)

def palavra(nome, col, pai, s, fnt, tam, prof, centro, m_letra, m_contorno, contorno=0.05, inclina=None, sobe=None, espaco=1.0, fundo_contorno=0.05, res=3):
    """Palavra com uma letra por objeto (giros e alturas de cada letra, jeito cartoon) e camada de contorno escura atrás."""
    inclina = inclina or [0.0] * len(s); sobe = sobe or [0.0] * len(s)
    # mede a largura de cada letra com um texto temporário
    larg = []
    for ch in s:
        t = texto("_med", col, None, ch, fnt, tam, 0.01, (0, 0, 0), None)
        bpy.context.view_layer.update(); xs = [(t.matrix_world @ Vector(c)).x for c in t.bound_box]; larg.append(max(xs) - min(xs) if ch != " " else tam * 0.3)
        bpy.data.objects.remove(t, do_unlink=True)
    total = sum(larg) + (len(s) - 1) * tam * 0.04 * espaco
    x = centro[0] - total * 0.5
    grupo = vazio(nome, col, pai, (0, 0, 0))
    for i, ch in enumerate(s):
        cx = x + larg[i] * 0.5; x += larg[i] + tam * 0.04 * espaco
        if ch == " ": continue
        rz = math.radians(inclina[i]); dz = sobe[i]
        texto(f"{nome}_{i}_{ch}", col, grupo, ch, fnt, tam, prof, (cx, centro[1] - prof * 0.5, centro[2] + dz), m_letra, rot=(0, rz, 0), res=res)
        # contorno só atrás: começa dentro do painel e termina a 60 % da profundidade da letra (nada no mesmo plano da frente)
        pc = prof * 0.6 + fundo_contorno
        texto(f"{nome}_{i}_{ch}_contorno", col, grupo, ch, fnt, tam, pc, (cx, centro[1] + fundo_contorno - pc * 0.5, centro[2] + dz), m_contorno, offset=contorno, bevel=0.006, rot=(0, rz, 0), res=max(1, res - 1))
    return grupo

def curva_tubo(nome, col, pai, pts, raio, m, res=12):
    cu = bpy.data.curves.new(nome, 'CURVE'); cu.dimensions = '3D'; cu.bevel_depth = raio; cu.bevel_resolution = 1; cu.resolution_u = min(res, 8)
    sp = cu.splines.new('BEZIER'); sp.bezier_points.add(len(pts) - 1)
    for bp, p in zip(sp.bezier_points, pts): bp.co = p; bp.handle_left_type = bp.handle_right_type = 'AUTO'
    o = bpy.data.objects.new(nome, cu)
    return ligar(o, col, pai, m)

def parafuso(nome, col, pai, loc, m, r=0.035):
    o = cilindro(nome, col, pai, r, 0.025, loc, m, rot=(math.radians(90), 0, 0), seg=12)
    return o

def para_malha(col):
    """Converte textos e curvas em malha (para exportar) mantendo nomes, materiais e hierarquia."""
    for o in list(col.all_objects):
        if o.type in ('FONT', 'CURVE'):
            dg = bpy.context.evaluated_depsgraph_get(); me = bpy.data.meshes.new_from_object(o.evaluated_get(dg))
            n = o.name; mw = o.matrix_world.copy(); pai = o.parent; mats = list(o.data.materials)
            novo = bpy.data.objects.new(n + "_m", me)
            for c in o.users_collection: c.objects.link(novo)
            novo.parent = pai; novo.matrix_world = mw
            for ch in o.children: ch.parent = novo
            bpy.data.objects.remove(o, do_unlink=True); novo.name = n

def triangulos(col):
    dg = bpy.context.evaluated_depsgraph_get(); n = 0
    for o in col.all_objects:
        if o.type in ('MESH', 'FONT', 'CURVE') and not o.name.startswith("Collider"):
            me = o.evaluated_get(dg).to_mesh(); me.calc_loop_triangles(); n += len(me.loop_triangles); o.evaluated_get(dg).to_mesh_clear()
    return n

# ------------------------------------------------ roupas (frente para −Y; origem no ombro/cabide, z = 0 na linha dos ombros)
CAMISETA = [(-0.11, 0.06), (-0.05, 0.08), (0.05, 0.08), (0.11, 0.06), (0.3, -0.02), (0.36, -0.2), (0.24, -0.25), (0.2, -0.16),
            (0.2, -0.62), (-0.2, -0.62), (-0.2, -0.16), (-0.24, -0.25), (-0.36, -0.2), (-0.3, -0.02)]
MOLETOM = [(-0.08, 0.06), (-0.2, 0.03), (-0.3, -0.06), (-0.33, -0.62), (-0.22, -0.64), (-0.22, -0.66), (0.22, -0.66), (0.22, -0.64),
           (0.33, -0.62), (0.3, -0.06), (0.2, 0.03), (0.08, 0.06)]

def camiseta(nome, col, pai, loc, m_corpo, m_detalhe, m_estampa=None, estampa=None, esc=1.0, rot=(0, 0, 0)):
    """Camiseta pendurada: corpo com ombros e mangas curtas, gola em U, barras das mangas e da barra, estampa opcional."""
    g = vazio(nome, col, pai, loc); g.rotation_euler = rot; g.scale = (esc, esc, esc)
    poligono(nome + "_Corpo", col, g, CAMISETA, 0.045, (0, 0, 0), m_corpo, bevel=0.012)
    poligono(nome + "_Gola", col, g, [(-0.11, 0.06), (-0.05, 0.08), (0.05, 0.08), (0.11, 0.06), (0.07, 0.0), (0.0, -0.03), (-0.07, 0.0)], 0.05, (0, -0.002, 0), m_detalhe, bevel=0.006)
    poligono(nome + "_Gola_Dentro", col, g, [(-0.07, 0.05), (0.07, 0.05), (0.04, 0.01), (0.0, -0.005), (-0.04, 0.01)], 0.052, (0, -0.002, 0), m_corpo, bevel=0.0)
    for k, s in enumerate((-1, 1)):
        poligono(f"{nome}_Barra_Manga_{k}", col, g, [(s * 0.24, -0.25), (s * 0.36, -0.2), (s * 0.345, -0.16), (s * 0.235, -0.205)], 0.05, (0, -0.002, 0), m_detalhe, bevel=0.004)
    poligono(nome + "_Barra", col, g, [(-0.2, -0.62), (0.2, -0.62), (0.2, -0.585), (-0.2, -0.585)], 0.05, (0, -0.002, 0), m_detalhe, bevel=0.004)
    if estampa:
        poligono(nome + "_Estampa", col, g, [(x * 0.32, z * 0.32 - 0.33) for x, z in estampa], 0.05, (0, -0.002, 0), m_estampa or m_detalhe, bevel=0.003)
    return g

def moletom(nome, col, pai, loc, m_corpo, m_detalhe, m_cordao, m_estampa=None, estampa=None, esc=1.0, rot=(0, 0, 0)):
    """Moletom pendurado: corpo com mangas compridas caindo ao lado, capuz atrás da gola, costuras das mangas,
    bolso canguru, punhos e barra canelados, cordões pendurados e estampa opcional."""
    g = vazio(nome, col, pai, loc); g.rotation_euler = rot; g.scale = (esc, esc, esc)
    poligono(nome + "_Capuz", col, g, [(-0.16, 0.0), (-0.17, 0.12), (-0.1, 0.2), (0.0, 0.22), (0.1, 0.2), (0.17, 0.12), (0.16, 0.0)], 0.04, (0, 0.012, 0), m_corpo, bevel=0.012)
    poligono(nome + "_Corpo", col, g, MOLETOM, 0.05, (0, 0, 0), m_corpo, bevel=0.012)
    poligono(nome + "_Gola", col, g, [(-0.09, 0.06), (0.09, 0.06), (0.06, 0.0), (0.0, -0.02), (-0.06, 0.0)], 0.055, (0, -0.002, 0), m_detalhe, bevel=0.004)
    for k, s in enumerate((-1, 1)):
        poligono(f"{nome}_Costura_Manga_{k}", col, g, [(s * 0.205, -0.08), (s * 0.22, -0.08), (s * 0.225, -0.6), (s * 0.21, -0.6)], 0.054, (0, -0.002, 0), m_detalhe, bevel=0.0)
        poligono(f"{nome}_Punho_{k}", col, g, [(s * 0.22, -0.64), (s * 0.33, -0.62), (s * 0.327, -0.585), (s * 0.222, -0.6)], 0.055, (0, -0.002, 0), m_detalhe, bevel=0.004)
    poligono(nome + "_Barra", col, g, [(-0.22, -0.66), (0.22, -0.66), (0.22, -0.615), (-0.22, -0.615)], 0.055, (0, -0.002, 0), m_detalhe, bevel=0.004)
    poligono(nome + "_Bolso", col, g, [(-0.15, -0.55), (0.15, -0.55), (0.12, -0.38), (-0.12, -0.38)], 0.056, (0, -0.002, 0), m_detalhe, bevel=0.004)
    poligono(nome + "_Bolso_Dentro", col, g, [(-0.13, -0.53), (0.13, -0.53), (0.105, -0.4), (-0.105, -0.4)], 0.058, (0, -0.002, 0), m_corpo, bevel=0.0)
    for k, dx in enumerate((-0.035, 0.035)):
        curva_tubo(f"{nome}_Cordao_{k}", col, g, [Vector((dx, -0.06, 0.0)), Vector((dx * 1.2, -0.065, -0.1)), Vector((dx, -0.06, -0.18))], 0.006, m_cordao)
    if estampa:
        poligono(nome + "_Estampa", col, g, [(x * 0.28, z * 0.28 - 0.27) for x, z in estampa], 0.056, (0, -0.002, 0), m_estampa or m_cordao, bevel=0.003)
    return g
