import bpy
ref = r"D:\Pipa Verse\Pipa-Verse\cenarios\novo_mapa\02_correcoes_0310.blend"
with bpy.data.libraries.load(ref, link=False) as (src, dst):
    dst.meshes = ["EscadaMao_4089"]
me = dst.meshes[0]; me.name = "EscadaMao_ref"
bib = bpy.data.collections["Biblioteca_ref"]
ob = bpy.data.objects.new("Ref_EscadaMao_4089", me); bib.objects.link(ob)
print("ok", me.name, len(me.vertices))
