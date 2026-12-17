import bpy, sys, importlib
sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/digo_genies")
import vestir_digo as V, foto; importlib.reload(V); importlib.reload(foto)
V.deformar(V.trazer()); print(V.folga_pescoco(bpy.data.objects['Camiseta_Digo_M']))
print(V.simular_camiseta(bpy.data.objects['Camiseta_Digo_M']))
print(V.cordoes()); print(V.bermuda_sob_camiseta())
import uv_fora; importlib.reload(uv_fora)
for o_, p_ in (('Camiseta_Digo_M', 'Camiseta_Digo'), ('Bermuda_Digo_M', 'Bermuda_Digo'), ('Meia_Digo_M', 'Meia_Digo'), ('Tenis_Digo_M', 'Tenis_Digo')):
    print(o_, uv_fora.corrigir(bpy.data.objects[o_], p_))
for im in bpy.data.images:
    if im.filepath and '_Digo_' in im.filepath: im.reload()
G = ['Digo_genies', 'Digo_cabeca', 'Digo_roupas']
for v in ('frente', '34', 'costas'): foto.ver('v47_' + v, G, v)
foto.ver('v47_axila', G, 'frente', perto=((0.24, 0.0, 0.98), 0.3)); foto.ver('v47_axila2', G, 'costas', perto=((0.24, 0.05, 0.98), 0.3)); foto.ver('v47_axila3', G, 'frente', perto=((-0.24, 0.0, 0.98), 0.3))
foto.ver('v47_barra', G, 'frente', perto=((0, 0.0, 0.68), 0.5)); foto.ver('v47_barra_34', G, '34', perto=((0.0, -0.05, 0.68), 0.5)); foto.ver('v47_barra_perto', G, 'frente', perto=((0.0, -0.05, 0.66), 0.35)); foto.ver('v47_barra_costas', G, 'costas', perto=((0.0, 0.05, 0.66), 0.4)); foto.ver('v47_barra_lado', G, 'lado', perto=((0.0, 0.0, 0.66), 0.4))
foto.ver('v47_barra_frente', G, 'frente', perto=((0.0, 0.0, 0.70), 0.9)); foto.ver('v47_barra_costas', G, 'costas', perto=((0.0, 0.0, 0.70), 0.9))
foto.ver('v47_barra_34c', G, '34c', perto=((0.0, 0.0, 0.70), 0.9)); foto.ver('v47_lado', G, 'lado2')

foto.ver('v47_costura_ombro', G, '34', perto=((0.17, -0.05, 1.08), 0.30)); foto.ver('v47_costura_barra', G, '34', perto=((0.10, -0.12, 0.66), 0.30))
foto.ver('v47_costura_gola', G, 'frente', perto=((0.0, -0.06, 1.15), 0.25)); foto.ver('v47_costura_bermuda', G, '34', perto=((0.10, -0.06, 0.42), 0.35))
foto.ver('v47_costura_tenis', G, 'lado', perto=((0.07, -0.05, 0.06), 0.35)); foto.ver('v47_costura_meia', G, '34', perto=((0.07, -0.03, 0.17), 0.25))
bpy.ops.wm.save_mainfile()
