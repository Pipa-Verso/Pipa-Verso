# correção 30/10: calças com dobras verticais + acúmulo — refaz, assa e fotografa
import bpy, sys, importlib; sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/roupas")
import camisa, calca, jeans, shorts, bermuda, detalhes, texturas as tx, foto, ali_45 as A
for m in (camisa, calca, jeans, shorts, bermuda, detalhes, tx, foto, A): importlib.reload(m)
for n in ('A4_dob', 'A7_dob'):
    o = bpy.data.objects.get(n)
    if o: bpy.data.objects.remove(o, do_unlink=True)
c = bpy.data.collections.get('A4_Teste_dobras')
if c: bpy.data.collections.remove(c)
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
corpo = camisa.corpo_bvh()
for n in ('A4_Calca_Pink', 'A7_Calca_Vermelha'):
    ob = bpy.data.objects[n]; dent = 0; mn = 9
    for v in ob.data.vertices:
        h = corpo.find_nearest(v.co); d = (v.co - h[0]).dot(h[1]); mn = min(mn, d); dent += d < 0
    print(f'{n}: dentro da pele {dent}, menor {mn*1000:.1f} mm')
foto.hdri()
for x in bpy.data.collections['Corpo_F'].objects: x.hide_viewport = x.hide_render = x.get('papel') == 'roupa'
COLS = ('A4_Regata', 'A4_Calca', 'A4_Acessorios', 'A7_Calca')
def so(*nomes):
    for c in COLS:
        for o in bpy.data.collections[c].objects: o.hide_viewport = o.hide_render = o.name not in nomes
T = ['Corpo_F'] + list(COLS)
for tag, nomes in (('pink', ('A4_Regata_Preta', 'A4_Calca_Pink')), ('azul', ('A4_Regata_Branca', 'A4_Calca_Azul')), ('A7', ('A7_Calca_Vermelha',))):
    so(*nomes)
    for v in ('frente', '34', 'lado', 'costas'):
        foto.ver(f'a45_D_{tag}_{v}', T, v, perto=((0, 0.02, 0.45), 2.25))
so('A4_Calca_Pink'); foto.ver('a45_D_pink_barra', T, '34', perto=((0.09, -0.04, 0.12), 0.40))
so('A7_Calca_Vermelha'); foto.ver('a45_D_A7_barra', T, '34', perto=((0.09, -0.04, 0.12), 0.40))
print('FIM')
