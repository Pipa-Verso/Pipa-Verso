# 29/10/2026 — Digo novo: olho com íris castanha/pupila (material pelo ângulo no globo do Genies) e sobrancelha 3D grossa e
# franzida (como a do Digo de referência), modelada do zero sobre a testa. A sobrancelha plana do Genies fica escondida.
import bpy, bmesh, numpy as np, math
from mathutils import Vector
from mathutils.bvhtree import BVHTree


def _pos_digo(nome):
    o = bpy.data.objects[nome]
    return np.array([v.co[:] for v in o.data.shape_keys.key_blocks['Digo'].data])


def material_olho(nome, centro, frente=(0, -1, 0), r_iris=0.62, r_pupila=0.30):
    """Esclera branca, íris castanha com borda escura, pupila preta: pelo ângulo do ponto visto do centro do globo."""
    m = bpy.data.materials.get(nome) or bpy.data.materials.new(nome)
    m.use_nodes = True; nt = m.node_tree; ns = nt.nodes
    for n in list(ns): ns.remove(n)
    out = ns.new('ShaderNodeOutputMaterial'); bs = ns.new('ShaderNodeBsdfPrincipled')
    bs.inputs['Roughness'].default_value = 0.15; nt.links.new(bs.outputs[0], out.inputs[0])
    geo = ns.new('ShaderNodeNewGeometry')
    sub = ns.new('ShaderNodeVectorMath'); sub.operation = 'SUBTRACT'; sub.inputs[1].default_value = centro
    nrm = ns.new('ShaderNodeVectorMath'); nrm.operation = 'NORMALIZE'
    dot = ns.new('ShaderNodeVectorMath'); dot.operation = 'DOT_PRODUCT'; dot.inputs[1].default_value = frente
    # posição do objeto (= espaço da armadura, o mesmo das malhas)
    tc = ns.new('ShaderNodeTexCoord')
    nt.links.new(tc.outputs['Object'], sub.inputs[0]); nt.links.new(sub.outputs[0], nrm.inputs[0]); nt.links.new(nrm.outputs[0], dot.inputs[0])
    ramp = ns.new('ShaderNodeValToRGB'); cr = ramp.color_ramp; cr.interpolation = 'EASE'
    # dot = cos(ângulo): 1 no centro da pupila
    c_ir, c_pu = math.cos(r_iris * 0.5), math.cos(r_pupila * 0.5)
    for el in list(cr.elements)[1:]: cr.elements.remove(el)
    cr.elements[0].position = 0.0; cr.elements[0].color = (0.92, 0.90, 0.88, 1)
    for p, c in ((c_ir - 0.006, (0.92, 0.90, 0.88, 1)), (c_ir, (0.10, 0.05, 0.02, 1)), (c_ir + 0.01, (0.32, 0.17, 0.07, 1)),
                 (c_pu - 0.004, (0.20, 0.10, 0.04, 1)), (c_pu, (0.01, 0.01, 0.01, 1)), (1.0, (0.01, 0.01, 0.01, 1))):
        e = cr.elements.new(p); e.color = c
    nt.links.new(dot.outputs['Value'], ramp.inputs[0]); nt.links.new(ramp.outputs[0], bs.inputs['Base Color'])
    return m


def olhos():
    for nome in ('Digo_genies_4_olhoD', 'Digo_genies_5_olhoE'):
        P = _pos_digo(nome)
        import rosto_digo as RD
        lado = 1 if P[:, 0].mean() > 0 else -1
        c = RD.OLHO.copy(); c[0] = lado * (RD.OLHO[0] + RD.C['olho_dx'])   # centro do globo (onde o osso do olho gira)
        o = bpy.data.objects[nome]
        # o globo do Genies é grande e fundo: o centro de giro é o centro dos vértices
        o.data.materials.clear(); fr = Vector((-lado * 0.14, -1.0, 0.02)).normalized()
        o.data.materials.append(material_olho('Olho_' + nome[-5:], tuple(c), tuple(fr), r_iris=0.50, r_pupila=0.20))


