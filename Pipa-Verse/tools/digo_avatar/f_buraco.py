import bpy, sys, importlib
sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/digo_avatar")
import foto_lib as fl; importlib.reload(fl)
for n in ['D_corpo','D_rosto']: bpy.data.objects[n].hide_set(True)
fl.render('bur_barriga', (0.1,-0.1,.75), .7, 30, 0, res=(900, 900))
fl.render('bur_pe', (0.15,-0.08,.15), .45, 20, 20, res=(900, 900))
for n in ['D_corpo','D_rosto']: bpy.data.objects[n].hide_set(False)
