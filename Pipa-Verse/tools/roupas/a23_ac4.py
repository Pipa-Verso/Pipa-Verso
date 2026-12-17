import os; os.chdir(r"D:/Pipa Verse/Pipa-Verse/tools/roupas")
import bpy, bmesh, sys, importlib; sys.path.insert(0, os.getcwd())
import camisa, texturas as tx, ali_23 as A; [importlib.reload(m) for m in (camisa, tx, A)]
L = A.cor_hex
def juntar(fns, nome, col):
    bm = bmesh.new()
    for f in fns:
        b = f(); me = bpy.data.meshes.new('tmp'); b.to_mesh(me); b.free(); bm.from_mesh(me); bpy.data.meshes.remove(me)
    o = bpy.data.objects.get(nome)
    if o:                                   # troca só a malha (mantém nome/coleção)
        me = bpy.data.meshes.new(nome); bm.to_mesh(me); old = o.data; o.data = me; bpy.data.meshes.remove(old); me.name = nome
        for p in me.polygons: p.use_smooth = True
    else: o = camisa.objeto(nome, bm, col, (1, 1, 1, 1))
    bm.free(); return o
o2 = juntar([lambda: A.meiao(1), lambda: A.meiao(-1)], 'A2_Meiao', 'A2_Acessorios')
zt = max(v.co.z for v in o2.data.vertices); print('topo do meião', round(zt, 3))
BR = tx.lin('#F2F2EE'); PT = tx.lin('#141414')
cfg = dict(tecido='cotton_jersey', tile=0.05, var=0.25, forca_trama=0.6, rugas=0.25, pesponto=0.0, cores={0: BR, 10: BR}, rug={0: 0.85, 10: 0.85}, linha=BR)
A.fazer_liso('A2_Meiao', cfg, faixas=dict(cor=PT, zs=[(zt - 0.034, zt - 0.025), (zt - 0.049, zt - 0.040), (zt - 0.064, zt - 0.055)], tags=(0,)))
for n, c in (('A3_Polaina_rosa', dict(cor=L('#F4A8CC'), claro=L('#FFE0F0'), cetim=L('#F7B6D4'))), ('A3_Polaina_branca', dict(cor=L('#F4F2F4'), claro=L('#FFFFFF'), cetim=L('#EEEAF0')))):
    juntar([lambda: A.polaina(1), lambda: A.polaina(-1)], n, 'A3_Acessorios')
    A.fazer_paete(n, dict(c, larg=5.0, tags_cetim=(0, 3, 9, 10)))
for n, c in (('A3_Luva_rosa', A.cfg_cor('top_rosa', larg=0.004, var=0.12, iris=L('#E8D4FF'))), ('A3_Luva_prata', A.cfg_cor('top_prata', larg=0.004, var=0.18, iris=L('#E6DDF4')))):
    juntar([lambda: A.luva_manga(1), lambda: A.luva_manga(-1)], n, 'A3_Acessorios')
    A.fazer_paete(n, c)
bpy.ops.wm.save_mainfile()
