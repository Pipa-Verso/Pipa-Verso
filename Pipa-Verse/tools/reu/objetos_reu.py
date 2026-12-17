# 2B-reu: objetos da animação do réu (coleção "Reu"): pedra (arredondada, textura de pedra), meada (linha enrolada),
# linha (curva NURBS de raio 0,5 mm, pontos animados), fio do poste e pipa presa (só referência de cena).
import bpy, bmesh, math, random
from mathutils import Vector, Matrix, noise as Noise
R_PEDRA = 0.016          # pedra de ~3 cm
R_MEADA = 0.012          # meada (bolinho de linha) de ~2,4 cm
R_LINHA = 0.0005         # linha de 1 mm
N_LINHA = 180            # pontos da curva (fixos em todos os quadros)
def _col():
    c = bpy.data.collections.get("Reu")
    if c is None:
        c = bpy.data.collections.new("Reu"); bpy.context.scene.collection.children.link(c)
    return c
def _apagar(nome):
    o = bpy.data.objects.get(nome)
    if o: bpy.data.objects.remove(o, do_unlink=True)

def mat_pedra():
    m = bpy.data.materials.get("reu_pedra_mat") or bpy.data.materials.new("reu_pedra_mat"); m.use_nodes = True
    nt = m.node_tree; nt.nodes.clear()
    out = nt.nodes.new("ShaderNodeOutputMaterial"); bs = nt.nodes.new("ShaderNodeBsdfPrincipled")
    tc = nt.nodes.new("ShaderNodeTexCoord")
    nz = nt.nodes.new("ShaderNodeTexNoise"); nz.inputs["Scale"].default_value = 60; nz.inputs["Detail"].default_value = 10; nz.inputs["Roughness"].default_value = 0.6
    vo = nt.nodes.new("ShaderNodeTexVoronoi"); vo.inputs["Scale"].default_value = 140
    rp = nt.nodes.new("ShaderNodeValToRGB"); rp.color_ramp.elements[0].color = (0.18, 0.165, 0.15, 1); rp.color_ramp.elements[1].color = (0.52, 0.49, 0.45, 1)
    e = rp.color_ramp.elements.new(0.55); e.color = (0.36, 0.33, 0.29, 1)
    mx = nt.nodes.new("ShaderNodeMix"); mx.data_type = 'RGBA'; mx.blend_type = 'MULTIPLY'; mx.inputs["Factor"].default_value = 0.35
    bump = nt.nodes.new("ShaderNodeBump"); bump.inputs["Strength"].default_value = 0.45; bump.inputs["Distance"].default_value = 0.002
    L = nt.links.new
    L(tc.outputs["Object"], nz.inputs["Vector"]); L(tc.outputs["Object"], vo.inputs["Vector"])
    L(nz.outputs["Fac"], rp.inputs["Fac"]); L(rp.outputs["Color"], mx.inputs["A"]); L(vo.outputs["Color"], mx.inputs["B"])
    L(mx.outputs["Result"], bs.inputs["Base Color"]); L(nz.outputs["Fac"], bump.inputs["Height"]); L(bump.outputs["Normal"], bs.inputs["Normal"])
    bs.inputs["Roughness"].default_value = 0.82
    L(bs.outputs["BSDF"], out.inputs["Surface"])
    m.diffuse_color = (0.38, 0.35, 0.31, 1)
    return m
def mat_linha():
    m = bpy.data.materials.get("reu_linha_mat") or bpy.data.materials.new("reu_linha_mat"); m.use_nodes = True
    bs = m.node_tree.nodes.get("Principled BSDF")
    bs.inputs["Base Color"].default_value = (0.86, 0.84, 0.78, 1); bs.inputs["Roughness"].default_value = 0.7
    m.diffuse_color = (0.86, 0.84, 0.78, 1)
    return m

def criar_pedra():
    _apagar("reu_pedra")
    me = bpy.data.meshes.new("reu_pedra"); bm = bmesh.new()
    bmesh.ops.create_icosphere(bm, subdivisions=4, radius=1.0)
    random.seed(7)
    for v in bm.verts:   # seixo achatado e irregular, sem quinas (ruído de baixa frequência)
        p = v.co.copy(); n = Noise.noise(p * 1.3 + Vector((3.1, 1.7, 0.4)))
        r = 1.0 + 0.10 * n
        v.co = Vector((p.x * 1.05, p.y * 0.92, p.z * 0.78)) * r * R_PEDRA
    bm.to_mesh(me); bm.free()
    for p in me.polygons: p.use_smooth = True
    ob = bpy.data.objects.new("reu_pedra", me); _col().objects.link(ob)
    me.materials.append(mat_pedra())
    return ob

