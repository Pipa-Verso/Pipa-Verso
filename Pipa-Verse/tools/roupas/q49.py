import bpy, sys, importlib; sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/roupas")
import slide; importlib.reload(slide)
print('CONF', slide.conferir(bpy.data.objects['Slide_base']))
