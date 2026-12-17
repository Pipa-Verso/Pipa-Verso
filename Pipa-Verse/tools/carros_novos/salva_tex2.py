import bpy, os
for nm in ("Image_0.013", "Image_1.013"):
    im = bpy.data.images[nm]; print(nm, im.size[:])
    c = im.copy(); c.scale(min(1024, im.size[0]), min(1024, im.size[1]))
    c.filepath_raw = os.path.join(r"D:\Pipa Verse\Pipa-Verse\tools\carros_novos\fotos", nm.replace(".", "_") + ".png"); c.file_format = "PNG"; c.save(); bpy.data.images.remove(c)
