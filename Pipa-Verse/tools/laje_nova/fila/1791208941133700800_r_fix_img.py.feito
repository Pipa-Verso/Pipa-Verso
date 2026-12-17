import bpy, os
for im in bpy.data.images:
    if "PipaVerse-Unity63" in im.filepath and not os.path.exists(im.filepath):
        novo = im.filepath.replace(r"\Pipa Verse\PipaVerse-Unity63", r"\Pipa Verse\Pipa-Verse\PipaVerse-Unity63")
        im.filepath = novo; im.reload(); print(im.name, os.path.exists(novo))
bpy.ops.wm.save_mainfile()
