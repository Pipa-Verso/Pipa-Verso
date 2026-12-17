# Poste de energia de concreto duplo T (padrão de distribuição brasileiro), 05/10/2026.
# 11 m (1,7 m enterrado -> 9,3 m acima do chão). Eixo X local = direção da linha; cruzeta em Y (perpendicular à linha).
# Alturas (acima do chão): cruzeta 9,0 (média tensão, 3 isoladores de pino), baixa tensão 7,3 (armação secundária),
# telecom 6,2 e 5,9. Variante com transformador na face -X. Malhas: PosteEnergia_simples, PosteEnergia_trafo.
import bpy, bmesh, math
from mathutils import Vector, Matrix
TEX = r"D:\Pipa Verse\Pipa-Verse\Texturas Drive\convertidas"
TOPO, Z_CRUZ, Z_BT, Z_TEL1, Z_TEL2 = 9.3, 9.0, 7.3, 6.2, 5.9


def mat_tex(nome, base):
    m = bpy.data.materials.get(nome)
    if m: return m
    m = bpy.data.materials.new(nome); m.use_nodes = True; nt = m.node_tree; b = nt.nodes["Principled BSDF"]
    def img(suf, cor):
        t = nt.nodes.new("ShaderNodeTexImage"); t.image = bpy.data.images.load(TEX + "\\" + base + "_" + suf + ".jpg", check_existing=True)
        if not cor: t.image.colorspace_settings.name = "Non-Color"
        return t
    c = img("cor", True); nt.links.new(c.outputs[0], b.inputs["Base Color"])
    r = img("rugosidade", False); nt.links.new(r.outputs[0], b.inputs["Roughness"])
    n = img("normal", False); nm = nt.nodes.new("ShaderNodeNormalMap"); nt.links.new(n.outputs[0], nm.inputs[1]); nt.links.new(nm.outputs[0], b.inputs["Normal"])
    m.diffuse_color = (0.55, 0.55, 0.53, 1)
    return m


def mat_cor(nome, cor, rug=0.5, metal=0.0):
    m = bpy.data.materials.get(nome)
    if m: return m
    m = bpy.data.materials.new(nome); m.use_nodes = True; b = m.node_tree.nodes["Principled BSDF"]
    b.inputs["Base Color"].default_value = (*cor, 1); b.inputs["Roughness"].default_value = rug; b.inputs["Metallic"].default_value = metal
    m.diffuse_color = (*cor, 1); return m


MATS = [mat_tex("EN_Concreto", "concreto"), mat_cor("EN_Ferragem", (0.42, 0.43, 0.44), 0.45, 0.85),
        mat_cor("EN_Porcelana", (0.62, 0.58, 0.52), 0.25), mat_cor("EN_Trafo", (0.48, 0.52, 0.52), 0.55, 0.6),
        mat_cor("EN_Cruzeta", (0.30, 0.31, 0.30), 0.8)]
CONC, FERR, PORC, TRAFO, CRUZ = range(5)


def _mat(vs, mi):
    for f in {f for v in vs for f in v.link_faces}: f.material_index = mi


def caixa(bm, c, s, mi, rot=None):
    vs = bmesh.ops.create_cube(bm, size=1.0)["verts"]
    M = Matrix.Translation(Vector(c)) @ (rot.to_4x4() if rot else Matrix()) @ Matrix.Diagonal((*s, 1))
    bmesh.ops.transform(bm, matrix=M, verts=vs); _mat(vs, mi)


def cil(bm, c, r1, r2, h, mi, seg=12, eixo=None):
    vs = bmesh.ops.create_cone(bm, cap_ends=True, segments=seg, radius1=r1, radius2=r2, depth=h)["verts"]
    R = eixo.normalized().to_track_quat('Z', 'Y').to_matrix().to_4x4() if eixo else Matrix()
    bmesh.ops.transform(bm, matrix=Matrix.Translation(Vector(c)) @ R @ Matrix.Translation((0, 0, h / 2)), verts=vs); _mat(vs, mi)


def larg(z):
    """meias-larguras do poste (X = face larga, Y), afinando de 32x18 cm na base para 14x14 cm no topo"""
    t = max(0.0, z) / TOPO
    return 0.16 + (0.07 - 0.16) * t, 0.09 + (0.07 - 0.09) * t


def fuste(bm):
    """duplo T: perfil em H (abas em ±Y, alma no meio)"""
    aneis = []
    for z in (-0.02, TOPO):
        ax, ay = larg(z); e = 0.03; a = 0.025
        perfil = [(-ax, -ay), (ax, -ay), (ax, -ay + e), (a, -ay + e), (a, ay - e), (ax, ay - e), (ax, ay), (-ax, ay),
                  (-ax, ay - e), (-a, ay - e), (-a, -ay + e), (-ax, -ay + e)]
        aneis.append([bm.verts.new((x, y, z)) for x, y in perfil])
    n = len(aneis[0])
    for k in range(n):
        f = bm.faces.new((aneis[0][k], aneis[0][(k + 1) % n], aneis[1][(k + 1) % n], aneis[1][k])); f.material_index = CONC
    for anel in aneis:
        for idx in ((0, 1, 2, 11), (3, 4, 9, 10), (8, 5, 6, 7)):
            f = bm.faces.new([anel[i] for i in idx]); f.material_index = CONC
    caixa(bm, (0, 0, 0.025), (0.46, 0.32, 0.05), CONC)          # colar de concreto na calçada


