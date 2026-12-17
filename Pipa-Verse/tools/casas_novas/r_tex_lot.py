import bpy
m = bpy.data.materials["Loterica_Textura"]
for n in m.node_tree.nodes:
    if n.type == 'TEX_IMAGE':
        im = n.image; print(im.name, im.size[:])
        c = im.copy(); c.filepath_raw = r"D:\Pipa Verse\Pipa-Verse\tools\casas_novas\mats\loterica_atlas.png"; c.file_format = 'PNG'; c.save(); bpy.data.images.remove(c)
