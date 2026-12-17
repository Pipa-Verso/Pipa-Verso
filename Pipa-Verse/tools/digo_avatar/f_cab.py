import bpy, sys, importlib
sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/digo_avatar")
import foto_lib as fl; importlib.reload(fl)
fl.render('cab_frente', (0, 0, 1.45), 0.9, 0, 0, modo='MATERIAL', res=(1000,1000))
fl.render('cab_cima', (0, 0, 1.45), 0.9, 0, 60, modo='MATERIAL', res=(1000,1000))
fl.render('cab_tras', (0, 0, 1.45), 0.9, 180, 10, modo='MATERIAL', res=(1000,1000))
