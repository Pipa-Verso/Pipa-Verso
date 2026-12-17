import bpy, sys, importlib
sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/digo_genies")
import vestir_digo as V, camiseta_limpa as CL, bone_digo as BD, conjuntos as CJ, foto, uv_fora
for m in (V, CL, BD, CJ, foto, uv_fora): importlib.reload(m)
ob = bpy.data.objects
for n, cam, baixo, bone in ((1, 'Camiseta_Q1_Digo_M', 'Bermuda_B2_Digo_M', 'Bone_N1_Digo_M'), (3, 'Camiseta_Q3_Digo_M', 'Calca_C4_Digo_M', 'Bone_N3_Digo_M')):
    objs = CJ.trazer(n); V.deformar(objs)
    print(n, V.alisar_deformacao(ob[cam]), V.alisar_deformacao(ob[baixo]))
    print(V.folga_pescoco(ob[cam])); print(CL.fazer(ob[cam], baixo=baixo))
    if n == 1: print(V.cordoes(baixo=baixo, cima=cam))
    print(V.bermuda_sob_camiseta(baixo=baixo, cima=cam)); print(BD.encaixar(ob[bone]))
    for o in objs: print(o.name, uv_fora.corrigir(o, o.name[:-2]))
for im in bpy.data.images:
    if im.filepath and '_Digo_' in im.filepath: im.reload()
for n in (1, 3):
    CJ.mostrar(n); G = ['Digo_genies', 'Digo_cabeca', 'Digo_roupas', f'Digo_conj{n}']
    for v in ('frente', '34', 'costas', 'lado2'): foto.ver(f'c{n}_3_' + v, G, v)
    foto.ver(f'c{n}_3_tronco', G, 'frente', perto=((0.0, 0.0, 0.88), 1.0)); foto.ver(f'c{n}_3_bone', G, '34', perto=((0.0, 0.0, 1.40), 0.5))
CJ.mostrar(0)
bpy.ops.wm.save_mainfile()
