"""UV + bake de cor (Cycles, selected-to-active) da malha Hunyuan para uma peca nova."""
import bpy


def uv_e_material(obj, nome_img, res=1024, contexto=None):
    for o in bpy.context.view_layer.objects:
        o.select_set(False)
    obj.hide_set(False); obj.select_set(True)
    bpy.context.view_layer.objects.active = obj
    with bpy.context.temp_override(**contexto):
        bpy.ops.object.mode_set(mode='EDIT')
        bpy.ops.mesh.select_all(action='SELECT')
        bpy.ops.uv.smart_project(angle_limit=1.15, island_margin=0.004)
        bpy.ops.object.mode_set(mode='OBJECT')
    img = bpy.data.images.get(nome_img) or bpy.data.images.new(nome_img, res, res)
    img.generated_color = (0.5, 0.5, 0.5, 1)
    mat = bpy.data.materials.new(obj.name + '_Mat')
    mat.use_nodes = True
    nt = mat.node_tree
    bsdf = nt.nodes['Principled BSDF']
    tex = nt.nodes.new('ShaderNodeTexImage'); tex.image = img
    nt.links.new(tex.outputs['Color'], bsdf.inputs['Base Color'])
    bsdf.inputs['Roughness'].default_value = 0.8
    nt.nodes.active = tex
    obj.data.materials.clear(); obj.data.materials.append(mat)
    return img


def bake_de(origem, destino, img, contexto, distancia=0.02):
    cena = bpy.context.scene
    motor = cena.render.engine
    cena.render.engine = 'CYCLES'
    cena.cycles.samples = 1
    cena.render.bake.use_pass_direct = False
    cena.render.bake.use_pass_indirect = False
    cena.render.bake.use_selected_to_active = True
    cena.render.bake.cage_extrusion = distancia
    cena.render.bake.max_ray_distance = distancia * 2
    cena.render.bake.margin = 8
    origem.hide_set(False); origem.hide_render = False
    # glTF sem metallicFactor vira metalico=1, que zera a cor difusa no bake
    for slot in origem.material_slots:
        b = slot.material.node_tree.nodes.get('Principled BSDF')
        if b:
            b.inputs['Metallic'].default_value = 0.0
            for l in list(b.inputs['Metallic'].links):
                slot.material.node_tree.links.remove(l)
    # evita dependencia circular: a imagem destino nao pode alimentar o proprio material
    nt = destino.active_material.node_tree
    ligacoes = [(l.from_socket, l.to_socket) for l in nt.links if l.from_node.type == 'TEX_IMAGE']
    for l in [l for l in nt.links if l.from_node.type == 'TEX_IMAGE']:
        nt.links.remove(l)
    with bpy.context.temp_override(**contexto, active_object=destino, object=destino,
                                   selected_objects=[origem, destino], selected_editable_objects=[origem, destino]):
        bpy.ops.object.bake(type='DIFFUSE')
    for a, b in ligacoes:
        nt.links.new(a, b)
    cena.render.engine = motor
    img.pack()
    return img


def criar_projetor(hy, vistas_dir, nome='Projetor'):
    """Copia do Hunyuan com as fotos de referencia projetadas: Frente nas faces
    que olham para -Y, Costas nas que olham para +Y, textura Hunyuan no resto.
    Serve de origem para os bakes das pecas."""
    import os
    import numpy as np
    if nome in bpy.data.objects:
        bpy.data.objects.remove(bpy.data.objects[nome])
    pj = hy.copy(); pj.data = hy.data.copy(); pj.name = nome
    bpy.context.scene.collection.objects.link(pj)
    me = pj.data
    co = np.array([v.co[:] for v in me.vertices])
    xmin, xmax = co[:, 0].min(), co[:, 0].max()
    zmin, zmax = co[:, 2].min(), co[:, 2].max()
    vidx = np.empty(len(me.loops), dtype=np.int64); me.loops.foreach_get('vertex_index', vidx)
    lc = co[vidx]
    base_uv = me.uv_layers[0].name
    mat = bpy.data.materials.new(nome + '_Mat'); mat.use_nodes = True
    nt = mat.node_tree; bsdf = nt.nodes['Principled BSDF']
    bsdf.inputs['Metallic'].default_value = 0.0
    # textura original do Hunyuan
    tex_hy = None
    for slot in hy.material_slots:
        for n in slot.material.node_tree.nodes:
            if n.type == 'TEX_IMAGE' and n.image:
                tex_hy = n.image
    t0 = nt.nodes.new('ShaderNodeTexImage'); t0.image = tex_hy
    uv0 = nt.nodes.new('ShaderNodeUVMap'); uv0.uv_map = base_uv
    nt.links.new(uv0.outputs['UV'], t0.inputs['Vector'])
    atual = t0.outputs['Color']
    geo = nt.nodes.new('ShaderNodeNewGeometry')
    sep = nt.nodes.new('ShaderNodeSeparateXYZ')
    nt.links.new(geo.outputs['Normal'], sep.inputs['Vector'])
    for arq, sinal, uvnome in (('front.png', -1, 'proj_frente'), ('back.png', 1, 'proj_costas')):
        img = bpy.data.images.load(os.path.join(vistas_dir, arq), check_existing=True)
        w, h = img.size
        px = np.array(img.pixels[:], dtype=np.float32).reshape(h, w, 4)
        ys, xs = np.nonzero(px[:, :, 3] > 0.5)
        x0, x1, y0, y1 = xs.min(), xs.max(), ys.min(), ys.max()
        u = (lc[:, 0] - xmin) / (xmax - xmin)
        if sinal > 0:
            u = 1 - u
        v = (lc[:, 2] - zmin) / (zmax - zmin)
        uv = np.stack([(x0 + u * (x1 - x0)) / w, (y0 + v * (y1 - y0)) / h], 1)
        lay = me.uv_layers.new(name=uvnome)
        lay.data.foreach_set('uv', uv.ravel().astype(np.float32))
        ti = nt.nodes.new('ShaderNodeTexImage'); ti.image = img; ti.extension = 'EXTEND'
        un = nt.nodes.new('ShaderNodeUVMap'); un.uv_map = uvnome
        nt.links.new(un.outputs['UV'], ti.inputs['Vector'])
        # peso: quanto a face olha para a camera daquela foto (com transicao suave)
        mr = nt.nodes.new('ShaderNodeMapRange')
        nt.links.new(sep.outputs['Y'], mr.inputs['Value'])
        mr.inputs['From Min'].default_value = 0.25 * -sinal if sinal < 0 else 0.25
        mr.inputs['From Max'].default_value = 0.6 * -sinal if sinal < 0 else 0.6
        if sinal < 0:
            mr.inputs['From Min'].default_value, mr.inputs['From Max'].default_value = -0.25, -0.6
        mul = nt.nodes.new('ShaderNodeMath'); mul.operation = 'MULTIPLY'
        nt.links.new(mr.outputs['Result'], mul.inputs[0]); nt.links.new(ti.outputs['Alpha'], mul.inputs[1])
        mix = nt.nodes.new('ShaderNodeMix'); mix.data_type = 'RGBA'
        nt.links.new(mul.outputs['Value'], mix.inputs['Factor'])
        nt.links.new(atual, mix.inputs['A']); nt.links.new(ti.outputs['Color'], mix.inputs['B'])
        atual = mix.outputs['Result']
    nt.links.new(atual, bsdf.inputs['Base Color'])
    me.materials.clear(); me.materials.append(mat)
    me.uv_layers.active = me.uv_layers[base_uv]
    return pj
