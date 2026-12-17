import bpy, os
D = r"D:\Pipa Verse\Pipa-Verse\tools\gato\fotos"
m = bpy.data.materials["SHD_frip"]
for l in m.node_tree.links:
    if l.from_node.type == 'TEX_IMAGE': print(l.from_node.image.name, l.from_node.image.colorspace_settings.name, "->", l.to_node.type, l.to_node.name, l.to_socket.name)
for n in m.node_tree.nodes: print("no", n.type, n.name)
for nm in ("Image_0", "Image_1", "Image_2", "Image_3"):
    im = bpy.data.images[nm]; c = im.copy(); c.scale(512, 512); c.filepath_raw = os.path.join(D, f"tex_{nm}.png"); c.file_format = 'PNG'; c.save(); bpy.data.images.remove(c)
