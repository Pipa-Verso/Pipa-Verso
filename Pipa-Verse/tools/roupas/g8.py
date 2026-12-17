import bpy, sys, importlib; sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/roupas")
import foto, texturas; importlib.reload(foto); importlib.reload(texturas)
def mat_tags(o, cores):
    m = bpy.data.materials.get('ver_tags') or bpy.data.materials.new('ver_tags'); m.use_nodes = True; nt = m.node_tree; nt.nodes.clear()
    out = nt.nodes.new('ShaderNodeOutputMaterial'); b = nt.nodes.new('ShaderNodeBsdfPrincipled'); nt.links.new(b.outputs[0], out.inputs[0])
    at = nt.nodes.new('ShaderNodeAttribute'); at.attribute_name = 'peca'; at.attribute_type = 'GEOMETRY'
    r = nt.nodes.new('ShaderNodeValToRGB'); r.color_ramp.interpolation = 'CONSTANT'
    mt = nt.nodes.new('ShaderNodeMath'); mt.operation = 'DIVIDE'; mt.inputs[1].default_value = 16.0
    nt.links.new(at.outputs['Fac'], mt.inputs[0]); nt.links.new(mt.outputs[0], r.inputs[0]); nt.links.new(r.outputs[0], b.inputs['Base Color'])
    el = r.color_ramp.elements; el[0].position = 0.0; el[0].color = cores[0]; el[1].position = 0.999; el[1].color = cores[0]
    for t, c in cores.items():
        if t == 0: continue
        e = el.new((t - 0.5) / 16.0); e.color = c
        e2 = el.new((t + 0.5) / 16.0); e2.color = cores[0]
    b.inputs['Roughness'].default_value = 0.7
    # debrum da gola pintado: tecido a menos de 11 mm da borda, acima de 1 m
    bd = nt.nodes.new('ShaderNodeAttribute'); bd.attribute_name = 'gola'; bd.attribute_type = 'GEOMETRY'
    tc = nt.nodes.new('ShaderNodeTexCoord'); sp = nt.nodes.new('ShaderNodeSeparateXYZ'); nt.links.new(tc.outputs['Object'], sp.inputs[0])
    lt = nt.nodes.new('ShaderNodeMath'); lt.operation = 'LESS_THAN'; lt.inputs[1].default_value = 0.011; nt.links.new(bd.outputs['Fac'], lt.inputs[0])
    gz = nt.nodes.new('ShaderNodeMath'); gz.operation = 'GREATER_THAN'; gz.inputs[1].default_value = 1.0; nt.links.new(sp.outputs['Z'], gz.inputs[0])
    ml = nt.nodes.new('ShaderNodeMath'); ml.operation = 'MULTIPLY'; nt.links.new(lt.outputs[0], ml.inputs[0]); nt.links.new(gz.outputs[0], ml.inputs[1])
    mx = nt.nodes.new('ShaderNodeMix'); mx.data_type = 'RGBA'; nt.links.new(ml.outputs[0], mx.inputs[0]); nt.links.new(r.outputs[0], mx.inputs[6])
    mx.inputs[7].default_value = cores.get(9, cores[0]); nt.links.new(mx.outputs[2], b.inputs['Base Color'])
    m.use_backface_culling = False
    o.data.materials.clear(); o.data.materials.append(m)
o = bpy.data.objects['Blusa_teste']; texturas.atributo_borda(o)
ROSA = (0.80, 0.18, 0.45, 1); PRETO = (0.02, 0.02, 0.025, 1)
mat_tags(o, {0: ROSA, 9: PRETO, 10: ROSA, 11: PRETO})
for vista in ('frente', '34', 'lado', 'costas'):
    foto.ver('g8_' + vista, ['Corpo_F', 'Blusas'], vista, perto=((0, 0, 0.95), 1.15))
foto.ver('g8_manga', ['Corpo_F', 'Blusas'], '34', perto=((0.22, 0.0, 1.05), 0.3))
foto.ver('g8_manga_baixo', ['Corpo_F', 'Blusas'], 'sola', perto=((0.22, 0.03, 1.02), 0.3))
