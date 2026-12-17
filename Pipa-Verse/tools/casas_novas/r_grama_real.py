# 18/10: grama realista (ambientCG Grass004, foto escaneada, CC0) no gramado da mansão B; tile de ~2,5 m no mundo.
import bpy, os, bmesh
from mathutils import Vector
R = r"D:\Pipa Verse\Pipa-Verse"; T = os.path.join(R, "Texturas gratuitas", "grama")
o = bpy.data.objects["Praca_Casa2_Material.004"]; me = o.data
# tamanho no mundo de 1 unidade de UV (média pelas faces)
uv = me.uv_layers.active.data; mw = o.matrix_world; razoes = []
for p in me.polygons:
    if p.area < 0.01: continue
    l = list(p.loop_indices); a, b = l[0], l[1]
    dw = (mw @ me.vertices[me.loops[b].vertex_index].co - mw @ me.vertices[me.loops[a].vertex_index].co).length
    du = (Vector(uv[b].uv) - Vector(uv[a].uv)).length
    if du > 1e-6: razoes.append(dw / du)
razoes.sort(); m_por_uv = razoes[len(razoes)//2]; print("metros por unidade UV (mediana)", round(m_por_uv, 2), "faces", len(me.polygons))
TILE = 2.5
mat = bpy.data.materials["Grama_mansao_verde"]; mat.name = "Grama_mansao_real"
nt = mat.node_tree; nt.nodes.clear()
out = nt.nodes.new('ShaderNodeOutputMaterial'); p = nt.nodes.new('ShaderNodeBsdfPrincipled')
nt.links.new(p.outputs[0], out.inputs[0])
tc = nt.nodes.new('ShaderNodeTexCoord'); mp = nt.nodes.new('ShaderNodeMapping'); s = m_por_uv / TILE
mp.inputs['Scale'].default_value = (s, s, 1); nt.links.new(tc.outputs['UV'], mp.inputs['Vector'])
def img(arq, cs):
    n = nt.nodes.new('ShaderNodeTexImage'); n.image = bpy.data.images.load(os.path.join(T, arq), check_existing=True)
    n.image.colorspace_settings.name = cs; nt.links.new(mp.outputs[0], n.inputs[0]); return n
cor = img("grama_cor.jpg", 'sRGB'); ao = img("grama_ao.jpg", 'Non-Color')
mix = nt.nodes.new('ShaderNodeMix'); mix.data_type = 'RGBA'; mix.blend_type = 'MULTIPLY'; mix.inputs['Factor'].default_value = 0.6
nt.links.new(cor.outputs['Color'], mix.inputs[6]); nt.links.new(ao.outputs['Color'], mix.inputs[7]); nt.links.new(mix.outputs[2], p.inputs['Base Color'])
rug = img("grama_rugosidade.jpg", 'Non-Color'); nt.links.new(rug.outputs['Color'], p.inputs['Roughness'])
nor = img("grama_normal.jpg", 'Non-Color'); nm = nt.nodes.new('ShaderNodeNormalMap'); nm.inputs['Strength'].default_value = 1.0
nt.links.new(nor.outputs['Color'], nm.inputs['Color']); nt.links.new(nm.outputs[0], p.inputs['Normal'])
p.inputs['Metallic'].default_value = 0; p.inputs['Specular IOR Level'].default_value = 0.3
print("escala UV", round(s, 2))
