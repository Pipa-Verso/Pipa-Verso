import bpy, sys, importlib
sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/digo_genies")
import foto; importlib.reload(foto)
o = bpy.data.objects['Digo_genies_6_pele']; m = o.modifiers.get('esconder')
if m: o.modifiers.remove(m)
G = ['Digo_genies', 'Digo_cabeca', 'Digo_roupas']
foto.ver('v7_ombro', G, 'lado', perto=((0.22, 0.0, 1.0), 0.45)); foto.ver('v7_costas', G, 'costas'); foto.ver('v7_frente', G, 'frente'); foto.ver('v7_34', G, '34')
bpy.ops.wm.save_mainfile()
