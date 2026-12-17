# conferência dos conjuntos: blusa + short com as cores por tag e o debrum pintado (atributo 'debrum')
import bpy, sys, importlib; sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/roupas")
import foto, camisa, calca, jeans, bermuda, shorts; [importlib.reload(m) for m in (foto, camisa, calca, jeans, bermuda, shorts)]
def mat_tags(o, cores, larg):
    m = bpy.data.materials.get('ver_' + o.name) or bpy.data.materials.new('ver_' + o.name); m.use_nodes = True; nt = m.node_tree; nt.nodes.clear()
    out = nt.nodes.new('ShaderNodeOutputMaterial'); b = nt.nodes.new('ShaderNodeBsdfPrincipled'); nt.links.new(b.outputs[0], out.inputs[0])
    at = nt.nodes.new('ShaderNodeAttribute'); at.attribute_name = 'peca'; at.attribute_type = 'GEOMETRY'
    r = nt.nodes.new('ShaderNodeValToRGB'); r.color_ramp.interpolation = 'CONSTANT'
    mt = nt.nodes.new('ShaderNodeMath'); mt.operation = 'DIVIDE'; mt.inputs[1].default_value = 16.0
    nt.links.new(at.outputs['Fac'], mt.inputs[0]); nt.links.new(mt.outputs[0], r.inputs[0])
    el = r.color_ramp.elements; el[0].position = 0.0; el[0].color = cores[0]; el[1].position = 0.999; el[1].color = cores[0]
    for t, c in cores.items():
        if t == 0: continue
        e = el.new((t - 0.5) / 16.0); e.color = c; e2 = el.new((t + 0.5) / 16.0); e2.color = cores[0]
    bd = nt.nodes.new('ShaderNodeAttribute'); bd.attribute_name = 'debrum'; bd.attribute_type = 'GEOMETRY'
    lt = nt.nodes.new('ShaderNodeMath'); lt.operation = 'LESS_THAN'; lt.inputs[1].default_value = larg; nt.links.new(bd.outputs['Fac'], lt.inputs[0])
    mx = nt.nodes.new('ShaderNodeMix'); mx.data_type = 'RGBA'; nt.links.new(lt.outputs[0], mx.inputs[0]); nt.links.new(r.outputs[0], mx.inputs[6])
    mx.inputs[7].default_value = cores[9]; nt.links.new(mx.outputs[2], b.inputs['Base Color'])
    b.inputs['Roughness'].default_value = 0.7; m.use_backface_culling = False
    o.data.materials.clear(); o.data.materials.append(m)
ROSA = (0.80, 0.18, 0.45, 1); PRETO = (0.02, 0.02, 0.025, 1)
if 'novo' in sys.argv or not bpy.data.objects.get('Short_teste'):
    bm = shorts.montar(); o = camisa.objeto('Short_teste', bm, 'Shorts', ROSA); bm.free()
    print('tri short', sum(len(p.vertices) - 2 for p in o.data.polygons))
mat_tags(bpy.data.objects['Short_teste'], {0: ROSA, 3: PRETO, 9: PRETO}, 0.006)
if bpy.data.objects.get('Blusa_teste'): mat_tags(bpy.data.objects['Blusa_teste'], {0: ROSA, 9: PRETO, 10: ROSA, 11: PRETO}, 0.011)
for x in bpy.data.collections['Corpo_F'].objects: x.hide_viewport = x.get('papel') == 'roupa'
for vista in ('frente', '34', 'lado', 'costas'):
    foto.ver('g13_' + vista, ['Corpo_F', 'Shorts'], vista, perto=((0, 0, 0.72), 0.75))
foto.ver('g13_conj', ['Corpo_F', 'Shorts', 'Blusas'], '34', perto=((0, 0, 0.92), 1.2))
bpy.ops.wm.save_mainfile()
