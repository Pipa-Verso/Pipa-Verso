# 16/10/2026: o concreto pintado do Poly Haven é verde por baixo da tinta e no Unity o teto da garagem ficou esverdeado.
# Teto (e o tubo da lâmpada, que usava o mesmo material) em branco liso fosco.
import bpy
m = bpy.data.materials.get("Garagem_Teto")
nt = m.node_tree
for n in list(nt.nodes):
    if n.type != "BSDF_PRINCIPLED" and n.type != "OUTPUT_MATERIAL": nt.nodes.remove(n)
b = nt.nodes.get("Principled BSDF")
b.inputs["Base Color"].default_value = (0.93, 0.93, 0.91, 1)
b.inputs["Roughness"].default_value = 0.9
bpy.context.preferences.filepaths.save_version = 0
bpy.ops.wm.save_as_mainfile(filepath=r"D:\Pipa Verse\Pipa-Verse\cenarios\casa_jogador\Casa_G129.blend")
bpy.ops.wm.save_as_mainfile(filepath=r"D:\Pipa Verse\Pipa-Verse\cenarios\casa_jogador\Casa_G129_APROVADO_2026-10-16.blend", copy=True)
print("teto branco; salvo")
