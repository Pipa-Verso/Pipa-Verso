import bpy, sys, importlib
sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/digo_genies"); sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/roupas")
import roupas_digo as R; importlib.reload(R)
print(bpy.data.filepath)
o = bpy.data.objects['Bermuda_Digo']
for m in o.modifiers: m.show_viewport = m.show_render = False      # assar na pose de ligação, sem esqueleto
R.fazer('Bermuda_Digo', R.BERMUDA)
for m in o.modifiers: m.show_viewport = m.show_render = True
bpy.ops.wm.save_mainfile()
