import os; os.chdir(r"D:/Pipa Verse/Pipa-Verse/tools/roupas")
import bpy, sys, importlib, time; sys.path.insert(0, os.getcwd())
import foto, camisa, texturas, ali_23 as A; [importlib.reload(m) for m in (foto, camisa, texturas, A)]
bm, campo, raios = A.montar_saia()
print('folga mínima entre camadas (mm):', round(A.conferir_camadas(raios, A.SAIA) * 1000, 2))
o = camisa.objeto('A3_Saia_prata', bm, 'A3_Saia', (0.7, 0.72, 0.78, 1)); bm.free()
def copia(src, nome, col):
    if not bpy.data.objects.get(nome):
        s = bpy.data.objects[src]; o = s.copy(); o.data = s.data.copy(); o.name = o.data.name = nome; o.data.materials.clear()
        bpy.data.collections[col].objects.link(o)
for n in ('A3_Saia_rosa',):
    if bpy.data.objects.get(n): bpy.data.objects.remove(bpy.data.objects[n])
copia('A3_Saia_prata', 'A3_Saia_rosa', 'A3_Saia'); copia('A3_Top_rosa', 'A3_Top_prata', 'A3_Top'); copia('A3_Short_forro_rosa', 'A3_Short_forro_prata', 'A3_Saia')
A.fazer_paete('A3_Top_rosa', A.cfg_cor('top_rosa', z_ziper=1.10))
A.fazer_paete('A3_Top_prata', A.cfg_cor('top_prata', z_ziper=1.10))
A.fazer_paete('A3_Saia_prata', A.cfg_cor('saia_prata'))
A.fazer_paete('A3_Saia_rosa', A.cfg_cor('saia_rosa'))
A.fazer_paete('A3_Short_forro_prata', A.cfg_cor('saia_prata', larg=5.0, tags_cetim=(0, 3, 9, 10)))
A.fazer_paete('A3_Short_forro_rosa', A.cfg_cor('saia_rosa', larg=5.0, tags_cetim=(0, 3, 9, 10)))
bpy.ops.wm.save_mainfile()
