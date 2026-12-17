import bpy, sys, importlib
sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/digo_genies")
import vestir_digo as V, camiseta_limpa as CL, foto, uv_fora
for m in (V, CL, foto, uv_fora): importlib.reload(m)
V.deformar(V.trazer()); V.folga_pescoco(bpy.data.objects['Camiseta_Digo_M'])
print(CL.fazer(bpy.data.objects['Camiseta_Digo_M']))
print(V.cordoes()); print(V.bermuda_sob_camiseta())
for o_, p_ in (('Camiseta_Digo_M', 'Camiseta_Digo'), ('Bermuda_Digo_M', 'Bermuda_Digo'), ('Meia_Digo_M', 'Meia_Digo'), ('Tenis_Digo_M', 'Tenis_Digo')):
    uv_fora.corrigir(bpy.data.objects[o_], p_)
for im in bpy.data.images:
    if im.filepath and '_Digo_' in im.filepath: im.reload()
G = ['Digo_genies', 'Digo_cabeca', 'Digo_roupas']
for v in ('frente', 'costas', 'lado2', '34', '34c'): foto.ver('w10_' + v, G, v)
foto.ver('w10_manga_f', G, 'frente', perto=((0.25, 0.0, 1.02), 0.45)); foto.ver('w10_manga_c', G, 'costas', perto=((0.25, 0.05, 1.02), 0.45))
foto.ver('w10_manga_e', G, 'frente', perto=((-0.25, 0.0, 1.02), 0.45)); foto.ver('w10_barra_f', G, 'frente', perto=((0.0, 0.0, 0.70), 0.7))
foto.ver('w10_barra_c', G, 'costas', perto=((0.0, 0.0, 0.70), 0.7)); foto.ver('w10_barra_34', G, '34', perto=((0.05, -0.05, 0.68), 0.45))
foto.ver('w10_axila_c2', G, '34c', perto=((0.2, 0.06, 0.98), 0.3)); foto.ver('w10_axila_e', G, 'costas', perto=((-0.25, 0.05, 1.02), 0.45))
