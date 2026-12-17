import bpy, sys, importlib; sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/digo_genies")
import foto; importlib.reload(foto)
C = ['Digo_genies', 'Esqueleto_Esq_Digo_genies', 'Digo_cabeca']
foto.ver('ap6_cabeca', C, '34', perto=((0, 0.02, 1.33), 0.8)); foto.ver('ap6_pesc', C, 'lado2', perto=((0, 0.02, 1.22), 0.4))
foto.ver('ap6_pesc2', C, '34', perto=((0, 0.02, 1.22), 0.4))
bpy.ops.wm.save_mainfile()
