import bpy, sys, importlib; sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/roupas")
import camisa, texturas as tx, foto, ali_45 as A
for m in (camisa, tx, foto, A): importlib.reload(m)
C = A.cfgs_texturas()
tx.fazer('A5_Top_Xadrez', C['TOP5'])
for n in ('A5_Polainas', 'A4_Luvas_Pretas', 'A4_Luvas_Brancas'):
    o = bpy.data.objects.get(n)
    if o: bpy.data.objects.remove(o, do_unlink=True)
camisa.objeto('A5_Polainas', A.polainas(), 'A5_Acessorios', (0.45, 0.04, 0.08, 1)); tx.fazer('A5_Polainas', C['POLAINA'])
o = camisa.objeto('A4_Luvas_Pretas', A.luvas(), 'A4_Acessorios', (0.05, 0.05, 0.05, 1)); tx.fazer('A4_Luvas_Pretas', C['LUVA_PRETA'])
o2 = o.copy(); o2.data = o.data.copy(); o2.name = o2.data.name = 'A4_Luvas_Brancas'; o2.data.materials.clear(); bpy.data.collections['A4_Acessorios'].objects.link(o2)
tx.fazer('A4_Luvas_Brancas', C['LUVA_BRANCA'])
bpy.ops.wm.save_mainfile()
foto.hdri()
for x in bpy.data.collections['Corpo_F'].objects: x.hide_viewport = x.hide_render = x.get('papel') == 'roupa'
o2.hide_viewport = True
foto.ver('a45_F5_polaina', ['Corpo_F', 'A5_Acessorios'], '34', perto=((0.02, -0.02, 0.20), 0.50))
foto.ver('a45_F5_costas2', ['Corpo_F', 'A5_Top'], 'costas', perto=((0, 0.05, 1.02), 0.40))
foto.ver('a45_F4_luva', ['Corpo_F', 'A4_Acessorios'], '34', perto=((0.42, -0.02, 0.94), 0.35))
print('FIM')
