import os; os.chdir(r"D:/Pipa Verse/Pipa-Verse/tools/roupas")
import bpy, sys, importlib; sys.path.insert(0, os.getcwd())
import foto, camisa, texturas, ali_23 as A; [importlib.reload(m) for m in (foto, camisa, texturas, A)]
A.fazer_paete('A2_Short_roxo', A.cfg_cor('roxo', larg=0.006))
bpy.ops.wm.save_mainfile()
lc = bpy.context.view_layer.layer_collection.children['A2_Vestido']; lc.hide_viewport = True
for x in bpy.data.collections['Corpo_F'].objects: x.hide_viewport = x.get('papel') == 'roupa'
for v in ('frente', '34', 'costas', 'sola'):
    foto.ver('a23_s2_' + v, ['Corpo_F', 'A2_Short'], v, perto=((0, 0, 0.70), 0.75))
