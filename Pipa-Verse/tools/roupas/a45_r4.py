import bpy, sys, importlib; sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/roupas")
import texturas as tx, ali_45 as A
for m in (tx, A): importlib.reload(m)
src = bpy.data.objects['A4_Regata_Preta']; o = bpy.data.objects.get('A4_Regata_Branca')
if o: bpy.data.objects.remove(o, do_unlink=True)
o = src.copy(); o.data = src.data.copy(); o.name = o.data.name = 'A4_Regata_Branca'; o.data.materials.clear()
bpy.data.collections['A4_Regata'].objects.link(o)
tx.fazer('A4_Regata_Branca', A.cfgs_texturas()['REG_BRANCA'])
bpy.ops.wm.save_mainfile()
