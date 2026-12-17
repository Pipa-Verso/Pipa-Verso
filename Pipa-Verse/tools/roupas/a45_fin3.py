import bpy, sys, importlib; sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/roupas")
import camisa, calca, jeans, shorts, bermuda, detalhes, texturas as tx, foto, ali_45 as A
for m in (camisa, calca, jeans, shorts, bermuda, detalhes, tx, foto, A): importlib.reload(m)
C = A.cfgs_texturas()
def novo(nome, bm, col, cfg, copias=()):
    for n in (nome,) + tuple(c[0] for c in copias):
        o = bpy.data.objects.get(n)
        if o: bpy.data.objects.remove(o, do_unlink=True)
    o = camisa.objeto(nome, bm, col, (0.5, 0.5, 0.5, 1)); tx.fazer(nome, cfg)
    for n2, cfg2 in copias:
        o2 = o.copy(); o2.data = o.data.copy(); o2.name = o2.data.name = n2; o2.data.materials.clear(); bpy.data.collections[col].objects.link(o2)
        tx.fazer(n2, cfg2)
    bpy.ops.wm.save_mainfile()
novo('A4_Calca_Pink', A.cargo_montar(A.CARGO), 'A4_Calca', C['CALCA_PINK'], [('A4_Calca_Azul', C['CALCA_AZUL'])])
novo('A7_Calca_Vermelha', A.cargo_montar(A.CARGO7), 'A7_Calca', C['CARGO7_VERMELHA'], [('A7_Calca_Preta', C['CARGO7_PRETA']), ('A7_Calca_Cinza', C['CARGO7_CINZA'])])
foto.hdri()
for x in bpy.data.collections['Corpo_F'].objects: x.hide_viewport = x.hide_render = x.get('papel') == 'roupa'
for c in ('A4_Calca', 'A7_Calca'):
    for ob in bpy.data.collections[c].objects: ob.hide_viewport = ob.hide_render = ob.name not in ('A4_Calca_Pink', 'A7_Calca_Vermelha')
foto.ver('a45_FIM4_barra', ['Corpo_F', 'A4_Calca'], '34', perto=((0.09, -0.04, 0.10), 0.40))
foto.ver('a45_FIM4_barra2', ['Corpo_F', 'A4_Calca'], 'frente', perto=((0.06, -0.04, 0.10), 0.30))
foto.ver('a45_FIM7_barra', ['Corpo_F', 'A7_Calca'], '34', perto=((0.10, -0.03, 0.10), 0.40))
foto.ver('a45_FIM7_aba', ['Corpo_F', 'A7_Calca'], 'frente', perto=((0.03, -0.06, 0.08), 0.16))
for v in ('frente', '34'):
    foto.ver('a45_FIM4c_' + v, ['Corpo_F', 'A4_Calca'], v, perto=((0, 0.02, 0.48), 2.3))
    foto.ver('a45_FIM7c_' + v, ['Corpo_F', 'A7_Calca'], v, perto=((0, 0.02, 0.48), 2.3))
print('FIM')
