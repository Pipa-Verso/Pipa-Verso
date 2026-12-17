import bpy, sys, importlib; sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/roupas")
import camisa, camiseta, calca, jeans, shorts, bermuda, detalhes, blusa, foto, ali_45 as A
for m in (camisa, camiseta, calca, jeans, shorts, bermuda, detalhes, blusa, foto, A): importlib.reload(m)
for n in ('A5_teste_saia', 'A4_teste_luvas', 'A5_teste_polainas', 'A5_teste_cinto'):
    o = bpy.data.objects.get(n)
    if o: bpy.data.objects.remove(o, do_unlink=True)
camisa.objeto('A5_teste_saia', A.saia5_montar(), 'A5_Saia', (0.35, 0.48, 0.70, 1))
camisa.objeto('A4_teste_luvas', A.luvas(), 'A4_Acessorios', (0.05, 0.05, 0.05, 1))
camisa.objeto('A5_teste_polainas', A.polainas(), 'A5_Acessorios', (0.45, 0.04, 0.08, 1))
camisa.objeto('A5_teste_cinto', A.cinto5(), 'A5_Acessorios', (0.85, 0.05, 0.06, 1))
for x in bpy.data.collections['Corpo_F'].objects: x.hide_viewport = x.hide_render = x.get('papel') == 'roupa'
foto.ver('a45_ac1_luva', ['Corpo_F', 'A4_Acessorios'], 'frente', perto=((0.40, -0.02, 0.95), 0.40))
foto.ver('a45_ac1_luva2', ['Corpo_F', 'A4_Acessorios'], '34c', perto=((0.45, 0.02, 0.92), 0.25))
foto.ver('a45_ac1_c5', ['Corpo_F', 'A5_Top', 'A5_Saia', 'A5_Acessorios'], 'frente', perto=((0, 0.02, 0.62), 1.5))
foto.ver('a45_ac1_c5l', ['Corpo_F', 'A5_Top', 'A5_Saia', 'A5_Acessorios'], '34', perto=((0, 0.02, 0.62), 1.5))
foto.ver('a45_ac1_pol', ['Corpo_F', 'A5_Acessorios'], '34', perto=((0.03, 0.0, 0.20), 0.45))
foto.ver('a45_ac1_no', ['Corpo_F', 'A5_Saia', 'A5_Acessorios'], '34', perto=((-0.05, -0.06, 0.78), 0.25))
