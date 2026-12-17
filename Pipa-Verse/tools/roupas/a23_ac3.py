import os; os.chdir(r"D:/Pipa Verse/Pipa-Verse/tools/roupas")
import bpy, bmesh, sys, importlib; sys.path.insert(0, os.getcwd())
import camisa, texturas as tx, ali_23 as A; [importlib.reload(m) for m in (camisa, tx, A)]
L = A.cor_hex
def juntar(fns, nome, col):
    bm = bmesh.new()
    for f in fns:
        b = f(); me = bpy.data.meshes.new('tmp'); b.to_mesh(me); b.free(); bm.from_mesh(me); bpy.data.meshes.remove(me)
    o = camisa.objeto(nome, bm, col, (1, 1, 1, 1)); bm.free(); return o
def copia(src, nome, col):
    if bpy.data.objects.get(nome): bpy.data.objects.remove(bpy.data.objects[nome])
    s = bpy.data.objects[src]; o = s.copy(); o.data = s.data.copy(); o.name = o.data.name = nome; o.data.materials.clear()
    bpy.data.collections[col].objects.link(o)
# conjunto 2: meião refeito (sem pele atravessando) e munhequeiras nas 6 cores
o2 = juntar([lambda: A.meiao(1), lambda: A.meiao(-1)], 'A2_Meiao', 'A2_Acessorios')
zt = max(v.co.z for v in o2.data.vertices); print('topo do meião', round(zt, 3))
BR = tx.lin('#F2F2EE'); PT = tx.lin('#141414')
cfg = dict(tecido='cotton_jersey', tile=0.05, var=0.25, forca_trama=0.6, rugas=0.25, pesponto=0.0, cores={0: BR, 10: BR}, rug={0: 0.85, 10: 0.85}, linha=BR)
A.fazer_liso('A2_Meiao', cfg, faixas=dict(cor=PT, zs=[(zt - 0.034, zt - 0.025), (zt - 0.049, zt - 0.040), (zt - 0.064, zt - 0.055)], tags=(0,)))
for cor in ('azul', 'dourado', 'rosa', 'verde', 'prata'):
    copia('A2_Munhequeira_roxo', 'A2_Munhequeira_' + cor, 'A2_Acessorios')
    A.fazer_paete('A2_Munhequeira_' + cor, A.cfg_cor(cor, larg=0.0045))
bpy.ops.wm.save_mainfile()
# conjunto 3: luvas/mangas soltas (rosa e prata) e polainas de organza (rosa e branca)
juntar([lambda: A.luva_manga(1), lambda: A.luva_manga(-1)], 'A3_Luva_rosa', 'A3_Acessorios')
copia('A3_Luva_rosa', 'A3_Luva_prata', 'A3_Acessorios')
A.fazer_paete('A3_Luva_rosa', A.cfg_cor('top_rosa', larg=0.004, var=0.12, iris=L('#E8D4FF')))
A.fazer_paete('A3_Luva_prata', A.cfg_cor('top_prata', larg=0.004, var=0.18, iris=L('#E6DDF4')))
juntar([lambda: A.polaina(1), lambda: A.polaina(-1)], 'A3_Polaina_rosa', 'A3_Acessorios')
copia('A3_Polaina_rosa', 'A3_Polaina_branca', 'A3_Acessorios')
A.fazer_paete('A3_Polaina_rosa', dict(cor=L('#F4A8CC'), claro=L('#FFE0F0'), cetim=L('#F7B6D4'), larg=5.0, tags_cetim=(0, 3, 9, 10)))
A.fazer_paete('A3_Polaina_branca', dict(cor=L('#F4F2F4'), claro=L('#FFFFFF'), cetim=L('#EEEAF0'), larg=5.0, tags_cetim=(0, 3, 9, 10)))
bpy.ops.wm.save_mainfile()
