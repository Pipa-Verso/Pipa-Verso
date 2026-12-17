# correção 30/10: dobras verticais + acúmulo na barra — geometria e fotos rápidas (sem assar) para conferir
import bpy, sys, importlib; sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/roupas")
import camisa, calca, jeans, shorts, bermuda, detalhes, foto, ali_45 as A
for m in (camisa, calca, jeans, shorts, bermuda, detalhes, foto, A): importlib.reload(m)
for n in ('A4_dob', 'A7_dob'):
    o = bpy.data.objects.get(n)
    if o: bpy.data.objects.remove(o, do_unlink=True)
col = bpy.data.collections.get('A4_Teste_dobras')
camisa.objeto('A4_dob', A.cargo_montar(A.CARGO), 'A4_Teste_dobras', (0.85, 0.10, 0.45, 1))
camisa.objeto('A7_dob', A.cargo_montar(A.CARGO7), 'A4_Teste_dobras', (0.70, 0.08, 0.10, 1))
bpy.data.objects['A7_dob'].location.x = 0.6
for x in bpy.data.collections['Corpo_F'].objects: x.hide_viewport = x.hide_render = x.get('papel') == 'roupa'
foto.ver('a45_dob_frente', ['A4_Teste_dobras'], 'frente', perto=((0.3, 0.02, 0.38), 1.9))
foto.ver('a45_dob_34', ['A4_Teste_dobras'], '34', perto=((0.3, 0.02, 0.38), 1.9))
bpy.data.objects['A7_dob'].location.x = 0.0
