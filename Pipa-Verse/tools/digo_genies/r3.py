import bpy, sys, importlib, time
sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/digo_genies"); sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/roupas")
import roupas_digo as R, foto; importlib.reload(R); importlib.reload(foto)
t = time.time(); R.tudo(("Bermuda_Digo", "Tenis_Digo")); print('assado', round(time.time() - t))
foto.hdri()
for x in bpy.data.collections['Corpo_F'].objects: x.hide_viewport = x.hide_render = x.get('papel') == 'roupa'
G = ['Corpo_F', 'Digo_roupas']
foto.ver('d1_lado', G, 'lado', perto=((0.0, -0.02, 0.45), 1.0))
foto.ver('d1_tenis', G, 'lado', perto=((0.07, -0.05, 0.05), 0.40)); foto.ver('d1_bermuda', G, '34', perto=((0.0, -0.02, 0.55), 0.8))
bpy.ops.wm.save_mainfile()
