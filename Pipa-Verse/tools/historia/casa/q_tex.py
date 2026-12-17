import bpy, os
ORIGDIR = r"D:\Pipa Verse\Pipa-Verse\cenarios\Mapa Relo City\Vila do Relo"
faltam = [i for i in bpy.data.images if i.source == 'FILE' and not os.path.exists(bpy.path.abspath(i.filepath))]
print("faltando", len(faltam), [i.filepath for i in faltam[:5]])
for i in faltam:
    p = i.filepath
    if p.startswith("//"):
        cand = os.path.normpath(os.path.join(ORIGDIR, p[2:]))
        if os.path.exists(cand): i.filepath = cand; i.reload()
faltam2 = [i for i in bpy.data.images if i.source == 'FILE' and not os.path.exists(bpy.path.abspath(i.filepath))]
if faltam2:
    bpy.ops.file.find_missing_files(directory=r"D:\Pipa Verse\Pipa-Verse\cenarios")
faltam3 = [i.filepath for i in bpy.data.images if i.source == 'FILE' and not os.path.exists(bpy.path.abspath(i.filepath))]
print("ainda faltando", len(faltam3), faltam3[:5])
bpy.ops.wm.save_mainfile()
