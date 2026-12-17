import bpy, sys, importlib; sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/roupas")
import camisa, camiseta, foto, texturas as tx, ali_45 as A
for m in (camisa, camiseta, foto, tx, A): importlib.reload(m)
for n in ('A4_teste_int', 'A4_teste_ext'):
    o = bpy.data.objects.get(n)
    if o: bpy.data.objects.remove(o, do_unlink=True)
o = A.regata_final('A4_Regata_Preta')
print(len(o.data.vertices), 'verts', len(o.data.polygons), 'faces')
C = A.cfgs_texturas()
tx.fazer('A4_Regata_Preta', C['REG_PRETA'])
bpy.ops.wm.save_mainfile()
