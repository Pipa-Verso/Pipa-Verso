import bpy, sys, importlib
sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/digo_genies")
import foto; importlib.reload(foto)
for n in ('Digo_genies_7_roupa', 'Digo_genies_8_roupa'):
    o = bpy.data.objects[n]; o.hide_set(True); o.hide_viewport = o.hide_render = True
foto.hdri()
G = ['Digo_genies', 'Digo_cabeca', 'Digo_roupas']
for v in ('frente', 'lado', 'costas', '34'): foto.ver('v1_' + v, G, v)
foto.ver('v1_gola', G, '34', perto=((0, -0.02, 1.15), 0.45)); foto.ver('v1_pes', G, '34', perto=((0, -0.04, 0.12), 0.6))
foto.ver('v1_cintura', G, 'lado', perto=((0, 0, 0.75), 0.7))
