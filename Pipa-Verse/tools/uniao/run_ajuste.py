import bpy, time, os
from mathutils import Vector
t0 = time.time()
# 1) morro da Laje Nova + árvores em cima dele
bpy.context.view_layer.update()
morro = [o for o in bpy.data.objects if o.library is None and o.name.split(".")[0] == "Morro_Norte"]
arv = []
for o in bpy.data.collections["LN_Vegetacao"].all_objects:
    w = o.matrix_world.translation
    if -136 <= w.x <= 116 and 361 <= w.y <= 421 and w.z > 11.5: arv.append(o)
print("Laje: morro", [o.name for o in morro], "árvores em cima:", len(arv))
bpy.data.batch_remove(ids=morro + arv)
# 2) terreno: morro em volta, chão plano nos bairros; árvores no morro
ETAPAS = ["terreno", "ruas", "arvores_morro"]
exec(compile(open("D:/Pipa Verse/Pipa-Verse/tools/uniao/terreno_ruas.py", encoding="utf-8").read(), "terreno_ruas.py", "exec"))
bpy.context.preferences.filepaths.file_preview_type = 'NONE'; bpy.ops.wm.save_mainfile(); print("salvo (%.0fs)" % (time.time() - t0))
