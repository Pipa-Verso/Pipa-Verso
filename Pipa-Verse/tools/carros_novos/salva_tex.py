import bpy, os
for nm in ("Image_1.007", "Image_2.007"):
    im = bpy.data.images[nm]
    c = im.copy(); c.scale(1024, 1024)
    c.filepath_raw = os.path.join(r"D:\Pipa Verse\Pipa-Verse\tools\carros_novos\fotos", nm.replace(".", "_") + ".png"); c.file_format = "PNG"; c.save()
    bpy.data.images.remove(c)
print("ok")
