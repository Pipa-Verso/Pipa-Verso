import bpy, sys, importlib; sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/roupas")
import camisa, calca, jeans, shorts, bermuda, detalhes, texturas as tx, foto, ali_45 as A
for m in (camisa, calca, jeans, shorts, bermuda, detalhes, tx, foto, A): importlib.reload(m)
for n in ('A4_teste_calca', 'A4_Calca_Pink', 'A4_Calca_Azul'):
    o = bpy.data.objects.get(n)
    if o: bpy.data.objects.remove(o, do_unlink=True)
bm = A.cargo_montar()
o = camisa.objeto('A4_Calca_Pink', bm, 'A4_Calca', (0.80, 0.08, 0.40, 1))
print(len(o.data.vertices), 'verts', len(o.data.polygons), 'faces')
C = A.cfgs_texturas()
tx.fazer('A4_Calca_Pink', C['CALCA_PINK'])
o2 = o.copy(); o2.data = o.data.copy(); o2.name = o2.data.name = 'A4_Calca_Azul'; o2.data.materials.clear(); bpy.data.collections['A4_Calca'].objects.link(o2)
tx.fazer('A4_Calca_Azul', C['CALCA_AZUL'])
bpy.ops.wm.save_mainfile()
foto.hdri()
for x in bpy.data.collections['Corpo_F'].objects: x.hide_viewport = x.hide_render = x.get('papel') == 'roupa'
bpy.data.objects['A4_Regata_Branca'].hide_viewport = True; o2.hide_viewport = True
for v in ('frente', '34', 'lado', 'costas'):
    foto.ver('a45_f4c_' + v, ['Corpo_F', 'A4_Regata', 'A4_Calca'], v, perto=((0, 0.02, 0.72), 2.1))
foto.ver('a45_f4c_barra', ['Corpo_F', 'A4_Regata', 'A4_Calca'], '34', perto=((0.08, -0.05, 0.12), 0.45))
foto.ver('a45_f4c_cos', ['Corpo_F', 'A4_Regata', 'A4_Calca'], '34', perto=((0.05, -0.05, 0.80), 0.35))
