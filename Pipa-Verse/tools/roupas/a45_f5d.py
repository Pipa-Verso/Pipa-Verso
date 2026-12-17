import bpy, sys, importlib; sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/roupas")
import camisa, texturas as tx, foto, ali_45 as A
for m in (camisa, tx, foto, A): importlib.reload(m)
C = A.cfgs_texturas()
for n in ('A5_Polainas', 'A4_Luvas_Pretas', 'A4_Luvas_Brancas'):
    o = bpy.data.objects.get(n)
    if o: bpy.data.objects.remove(o, do_unlink=True)
camisa.objeto('A5_Polainas', A.polainas(), 'A5_Acessorios', (0.45, 0.04, 0.08, 1)); tx.fazer('A5_Polainas', C['POLAINA'])
o = camisa.objeto('A4_Luvas_Pretas', A.luvas(), 'A4_Acessorios', (0.05, 0.05, 0.05, 1)); tx.fazer('A4_Luvas_Pretas', C['LUVA_PRETA'])
o2 = o.copy(); o2.data = o.data.copy(); o2.name = o2.data.name = 'A4_Luvas_Brancas'; o2.data.materials.clear(); bpy.data.collections['A4_Acessorios'].objects.link(o2)
tx.fazer('A4_Luvas_Brancas', C['LUVA_BRANCA'])
bpy.ops.wm.save_mainfile()
# conferência: pele dentro das peças (vértices da malha a menos de 1 mm da pele / por dentro)
corpo = camisa.corpo_bvh()
for n in ('A4_Regata_Preta', 'A4_Calca_Pink', 'A4_Luvas_Pretas', 'A5_Top_Xadrez', 'A5_Saia_Jeans', 'A5_Polainas', 'A5_Cinto', 'A5_Lenco', 'A7_Calca_Vermelha'):
    ob = bpy.data.objects.get(n)
    if not ob: continue
    dent = 0; mn = 9
    for v in ob.data.vertices:
        h = corpo.find_nearest(v.co); d = (v.co - h[0]).dot(h[1]); mn = min(mn, d)
        if d < 0.0: dent += 1
    print(f'{n}: {len(ob.data.vertices)} vért, {len(ob.data.polygons)} faces, vértices dentro da pele: {dent}, menor distância {mn*1000:.1f} mm')
foto.hdri()
for x in bpy.data.collections['Corpo_F'].objects: x.hide_viewport = x.hide_render = x.get('papel') == 'roupa'
o2.hide_viewport = True
foto.ver('a45_F5_polaina', ['Corpo_F', 'A5_Acessorios'], '34', perto=((0.02, -0.02, 0.20), 0.50))
foto.ver('a45_F5_polaina2', ['Corpo_F', 'A5_Acessorios'], 'frente', perto=((0.0, -0.02, 0.20), 0.50))
foto.ver('a45_F4_luva', ['Corpo_F', 'A4_Acessorios'], '34', perto=((0.42, -0.02, 0.94), 0.35))
foto.ver('a45_F4_luva2', ['Corpo_F', 'A4_Acessorios'], 'frente', perto=((0.40, -0.02, 0.95), 0.40))
print('FIM')
