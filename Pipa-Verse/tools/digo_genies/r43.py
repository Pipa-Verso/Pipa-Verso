import bpy, sys, importlib
sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/digo_genies")
import foto; importlib.reload(foto)
G = ['Digo_roupas']
bpy.data.objects['Bermuda_Digo_M'].hide_viewport = True; bpy.data.objects['Bermuda_Digo_M'].hide_render = True
foto.ver('v23_barra_baixo', G, 'baixo', perto=((0.0, -0.05, 0.66), 0.45)); foto.ver('v23_barra_frente_sem', G, 'frente', perto=((0.0, -0.05, 0.66), 0.35))
bpy.data.objects['Bermuda_Digo_M'].hide_viewport = False; bpy.data.objects['Bermuda_Digo_M'].hide_render = False
