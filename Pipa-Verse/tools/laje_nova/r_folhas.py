import bpy, sys
sys.path.insert(0, r"D:\Pipa Verse\Pipa-Verse\tools\laje_nova")
from ln_base import srgb
for n, cor in (("mata_folha_A", "5f9e34"), ("mata_folha_B", "4a8a2a")):
    m = bpy.data.materials[n]; nt = m.node_tree
    b = [x for x in nt.nodes if x.type == 'BSDF_PRINCIPLED'][0]; tx = [x for x in nt.nodes if x.type == 'TEX_IMAGE'][0]
    for l in list(b.inputs["Base Color"].links): nt.links.remove(l)
    mx = nt.nodes.new("ShaderNodeMix"); mx.data_type = 'RGBA'; mx.blend_type = 'MULTIPLY'; mx.inputs[0].default_value = 0.35
    mx.inputs[6].default_value = (*srgb(cor), 1); nt.links.new(tx.outputs["Color"], mx.inputs[7])
    # textura escura: usa só a luminância como variação suave
    nt.links.new(mx.outputs[2], b.inputs["Base Color"])
    mx.inputs[0].default_value = 0.0
    m.diffuse_color = (*srgb(cor), 1)
bpy.ops.wm.save_mainfile()
