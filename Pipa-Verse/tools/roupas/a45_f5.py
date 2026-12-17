# conjunto 5 final: objetos definitivos + texturas assadas + acessórios (e as luvas do conjunto 4)
import bpy, sys, importlib; sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/roupas")
import camisa, camiseta, calca, jeans, shorts, bermuda, detalhes, blusa, texturas as tx, ali_45 as A
for m in (camisa, camiseta, calca, jeans, shorts, bermuda, detalhes, blusa, tx, A): importlib.reload(m)
for n in ('A5_teste_top', 'A5_teste_saia', 'A5_teste_polainas', 'A5_teste_cinto', 'A5_teste_lenco', 'A4_teste_luvas',
          'A5_Top_Xadrez', 'A5_Saia_Jeans', 'A5_Polainas', 'A5_Cinto', 'A5_Lenco', 'A4_Luvas_Pretas', 'A4_Luvas_Brancas'):
    o = bpy.data.objects.get(n)
    if o: bpy.data.objects.remove(o, do_unlink=True)
C = A.cfgs_texturas()
camisa.objeto('A5_Top_Xadrez', A.top5_montar(), 'A5_Top', (0.8, 0.6, 0.6, 1)); tx.fazer('A5_Top_Xadrez', C['TOP5']); bpy.ops.wm.save_mainfile()
camisa.objeto('A5_Saia_Jeans', A.saia5_montar(), 'A5_Saia', (0.35, 0.48, 0.70, 1)); tx.fazer('A5_Saia_Jeans', C['SAIA5']); bpy.ops.wm.save_mainfile()
camisa.objeto('A5_Polainas', A.polainas(), 'A5_Acessorios', (0.45, 0.04, 0.08, 1)); tx.fazer('A5_Polainas', C['POLAINA'])
camisa.objeto('A5_Cinto', A.cinto5(), 'A5_Acessorios', (0.85, 0.05, 0.06, 1)); tx.fazer('A5_Cinto', C['CINTO5'])
camisa.objeto('A5_Lenco', A.lenco5(), 'A5_Acessorios', (0.55, 0.05, 0.06, 1)); tx.fazer('A5_Lenco', C['LENCO5']); bpy.ops.wm.save_mainfile()
o = camisa.objeto('A4_Luvas_Pretas', A.luvas(), 'A4_Acessorios', (0.05, 0.05, 0.05, 1)); tx.fazer('A4_Luvas_Pretas', C['LUVA_PRETA'])
o2 = o.copy(); o2.data = o.data.copy(); o2.name = o2.data.name = 'A4_Luvas_Brancas'; o2.data.materials.clear(); bpy.data.collections['A4_Acessorios'].objects.link(o2)
tx.fazer('A4_Luvas_Brancas', C['LUVA_BRANCA'])
bpy.ops.wm.save_mainfile(); print('FIM')
