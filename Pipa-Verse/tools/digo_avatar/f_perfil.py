import bpy, sys, importlib
sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/digo_avatar")
import foto_lib as fl; importlib.reload(fl)
w,a = fl.area3d(); sp=a.spaces.active
fl.render('perfil_digo', (0, -0.05, 1.40), 0.75, 90, 0, modo='MATERIAL', lente=80, res=(1000,1000))
fl.render('perfil_genies', (1.2, 0.0, 1.32), 0.75, 90, 0, modo='SOLID', lente=80, res=(1000,1000))
fl.render('frente_genies', (1.2, 0.0, 1.32), 0.75, 0, 0, modo='SOLID', lente=80, res=(1000,1000))
