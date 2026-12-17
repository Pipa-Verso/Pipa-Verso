# as imagens vieram com caminho relativo ao Vila do Relo.blend; passam a apontar para lá com caminho absoluto
import bpy, os
BASE = r"D:\Pipa Verse\Pipa-Verse\cenarios\Mapa Relo City\Vila do Relo"
faltam = 0
for im in bpy.data.images:
    if not im.filepath or im.packed_file: continue
    p = im.filepath
    if p.startswith("//"):
        absp = os.path.normpath(os.path.join(BASE, p[2:]))
        im.filepath = absp
    if not os.path.exists(bpy.path.abspath(im.filepath)):
        faltam += 1; print("falta", im.name, im.filepath)
    else:
        im.reload()
print("faltando:", faltam)
bpy.ops.wm.save_mainfile()
