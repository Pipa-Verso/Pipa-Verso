# põe a arte própria (etiqueta POLÍCIA e escudo) nos materiais de visualização das peças 6 do policial,
# mapeada pelas coordenadas do objeto (as mesmas usadas para desenhar a arte)
import bpy
ARTE = r"D:/Pipa Verse/Pipa-Verse/Roupas/tex/arte/"
def material(nome, img, x0, w, z0, h):
    m = bpy.data.materials.get(nome) or bpy.data.materials.new(nome); m.use_nodes = True; nt = m.node_tree
    for n in list(nt.nodes):
        if n.type != 'OUTPUT_MATERIAL': nt.nodes.remove(n)
    out = nt.nodes['Material Output']; b = nt.nodes.new('ShaderNodeBsdfPrincipled'); b.inputs['Roughness'].default_value = 0.7
    tc = nt.nodes.new('ShaderNodeTexCoord'); sep = nt.nodes.new('ShaderNodeSeparateXYZ'); comb = nt.nodes.new('ShaderNodeCombineXYZ')
    mu = nt.nodes.new('ShaderNodeMapRange'); mv = nt.nodes.new('ShaderNodeMapRange')
    for mr, a, l in ((mu, x0, w), (mv, z0, h)):
        mr.inputs['From Min'].default_value = a; mr.inputs['From Max'].default_value = a + l; mr.clamp = True
    tx = nt.nodes.new('ShaderNodeTexImage'); tx.image = bpy.data.images.load(ARTE + img, check_existing=True); tx.image.reload()
    tx.extension = 'EXTEND'
    nt.links.new(tc.outputs['Object'], sep.inputs[0]); nt.links.new(sep.outputs['X'], mu.inputs['Value']); nt.links.new(sep.outputs['Z'], mv.inputs['Value'])
    nt.links.new(mu.outputs['Result'], comb.inputs['X']); nt.links.new(mv.outputs['Result'], comb.inputs['Y'])
    nt.links.new(comb.outputs[0], tx.inputs['Vector']); nt.links.new(tx.outputs['Color'], b.inputs['Base Color'])
    nt.links.new(b.outputs[0], out.inputs['Surface']); m.use_backface_culling = False
    return m
cam = bpy.data.objects['Camisa_policial']; me = cam.data
i = [k for k, m in enumerate(me.materials) if m and m.name == 'ver_pol_6']
if i: me.materials[i[0]] = material('ver_pol_6_arte', 'etiqueta_police.png', -0.100, 0.067, 1.022, 0.037)
bo = bpy.data.objects['Bone_policial']
if len(bo.data.materials) > 1: bo.data.materials[1] = material('ver_polb_6_arte', 'escudo_police.png', -0.030, 0.060, 1.436, 0.058)
print('arte aplicada', i, len(bo.data.materials))
