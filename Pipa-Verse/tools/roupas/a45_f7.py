# item 7 final: calça cargo paraquedas em 3 cores (vermelha principal; preta e cinza = cópias com outra textura)
import bpy, sys, importlib; sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/roupas")
import camisa, calca, jeans, shorts, bermuda, detalhes, texturas as tx, foto, ali_45 as A
for m in (camisa, calca, jeans, shorts, bermuda, detalhes, tx, foto, A): importlib.reload(m)
for n in ('A7_teste', 'A7_Calca_Vermelha', 'A7_Calca_Preta', 'A7_Calca_Cinza'):
    o = bpy.data.objects.get(n)
    if o: bpy.data.objects.remove(o, do_unlink=True)
C = A.cfgs_texturas()
o = camisa.objeto('A7_Calca_Vermelha', A.cargo_montar(A.CARGO7), 'A7_Calca', (0.6, 0.06, 0.1, 1)); tx.fazer('A7_Calca_Vermelha', C['CARGO7_VERMELHA'])
for nome, k in (('A7_Calca_Preta', 'CARGO7_PRETA'), ('A7_Calca_Cinza', 'CARGO7_CINZA')):
    o2 = o.copy(); o2.data = o.data.copy(); o2.name = o2.data.name = nome; o2.data.materials.clear(); bpy.data.collections['A7_Calca'].objects.link(o2)
    tx.fazer(nome, C[k])
bpy.ops.wm.save_mainfile()
foto.hdri()
for x in bpy.data.collections['Corpo_F'].objects: x.hide_viewport = x.hide_render = x.get('papel') == 'roupa'
for nome in ('A7_Calca_Vermelha', 'A7_Calca_Preta', 'A7_Calca_Cinza'):
    for ob in bpy.data.collections['A7_Calca'].objects: ob.hide_viewport = ob.hide_render = ob.name != nome
    for v in (('frente', '34', 'lado', 'costas') if nome == 'A7_Calca_Vermelha' else ('frente', '34')):
        foto.ver(f'a45_F7_{nome[10:]}_{v}', ['Corpo_F', 'A7_Calca'], v, perto=((0, 0.02, 0.48), 2.3))
for ob in bpy.data.collections['A7_Calca'].objects: ob.hide_viewport = ob.hide_render = ob.name != 'A7_Calca_Vermelha'
foto.ver('a45_F7_cos', ['Corpo_F', 'A7_Calca'], '34', perto=((0.0, -0.05, 0.76), 0.32))
foto.ver('a45_F7_barra', ['Corpo_F', 'A7_Calca'], '34', perto=((0.10, -0.03, 0.10), 0.40))
foto.ver('a45_F7_bolso', ['Corpo_F', 'A7_Calca'], '34', perto=((0.17, -0.02, 0.50), 0.35))
print('FIM')
