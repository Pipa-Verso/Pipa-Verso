import bpy, sys, importlib, math; sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/roupas")
import foto; importlib.reload(foto)
bpy.data.objects['Sol'].data.angle = math.radians(4); bpy.data.objects['Sol'].data.energy = 4.0
G = ['Corpo_F', 'Gari']
foto.ver('t2_bone34', G, '34', perto=((0, -0.02, 1.43), 0.40))
foto.ver('t2_bone_frente', G, 'frente', perto=((0, -0.02, 1.45), 0.35))
