# refaz (com as correções da barra, das luvas e do cordão do top) e assa de novo
import bpy, sys, importlib; sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/roupas")
import camisa, camiseta, calca, jeans, shorts, bermuda, detalhes, blusa, texturas as tx, ali_45 as A
for m in (camisa, camiseta, calca, jeans, shorts, bermuda, detalhes, blusa, tx, A): importlib.reload(m)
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
novo('A5_Top_Xadrez', A.top5_montar(), 'A5_Top', C['TOP5'])
novo('A4_Luvas_Pretas', A.luvas(), 'A4_Acessorios', C['LUVA_PRETA'], [('A4_Luvas_Brancas', C['LUVA_BRANCA'])])
novo('A4_Calca_Pink', A.cargo_montar(A.CARGO), 'A4_Calca', C['CALCA_PINK'], [('A4_Calca_Azul', C['CALCA_AZUL'])])
novo('A7_Calca_Vermelha', A.cargo_montar(A.CARGO7), 'A7_Calca', C['CARGO7_VERMELHA'], [('A7_Calca_Preta', C['CARGO7_PRETA']), ('A7_Calca_Cinza', C['CARGO7_CINZA'])])
corpo = camisa.corpo_bvh()
for c in ('A4_Regata', 'A4_Calca', 'A4_Acessorios', 'A5_Top', 'A5_Saia', 'A5_Acessorios', 'A7_Calca'):
    for ob in bpy.data.collections[c].objects:
        dent = 0; mn = 9
        for v in ob.data.vertices:
            h = corpo.find_nearest(v.co); d = (v.co - h[0]).dot(h[1]); mn = min(mn, d); dent += d < 0
        print(f'{ob.name}: {len(ob.data.vertices)} vért, {len(ob.data.polygons)} faces, dentro da pele {dent}, menor {mn*1000:.1f} mm')
print('FIM')
