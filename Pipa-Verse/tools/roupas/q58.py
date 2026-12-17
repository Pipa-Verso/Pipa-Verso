import bpy, sys, importlib, os; sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/roupas")
import exportar_unity as EU; importlib.reload(EU)
Q = r"D:/Pipa Verse/Pipa-Verse/Roupas/Quebrada/"
LOTES = [
    ('Camisetas_Jotaz.blend', [f'Camiseta_J{n}' for n in (1, 5, 6, 7, 8, 9)]),
    ('Camisetas_QuebradaStore.blend', [f'Camiseta_Q{n}' for n in range(1, 7)]),
    ('Moletons_QuebradaStore.blend', [f'Moletom_M{n}' for n in range(1, 7)]),
    ('Calcas_QuebradaStore.blend', [f'Calca_C{n}' for n in range(1, 7)]),
    ('Bermudas_QuebradaStore.blend', [f'Bermuda_B{n}' for n in range(1, 7)]),
    ('Bones_QuebradaStore.blend', [f'Bone_N{n}' for n in range(1, 7)]),
    ('Tenis_QuebradaStore.blend', [f'Tenis_T{n}' for n in range(1, 7)]),
]
sel = sys.argv[sys.argv.index('--') + 1:] if '--' in sys.argv else [l[0] for l in LOTES]
for arq, pecas in LOTES:
    if arq not in sel: continue
    alvo = Q + arq
    if os.path.normpath(bpy.data.filepath) != os.path.normpath(alvo):
        bpy.ops.wm.save_mainfile(); bpy.ops.wm.open_mainfile(filepath=alvo)
    for nome in pecas:
        for n, s in ((nome, 'F'), (nome + '_M', 'M')):
            try: print('EXP', n, s, EU.exportar_peca(n, s, cabeca=nome.startswith('Bone')))
            except Exception as e:
                import traceback; print('FALHOU', n, repr(e)); traceback.print_exc()
