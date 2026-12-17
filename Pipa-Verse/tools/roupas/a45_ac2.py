import bpy, sys, importlib; sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/roupas")
import camisa, camiseta, calca, jeans, shorts, bermuda, detalhes, blusa, foto, ali_45 as A
for m in (camisa, camiseta, calca, jeans, shorts, bermuda, detalhes, blusa, foto, A): importlib.reload(m)
for n in ('A5_teste_polainas', 'A5_teste_cinto', 'A5_teste_lenco'):
    o = bpy.data.objects.get(n)
    if o: bpy.data.objects.remove(o, do_unlink=True)
camisa.objeto('A5_teste_polainas', A.polainas(), 'A5_Acessorios', (0.45, 0.04, 0.08, 1))
camisa.objeto('A5_teste_cinto', A.cinto5(), 'A5_Acessorios', (0.85, 0.05, 0.06, 1))
camisa.objeto('A5_teste_lenco', A.lenco5(), 'A5_Acessorios', (0.55, 0.05, 0.06, 1))
for x in bpy.data.collections['Corpo_F'].objects: x.hide_viewport = x.hide_render = x.get('papel') == 'roupa'
foto.ver('a45_ac2_pol', ['Corpo_F', 'A5_Acessorios'], 'frente', perto=((0.0, 0.0, 0.20), 0.45))
foto.ver('a45_ac2_no', ['Corpo_F', 'A5_Saia', 'A5_Acessorios'], '34', perto=((-0.05, -0.06, 0.74), 0.30))
foto.ver('a45_ac2_l1', ['Corpo_F', 'A5_Acessorios'], '34', perto=((0.0, 0.0, 1.38), 0.40))
foto.ver('a45_ac2_l2', ['Corpo_F', 'A5_Acessorios'], 'costas', perto=((0.0, 0.05, 1.36), 0.40))
foto.ver('a45_ac2_l3', ['Corpo_F', 'A5_Acessorios'], 'lado', perto=((0.0, 0.02, 1.36), 0.40))
foto.ver('a45_ac2_l4', ['Corpo_F', 'A5_Acessorios'], 'frente', perto=((0.0, 0.0, 1.36), 0.40))
