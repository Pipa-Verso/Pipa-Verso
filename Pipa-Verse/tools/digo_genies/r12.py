import bpy, sys, importlib
sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/digo_genies")
import foto; importlib.reload(foto)
G = ['Digo_genies', 'Digo_cabeca', 'Digo_roupas']
foto.ver('v1_ombro', G, '34', perto=((0.25, 0.0, 1.05), 0.5)); foto.ver('v1_ombro_lado', G, 'lado', perto=((0.25, 0.0, 1.05), 0.5))