def criar_meada():
    """bolinho de linha: ~26 voltas de linha em planos variados em volta de um miolo, como linha enrolada à mão"""
    _apagar("reu_meada")
    cu = bpy.data.curves.new("reu_meada", "CURVE"); cu.dimensions = '3D'
    cu.bevel_depth = R_LINHA; cu.bevel_resolution = 2; cu.resolution_u = 6
    random.seed(11)
    for k in range(26):
        ax = Vector((random.uniform(-1, 1), random.uniform(-1, 1), random.uniform(-1, 1))).normalized()
        u = ax.orthogonal().normalized(); w = ax.cross(u)
        r = R_MEADA - R_LINHA - 0.0018 * random.random()
        sp = cu.splines.new('NURBS'); n = 28; sp.points.add(n - 1)
        for i in range(n):
            a = 2 * math.pi * i / n
            p = (u * math.cos(a) + w * math.sin(a)) * r * (1.0 - 0.05 * math.sin(3 * a + k))
            sp.points[i].co = (*p, 1)
        sp.use_cyclic_u = True; sp.order_u = 4
    # miolo (linha por baixo das voltas de cima)
    ob = bpy.data.objects.new("reu_meada", cu); _col().objects.link(ob)
    bpy.ops.mesh.primitive_uv_sphere_add(segments=32, ring_count=16, radius=R_MEADA - 0.0022)
    mi = bpy.context.active_object; mi.name = "reu_meada_miolo"
    for c in mi.users_collection: c.objects.unlink(mi)
    _col().objects.link(mi); mi.parent = ob; mi.matrix_parent_inverse.identity(); mi.location = (0, 0, 0)
    for p in mi.data.polygons: p.use_smooth = True
    mi.data.materials.append(mat_linha()); cu.materials.append(mat_linha())
    return ob

def criar_linha():
    _apagar("reu_linha")
    cu = bpy.data.curves.new("reu_linha", "CURVE"); cu.dimensions = '3D'
    cu.bevel_depth = R_LINHA; cu.bevel_resolution = 3; cu.resolution_u = 4; cu.use_fill_caps = True
    sp = cu.splines.new('NURBS'); sp.points.add(N_LINHA - 1); sp.order_u = 3; sp.use_endpoint_u = True
    for i in range(N_LINHA): sp.points[i].co = (0, 0, i * 0.01, 1)
    ob = bpy.data.objects.new("reu_linha", cu); _col().objects.link(ob)
    cu.materials.append(mat_linha())
    return ob

def criar_cena_ref(Wc_a, Wc_b, kite_pos):
    """fio do poste (referência): cilindro de 6 mm entre Wc_a e Wc_b; pipa presa (losango) pendurada perto"""
    for n in ("reu_fio_ref", "reu_poste_ref_a", "reu_poste_ref_b", "reu_pipa_ref"): _apagar(n)
    d = Wc_b - Wc_a
    bpy.ops.mesh.primitive_cylinder_add(vertices=24, radius=0.006, depth=d.length, location=(Wc_a + Wc_b) / 2)
    fio = bpy.context.active_object; fio.name = "reu_fio_ref"; fio.rotation_mode = 'QUATERNION'
    fio.rotation_quaternion = Vector((0, 0, 1)).rotation_difference(d.normalized())
    for c in fio.users_collection: c.objects.unlink(fio)
    _col().objects.link(fio)
    mf = bpy.data.materials.get("reu_fio_mat") or bpy.data.materials.new("reu_fio_mat"); mf.diffuse_color = (0.05, 0.05, 0.05, 1); fio.data.materials.append(mf)
    for n, p in (("reu_poste_ref_a", Wc_a), ("reu_poste_ref_b", Wc_b)):
        bpy.ops.mesh.primitive_cylinder_add(vertices=24, radius=0.10, depth=p.z + 0.5, location=(p.x, p.y, (p.z + 0.5) / 2))
        po = bpy.context.active_object; po.name = n
        for c in po.users_collection: c.objects.unlink(po)
        _col().objects.link(po)
        mp = bpy.data.materials.get("reu_poste_mat") or bpy.data.materials.new("reu_poste_mat"); mp.diffuse_color = (0.55, 0.55, 0.52, 1); po.data.materials.append(mp)
    me = bpy.data.meshes.new("reu_pipa_ref")
    top, right, bottom, left, center = Vector((0, .30, 0)), Vector((.23, .04, 0)), Vector((0, -.25, 0)), Vector((-.23, .04, 0)), Vector((0, .04, .01))
    me.from_pydata([top, left, center, bottom, right], [], [(0, 1, 2), (1, 3, 2), (3, 4, 2), (4, 0, 2)])
    pi = bpy.data.objects.new("reu_pipa_ref", me); _col().objects.link(pi); pi.location = kite_pos
    pi.rotation_euler = (math.radians(80), math.radians(25), 0)
    mk = bpy.data.materials.get("reu_pipa_mat") or bpy.data.materials.new("reu_pipa_mat"); mk.diffuse_color = (0.9, 0.15, 0.12, 1); me.materials.append(mk)
    return fio, pi
