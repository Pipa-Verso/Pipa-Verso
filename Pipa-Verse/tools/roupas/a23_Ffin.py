VER = [('a23_F3A', ['A3_Top_rosa', 'A3_Saia_prata', 'A3_Short_forro_prata', 'A3_Luva_rosa', 'A3_Polaina_rosa', 'A2_Meiao'], [('frente', (0, 0, 0.65), 2.5), ('34', (0, 0, 0.65), 2.5), ('costas', (0, 0, 0.65), 2.5), ('lado', (0, 0, 0.65), 2.5)]), ('a23_F3B', ['A3_Top_prata', 'A3_Saia_rosa', 'A3_Short_forro_rosa', 'A3_Luva_prata', 'A3_Polaina_branca'], [('frente', (0, 0, 0.65), 2.5), ('34c', (0, 0, 0.65), 2.5)]), ('a23_F3z', ['A3_Top_rosa', 'A3_Saia_prata', 'A3_Short_forro_prata'], [('frente', (0, -0.02, 1.1), 0.4), ('34c', (0.07, 0.06, 1.1), 0.35), ('34', (0, 0, 0.74), 0.55), ('sola', (0, 0, 0.72), 0.7)]), ('a23_F8', ['A8_Legging_flare_rosa'], [('frente', (0, 0, 0.47), 2.0), ('34', (0, 0, 0.47), 2.0), ('costas', (0, -0.05, 0.78), 0.45)]), ('a23_F8b', ['A8_Legging_flare_preto'], [('frente', (0, 0, 0.47), 2.0)]), ('a23_F8c', ['A8_Legging_flare_lilas'], [('frente', (0, 0, 0.47), 2.0)]), ('a23_F10', ['A10_Saia_plissada_vermelho'], [('frente', (0, 0, 0.74), 0.9), ('34', (0, 0, 0.74), 0.9), ('sola', (0, 0, 0.72), 0.8)]), ('a23_F10b', ['A10_Saia_plissada_branco'], [('frente', (0, 0, 0.74), 0.9)]), ('a23_F12', ['A12_Ciclista_rosa'], [('frente', (0, 0, 0.68), 0.9), ('34', (0, 0, 0.68), 0.9), ('costas', (0, 0, 0.68), 0.9), ('sola', (0, 0, 0.66), 0.7)]), ('a23_F13', ['A13_Legging_rosa', 'A13_Saia_rosa'], [('frente', (0, 0, 0.47), 2.0), ('34', (0, 0, 0.72), 0.8), ('sola', (0, 0, 0.7), 0.7)]), ('a23_F13b', ['A13_Legging_marinho', 'A13_Saia_marinho'], [('frente', (0, 0, 0.47), 2.0)])]
# fotos de conferência: VER = [(prefixo, [objetos visíveis], [(vista, centro, dist)])]
import os; os.chdir(r"D:/Pipa Verse/Pipa-Verse/tools/roupas")
import bpy, sys, importlib; sys.path.insert(0, os.getcwd())
import foto; importlib.reload(foto)
for pref, objs, vistas in VER:
    cols = sorted({c.name for n in objs for c in bpy.data.objects[n].users_collection} | {'Corpo_F'})
    estado = {}
    for c in cols:
        for o in bpy.data.collections[c].objects:
            estado[o.name] = o.hide_get()
            o.hide_set(not (c == 'Corpo_F' and o.get('papel') != 'roupa') and o.name not in objs)
    for v, c, d in vistas:
        foto.ver(f'{pref}_{v}', cols, v, perto=(c, d))
    for n, h in estado.items(): bpy.data.objects[n].hide_set(h)
