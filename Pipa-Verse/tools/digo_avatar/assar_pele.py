# Passo D (20/10/2026): texturas da pele/olhos do Digo novo copiadas (bake) do Digo atual, nos UVs do Genies.
# Cor (difusa) + normal (detalhe da malha de 424 mil vértices) + rótulo (para trocar roupa/cabelo debaixo por pele).
import bpy, numpy as np, os
D = r"D:/Pipa Verse/Pipa-Verse/tools/digo_avatar/"
TEX = D + "texturas/"; os.makedirs(TEX, exist_ok=True)
cena = bpy.context.scene
cena.render.engine = 'CYCLES'
try:
    prefs = bpy.context.preferences.addons['cycles'].preferences
    prefs.compute_device_type = 'OPTIX'; prefs.get_devices()
    for d in prefs.devices: d.use = True
    cena.cycles.device = 'GPU'
except Exception as e:
    print('gpu', e)
cena.cycles.samples = 4
cena.render.bake.use_selected_to_active = True
cena.render.bake.cage_extrusion = 0.03
cena.render.bake.max_ray_distance = 0.06
cena.render.bake.margin = 8
src = bpy.data.objects['Digo_novo_malha']
mat_src = src.material_slots[0].material
nt = mat_src.node_tree
saida_orig = [n for n in nt.nodes if n.type == 'OUTPUT_MATERIAL' and n.is_active_output][0]
# saída temporária: rótulos (cor por vértice) como emissão
at = nt.nodes.new('ShaderNodeVertexColor'); at.layer_name = 'Rotulo_cor'
em = nt.nodes.new('ShaderNodeEmission'); nt.links.new(at.outputs['Color'], em.inputs['Color'])
out_rot = nt.nodes.new('ShaderNodeOutputMaterial'); nt.links.new(em.outputs[0], out_rot.inputs['Surface'])

ALVOS = [('D_rosto', 'pele_rosto', 2048), ('D_corpo', 'pele_corpo', 2048), ('D_olhoE', 'olhoE', 1024), ('D_olhoD', 'olhoD', 1024)]


def material_alvo(ob, base):
    m = bpy.data.materials.get('M_' + base) or bpy.data.materials.new('M_' + base)
    m.use_nodes = True
    ob.data.materials.clear(); ob.data.materials.append(m)
    return m


def img(nome, res, cor=(0, 0, 0, 1), dado=False):
    im = bpy.data.images.get(nome)
    if im is None or im.size[0] != res:
        if im: bpy.data.images.remove(im)
        im = bpy.data.images.new(nome, res, res, alpha=False, float_buffer=False, is_data=dado)
    im.generated_color = cor
    return im


def assar(ob, im, tipo, filtro=None):
    m = ob.data.materials[0]; n = m.node_tree.nodes
    tn = n.get('ALVO') or n.new('ShaderNodeTexImage'); tn.name = 'ALVO'; tn.image = im
    n.active = tn; tn.select = True
    for o in bpy.context.view_layer.objects: o.select_set(False)
    src.hide_set(False); ob.hide_set(False)
    src.select_set(True); ob.select_set(True); bpy.context.view_layer.objects.active = ob
    kw = {'type': tipo}
    if filtro: kw['pass_filter'] = filtro
    bpy.ops.object.bake(**kw)


import time
for nome, base, res in ALVOS:
    t = time.time()
    ob = bpy.data.objects[nome]
    material_alvo(ob, base)
    # cor
    nt.nodes.active = saida_orig; saida_orig.is_active_output = True
    im_c = img(base + '_cor', res); assar(ob, im_c, 'DIFFUSE', {'COLOR'})
    im_n = img(base + '_normal', res, (0.5, 0.5, 1, 1), True); assar(ob, im_n, 'NORMAL')
    # rótulos
    out_rot.is_active_output = True
    im_r = img(base + '_rotulo', res); assar(ob, im_r, 'EMIT')
    saida_orig.is_active_output = True
    for im in (im_c, im_n, im_r):
        im.filepath_raw = TEX + im.name + '.png'; im.file_format = 'PNG'; im.save()
    print(nome, 'assado em', round(time.time() - t, 1), 's')
nt.nodes.remove(out_rot); nt.nodes.remove(em); nt.nodes.remove(at)
saida_orig.is_active_output = True
print('fim')