def isolador_pino(bm, x, y, z):
    cil(bm, (x, y, z), 0.012, 0.012, 0.08, FERR, 8)
    cil(bm, (x, y, z + 0.06), 0.045, 0.04, 0.03, PORC)
    cil(bm, (x, y, z + 0.09), 0.075, 0.06, 0.03, PORC)
    cil(bm, (x, y, z + 0.12), 0.06, 0.05, 0.03, PORC)
    cil(bm, (x, y, z + 0.15), 0.045, 0.035, 0.05, PORC)


def cruzeta(bm):
    ax, _ = larg(Z_CRUZ); x = ax + 0.05
    caixa(bm, (x, 0, Z_CRUZ), (0.09, 2.0, 0.11), CRUZ)
    caixa(bm, (ax + 0.004, 0, Z_CRUZ), (0.008, 0.16, 0.16), FERR)
    for s in (-1, 1):                                                 # mãos-francesas
        a = Vector((ax + 0.01, 0, Z_CRUZ - 0.55)); b = Vector((x, s * 0.62, Z_CRUZ - 0.05)); d = b - a
        caixa(bm, (a + b) / 2, (0.01, 0.04, d.length), FERR, d.to_track_quat('Z', 'X').to_matrix())
    for y in (-0.85, 0.0, 0.85): isolador_pino(bm, x, y, Z_CRUZ + 0.055)


def armacao_bt(bm):
    """armação secundária (estribo vertical com 4 roldanas) na face -X"""
    ax, _ = larg(Z_BT); x = -(ax + 0.07)
    caixa(bm, (-(ax + 0.02), 0, Z_BT), (0.04, 0.05, 0.8), FERR)
    for k in range(4):
        z = Z_BT + 0.3 - k * 0.2
        caixa(bm, (-(ax + 0.05), 0, z), (0.07, 0.02, 0.02), FERR)
        cil(bm, (x, -0.03, z), 0.035, 0.035, 0.06, PORC, 10, Vector((0, 1, 0)))


def suporte_tel(bm, z):
    ax, ay = larg(z)
    caixa(bm, (-(ax + 0.03), 0, z), (0.06, 0.12, 0.05), FERR)
    caixa(bm, (0, 0, z), (2 * ax + 0.016, 2 * ay + 0.016, 0.02), FERR)   # cinta


def trafo(bm):
    ax, _ = larg(8.1); x = ax + 0.45                                  # face +X, abaixo da cruzeta
    cil(bm, (x, 0, 7.6), 0.36, 0.36, 0.9, TRAFO, 20)
    cil(bm, (x, 0, 8.5), 0.37, 0.37, 0.04, TRAFO, 20)
    for k in range(10):
        a = -math.pi / 2 + math.pi * k / 9                             # aletas do lado de fora
        caixa(bm, (x + 0.40 * math.cos(a), 0.40 * math.sin(a), 8.0), (0.08, 0.012, 0.72), TRAFO, Matrix.Rotation(a, 3, 'Z'))
    for y in (-0.2, 0, 0.2): cil(bm, (x - 0.05, y, 8.54), 0.03, 0.022, 0.22, PORC, 10)
    for y in (-0.22, -0.07, 0.07, 0.22): cil(bm, (x - 0.30, y, 8.05), 0.022, 0.018, 0.12, PORC, 8, Vector((-1, 0, 0.3)))
    caixa(bm, (ax + 0.06, 0, 8.05), (0.1, 0.5, 0.12), FERR)
    caixa(bm, (ax + 0.06, 0, 7.7), (0.1, 0.5, 0.12), FERR)
    for y in (-0.55, 0.3, 0.6):                                        # chaves-fusível
        cil(bm, (ax + 0.12, y, Z_CRUZ - 0.5), 0.022, 0.022, 0.38, PORC, 8, Vector((0.25, 0, 1)))
        caixa(bm, (ax + 0.05 + 0.04, y, Z_CRUZ - 0.1), (0.03, 0.03, 0.12), FERR)       # suporte da chave na cruzeta


def montar(nome, com_trafo):
    bm = bmesh.new(); fuste(bm); cruzeta(bm); armacao_bt(bm); suporte_tel(bm, Z_TEL1); suporte_tel(bm, Z_TEL2)
    if com_trafo: trafo(bm)
    me = bpy.data.meshes.get(nome)
    if me: me.clear_geometry()
    else: me = bpy.data.meshes.new(nome)
    me.materials.clear()                       # antes do to_mesh: clear() zera os índices de material
    for m in MATS: me.materials.append(m)
    bm.to_mesh(me); bm.free()
    return me


def uv_cubo(ob):
    bpy.context.view_layer.objects.active = ob
    for o in bpy.context.selected_objects: o.select_set(False)
    ob.select_set(True)
    bpy.ops.object.mode_set(mode='EDIT'); bpy.ops.mesh.select_all(action='SELECT')
    bpy.ops.uv.cube_project(cube_size=1.0); bpy.ops.object.mode_set(mode='OBJECT')


# as malhas ficam no arquivo; o objeto temporário só serve para projetar o UV e sai em seguida
for i, (nome, tr) in enumerate((("PosteEnergia_simples", False), ("PosteEnergia_trafo", True))):
    me = montar(nome, tr)
    ob = bpy.data.objects.new("tmp_" + nome, me); bpy.context.scene.collection.objects.link(ob)
    uv_cubo(ob); bpy.data.objects.remove(ob)
    print(nome, len(me.polygons), "faces")
