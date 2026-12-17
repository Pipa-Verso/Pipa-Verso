import bpy, sys, importlib; sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/roupas")
import pesos, poses, preparar, ali_pesos as AP
for m in (pesos, poses, preparar, AP): importlib.reload(m)
b = 'A8_Legging_flare_rosa'
o = bpy.data.objects[b]
for m in list(o.modifiers): o.modifiers.remove(m)
o.parent = None; o.matrix_world.identity()
print('RASGO', AP.separar_pernas_costuradas(o, zmax=0.60, faixa=0.03))
AP.rodar([b])
for v in AP.LOTE2[b]:
    old = bpy.data.objects[v]
    for m in list(old.modifiers): old.modifiers.remove(m)
    AP.variante(b, v); print('VARIANTE', v)
bpy.ops.wm.save_mainfile(); print('SALVO')
