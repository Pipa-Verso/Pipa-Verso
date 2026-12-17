import bpy, os
TEX = r"D:\Pipa Verse\Pipa-Verse\PipaVerse-Unity63\Assets\PipaVerse\Texturas"
for im in bpy.data.images:
    if im.filepath and not os.path.exists(bpy.path.abspath(im.filepath)):
        n = os.path.join(TEX, os.path.basename(im.filepath))
        if os.path.exists(n): im.filepath = n; im.reload(); print("ok", im.name)
        else: print("ainda falta", im.name)
bpy.ops.wm.save_mainfile()
