import os; os.chdir(r"D:/Pipa Verse/Pipa-Verse/tools/roupas")
import bpy, bmesh, sys, importlib; sys.path.insert(0, os.getcwd())
import camisa, texturas as tx, ali_23 as A; [importlib.reload(m) for m in (camisa, tx, A)]
def juntar(fns, nome, col):
    bm = bmesh.new()
    for f in fns:
        b = f(); me = bpy.data.meshes.new('tmp'); b.to_mesh(me); b.free(); bm.from_mesh(me); bpy.data.meshes.remove(me)
    o = camisa.objeto(nome, bm, col, (1, 1, 1, 1)); bm.free(); return o
o = juntar([lambda: A.munhequeira(1), lambda: A.munhequeira(-1)], 'A2_Munhequeira_roxo', 'A2_Acessorios')
o2 = juntar([lambda: A.meiao(1), lambda: A.meiao(-1)], 'A2_Meiao', 'A2_Acessorios')
zt = max(v.co.z for v in o2.data.vertices); print('topo do meião', round(zt, 3))
A.fazer_paete('A2_Munhequeira_roxo', A.cfg_cor('roxo', larg=0.0045))
BR = tx.lin('#F2F2EE'); PT = tx.lin('#141414')
cfg = dict(tecido='cotton_jersey', tile=0.05, var=0.25, forca_trama=0.6, rugas=0.25, pesponto=0.0,
           cores={0: BR, 10: BR}, rug={0: 0.85, 10: 0.85}, linha=BR)
A.fazer_liso('A2_Meiao', cfg, faixas=dict(cor=PT, zs=[(zt - 0.034, zt - 0.025), (zt - 0.049, zt - 0.040), (zt - 0.064, zt - 0.055)], tags=(0,)))
bpy.ops.wm.save_mainfile()
