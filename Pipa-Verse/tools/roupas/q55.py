import bpy, sys, importlib, os, shutil; sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/roupas")
import pesos, poses, preparar as PR
for m in (pesos, poses, PR): importlib.reload(m)
Q = r"D:/Pipa Verse/Pipa-Verse/Roupas/Quebrada/"
LOTES = [
    ('Camisetas_QuebradaStore.blend', 'QS_M', [(f'Camiseta_Q{n}', 'Ref_camisa_social_F_0_roupa', 'cima') for n in range(1, 7)]),
    ('Moletons_QuebradaStore.blend', 'Moletons_M', [(f'Moletom_M{n}', 'Ref_sweater_F_0_roupa', 'cima') for n in range(1, 7)]),
    ('Calcas_QuebradaStore.blend', 'Calcas_M', [(f'Calca_C{n}', 'Ref_calca_social_F_0_roupa', 'baixo') for n in range(1, 7)]),
    ('Bermudas_QuebradaStore.blend', 'Bermudas_M', [(f'Bermuda_B{n}', 'Ref_calca_social_F_0_roupa', 'baixo') for n in range(1, 7)]),
    ('Bones_QuebradaStore.blend', 'Bones_M', [(f'Bone_N{n}', None, 'cabeca') for n in range(1, 7)]),
    ('Tenis_QuebradaStore.blend', 'Tenis_M', [(f'Tenis_T{n}', 'Ref_tenis_F_0_roupa', 'pe') for n in range(1, 7)]),
]
sel = [a for a in sys.argv[sys.argv.index('--') + 1:]] if '--' in sys.argv else [l[0] for l in LOTES]
for arq, colm_nome, pecas in LOTES:
    if arq not in sel: continue
    alvo = Q + arq
    if os.path.normpath(bpy.data.filepath) != os.path.normpath(alvo):
        bpy.ops.wm.save_mainfile(); bpy.ops.wm.open_mainfile(filepath=alvo)
    shutil.copy(alvo, alvo.replace('.blend', '_antes_pesos_2026-10-30.blend'))
    colm = pesos.colecao(colm_nome)
    for nome, ref, tipo in pecas:
        try:
            a, d = PR.preparar(nome, ref, tipo, colm)
            med = PR.medir(nome, 'F', ('bracos_cima', 'passo', 'agachar') if tipo != 'pe' else ('passo', 'agachar')) if tipo != 'cabeca' else '-'
            print('PREP', arq, nome, 'tri', a, '->', d, med)
        except Exception as e:
            import traceback; print('FALHOU', nome, repr(e)); traceback.print_exc()
    bpy.ops.wm.save_mainfile(); print('SALVO', bpy.data.filepath)
