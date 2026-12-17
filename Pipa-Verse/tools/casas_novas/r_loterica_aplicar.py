import bpy
m = bpy.data.materials["Loterica_Textura"]
im = bpy.data.images.load(r"D:\Pipa Verse\Pipa-Verse\cenarios\Casas\variantes\Loterica_Textura_ficticia.png", check_existing=True)
im.pack()
for n in m.node_tree.nodes:
    if n.type == 'TEX_IMAGE': n.image = im
print("ok", im.name)
