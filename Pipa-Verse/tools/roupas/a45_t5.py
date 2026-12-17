import bpy, sys, importlib; sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/roupas")
import camisa, camiseta, calca, jeans, shorts, bermuda, detalhes, blusa, foto, ali_45 as A
for m in (camisa, camiseta, calca, jeans, shorts, bermuda, detalhes, blusa, foto, A): importlib.reload(m)
for n in ('A5_teste_top', 'A5_teste_saia'):
    o = bpy.data.objects.get(n)
    if o: bpy.data.objects.remove(o, do_unlink=True)
bt = A.top5_montar()
camisa.objeto('A5_teste_top', bt, 'A5_Top', (0.75, 0.45, 0.50, 1))
bs = A.saia5_montar()
camisa.objeto('A5_teste_saia', bs, 'A5_Saia', (0.35, 0.48, 0.70, 1))
for x in bpy.data.collections['Corpo_F'].objects: x.hide_viewport = x.hide_render = x.get('papel') == 'roupa'
for v in ('frente', '34', 'lado', 'costas', 'sola'):
    foto.ver('a45_t5_' + v, ['Corpo_F', 'A5_Top', 'A5_Saia'], v, perto=((0, 0.02, 0.80), 1.4))
foto.ver('a45_t5_z1', ['Corpo_F', 'A5_Top', 'A5_Saia'], '34', perto=((0.03, -0.03, 1.07), 0.18))