def sobrancelha():
    """Faixa grossa em arco sobre a testa: grossa perto do nariz, afinando para fora; ponta de dentro baixa (cara fechada)."""
    pele = bpy.data.objects['Digo_genies_3_pele']
    dg = bpy.context.evaluated_depsgraph_get(); me = pele.evaluated_get(dg).to_mesh()
    bm = bmesh.new(); bm.from_mesh(me); pele.evaluated_get(dg).to_mesh_clear(); bm.normal_update()
    arv = BVHTree.FromBMesh(bm)
    olho = _pos_digo('Digo_genies_5_olhoE'); ce = olho.mean(0)
    verts, faces = [], []
    N_U, N_V, N_W = 22, 8, 5        # ao longo, através, espessura (meia-lua)
    for lado in (1, -1):
        base0 = len(verts)
        for i in range(N_U + 1):
            u = i / N_U                                      # 0 = dentro (nariz), 1 = fora
            x = lado * (0.010 + 0.058 * u)
            zc = 1.375 + 0.008 * math.sin(math.pi * min(1, u * 1.15)) - 0.007 * (1 - u) ** 2   # arco, ponta de dentro baixa
            alt = 0.0115 * (1 - u) ** 0.65 * (0.45 + 0.55 * math.sin(math.pi * (0.15 + 0.85 * u))) + 0.0035
            esp = 0.0055 * (1 - 0.6 * u) + 0.0015
            for j in range(N_V + 1):
                v = j / N_V - 0.5
                z = zc + v * alt * 2
                # projeta na testa de frente
                hit = arv.ray_cast(Vector((x, -0.3, z)), Vector((0, 1, 0)))
                if hit[0] is None: continue
                p, n = hit[0], hit[1]
                bomb = math.cos(v * math.pi) ** 0.7               # mais alto no meio da faixa
                for k in range(N_W + 1):
                    w = k / N_W
                    verts.append(list(p + n * (0.0006 + esp * bomb * w)))
        # faces: grade (u, v, w) — só a casca de cima (w = N_W) e as bordas, como peça fechada
        def idx(i, j, k): return base0 + (i * (N_V + 1) + j) * (N_W + 1) + k
        for i in range(N_U):
            for j in range(N_V):
                a, b, c, d = idx(i, j, N_W), idx(i + 1, j, N_W), idx(i + 1, j + 1, N_W), idx(i, j + 1, N_W)
                faces.append([a, b, c, d] if lado > 0 else [d, c, b, a])
        for i in range(N_U):
            for k in range(N_W):
                for j, s in ((0, 1), (N_V, -1)):
                    a, b, c, d = idx(i, j, k), idx(i + 1, j, k), idx(i + 1, j, k + 1), idx(i, j, k + 1)
                    faces.append([a, b, c, d] if s * lado > 0 else [d, c, b, a])
        for j in range(N_V):
            for k in range(N_W):
                for i, s in ((0, -1), (N_U, 1)):
                    a, b, c, d = idx(i, j, k), idx(i, j + 1, k), idx(i, j + 1, k + 1), idx(i, j, k + 1)
                    faces.append([a, b, c, d] if s * lado > 0 else [d, c, b, a])
    bm.free()
    m = bpy.data.meshes.new('Digo_sobrancelha'); m.from_pydata(verts, [], faces); m.update(); m.shade_smooth()
    bmx = bmesh.new(); bmx.from_mesh(m); bmesh.ops.recalc_face_normals(bmx, faces=bmx.faces[:]); bmx.to_mesh(m); bmx.free()
    col = bpy.data.collections['Digo_cabelo']
    old = bpy.data.objects.get('Digo_sobrancelha')
    if old: bpy.data.objects.remove(old)
    ob = bpy.data.objects.new('Digo_sobrancelha', m); col.objects.link(ob)
    mt = bpy.data.materials.get('Digo_sobrancelha') or bpy.data.materials.new('Digo_sobrancelha'); mt.use_nodes = True
    b = mt.node_tree.nodes['Principled BSDF']; b.inputs['Base Color'].default_value = (0.03, 0.018, 0.012, 1); b.inputs['Roughness'].default_value = 0.55
    ob.data.materials.append(mt)
    arm = bpy.data.objects['Esq_Digo_genies']
    g = ob.vertex_groups.new(name='FaceBind'); g.add(list(range(len(ob.data.vertices))), 1.0, 'REPLACE')
    ob.parent = arm; md = ob.modifiers.new('Esqueleto', 'ARMATURE'); md.object = arm
    for n in ('Digo_genies_9_sobrancelha',):
        bpy.data.objects[n].hide_set(True); bpy.data.objects[n].hide_render = True
    return len(verts)
