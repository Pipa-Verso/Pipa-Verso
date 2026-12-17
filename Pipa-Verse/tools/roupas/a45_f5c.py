import bpy, sys, importlib; sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/roupas")
import camisa, texturas as tx, foto, ali_45 as A
for m in (camisa, tx, foto, A): importlib.reload(m)
C = A.cfgs_texturas()
o = bpy.data.objects.get('A5_Polainas')
if o: bpy.data.objects.remove(o, do_unlink=True)
camisa.objeto('A5_Polainas', A.polainas(), 'A5_Acessorios', (0.45, 0.04, 0.08, 1)); tx.fazer('A5_Polainas', C['POLAINA'])
bpy.ops.wm.save_mainfile()
for x in bpy.data.collections['Corpo_F'].objects: x.hide_viewport = x.hide_render = x.get('papel') == 'roupa'
foto.ver('a45_F5_polaina', ['Corpo_F', 'A5_Acessorios'], '34', perto=((0.02, -0.02, 0.20), 0.50))
foto.ver('a45_F5_polaina2', ['Corpo_F', 'A5_Acessorios'], 'frente', perto=((0.0, -0.02, 0.20), 0.50))
print('FIM')
