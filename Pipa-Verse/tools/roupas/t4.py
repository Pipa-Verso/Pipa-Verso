import bpy, sys, importlib, math; sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/roupas")
import foto; importlib.reload(foto)
bpy.data.objects['Sol'].data.angle = math.radians(4); bpy.data.objects['Sol'].data.energy = 4.0
foto.hdri()
G = ['Corpo_F', 'Gari']; P = ['Corpo_F', 'Policial']
foto.ver('t4_gari_frente', G, 'frente', perto=((0, 0, 0.95), 1.6))
foto.ver('t4_gari_costas', G, 'costas', perto=((0, 0, 0.95), 1.6))
foto.ver('t4_gari_peito', G, '34', perto=((0, -0.05, 1.05), 0.55))
foto.ver('t4_gari_perna', G, '34', perto=((0, -0.05, 0.40), 0.70))
foto.ver('t4_pol_frente', P, 'frente', perto=((1.2, 0, 0.95), 1.6))
foto.ver('t4_pol_costas', P, 'costas', perto=((1.2, 0, 0.95), 1.6))
foto.ver('t4_pol_peito', P, '34', perto=((1.2, -0.05, 1.05), 0.55))
foto.ver('t4_pol_bone', P, '34', perto=((1.2, -0.02, 1.43), 0.40))
