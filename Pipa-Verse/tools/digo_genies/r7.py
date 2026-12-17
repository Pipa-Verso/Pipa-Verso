import bpy, sys, importlib, shutil
sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/roupas")
import pesos, poses, preparar as PR
for m in (pesos, poses, PR): importlib.reload(m)
bpy.ops.wm.save_mainfile(); shutil.copy(bpy.data.filepath, bpy.data.filepath.replace('.blend', '_antes_pesos_2026-10-30.blend'))
colm = pesos.colecao('Digo_roupas_M')
for nome, ref, tipo in (('Camiseta_Digo', 'Ref_camisa_social_F_0_roupa', 'cima'), ('Bermuda_Digo', 'Ref_calca_social_F_0_roupa', 'baixo'),
                        ('Tenis_Digo', 'Ref_tenis_F_0_roupa', 'pe'), ('Meia_Digo', 'Ref_calca_social_F_0_roupa', 'baixo')):
    try:
        a, d = PR.preparar(nome, ref, tipo, colm)
        med = PR.medir(nome, 'F', ('bracos_cima', 'passo', 'agachar') if tipo != 'pe' else ('passo', 'agachar'))
        print('PREP', nome, 'tri', a, '->', d, med)
    except Exception as e:
        import traceback; print('FALHOU', nome, repr(e)); traceback.print_exc()
bpy.ops.wm.save_mainfile(); print('SALVO', bpy.data.filepath)
