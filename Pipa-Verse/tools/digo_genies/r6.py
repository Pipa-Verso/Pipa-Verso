import bpy, sys, importlib
sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/digo_genies"); sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/roupas")
import roupas_digo as R, foto; importlib.reload(R); importlib.reload(foto)
o = R.meia(); print('meia', len(o.data.vertices), 'vert', len(o.data.polygons), 'faces')
foto.hdri()
for x in bpy.data.collections['Corpo_F'].objects: x.hide_viewport = x.hide_render = x.get('papel') == 'roupa'
G = ['Corpo_F', 'Digo_roupas']
foto.ver('d1_meia_lado', G, 'lado', perto=((0.07, -0.03, 0.10), 0.45)); foto.ver('d1_meia_34', G, '34', perto=((0.0, -0.03, 0.12), 0.6))
foto.ver('d1_meia_costas', G, 'costas', perto=((0.0, 0.0, 0.12), 0.6))
bpy.ops.wm.save_mainfile()
