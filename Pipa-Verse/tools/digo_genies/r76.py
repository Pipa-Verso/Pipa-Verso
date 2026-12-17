import bpy, sys, importlib
sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/digo_genies")
import vestir_digo as V, camiseta_limpa as CL, conjuntos as CJ, foto, uv_fora
for m in (V, CL, CJ, foto, uv_fora): importlib.reload(m)
ob = bpy.data.objects
objs = CJ.trazer(2); V.deformar(objs)
mol, cal = ob['Moletom_M5_Digo_M'], ob['Calca_C1_Digo_M']
print(V.alisar_deformacao(mol), V.alisar_deformacao(cal))
print(V.folga_pescoco(mol))
print(CL.fazer(mol, folga_manga=0.02, L_manga=0.21, baixo='Calca_C1_Digo_M', longa=True))
print(V.ziper_reto(mol)); print(V.calca_ate_tenis(cal)); print(V.bermuda_sob_camiseta(baixo='Calca_C1_Digo_M', cima='Moletom_M5_Digo_M'))
for o in objs: print(o.name, uv_fora.corrigir(o, o.name[:-2]))
for im in bpy.data.images:
    if im.filepath and '_Digo_' in im.filepath: im.reload()
CJ.mostrar(2); G = ['Digo_genies', 'Digo_cabeca', 'Digo_roupas', 'Digo_conj2']
for v in ('frente', '34', 'costas', 'lado2'): foto.ver('c2_10_' + v, G, v)
foto.ver('c2_10_manga', G, 'frente', perto=((0.33, 0.0, 0.98), 0.6)); foto.ver('c2_10_tronco', G, 'frente', perto=((0.0, 0.0, 0.88), 1.0))
foto.ver('c2_10_pes', G, '34', perto=((0.0, -0.04, 0.12), 0.6)); foto.ver('c2_10_ziper', G, 'frente', perto=((0.0, -0.1, 0.9), 0.45))
CJ.mostrar(0)
bpy.ops.wm.save_mainfile()
