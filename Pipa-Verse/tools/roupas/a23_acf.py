VER = [('a23_ac2b', ['A2_Vestido_azul', 'A2_Short_azul', 'A2_Munhequeira_azul', 'A2_Meiao'], [('frente', (0, 0, 0.65), 2.4), ('lado', (0.06, 0.03, 0.22), 0.6), ('34', (0.06, 0.03, 0.22), 0.6)]),
       ('a23_ac3', ['A3_Top_rosa', 'A3_Saia_prata', 'A3_Short_forro_prata', 'A3_Luva_rosa', 'A3_Polaina_rosa'], [('frente', (0, 0, 0.65), 2.4), ('34', (0, 0, 0.65), 2.4), ('lado', (0.06, 0.03, 0.22), 0.7), ('cima', (0.40, 0.06, 0.95), 0.45)]),
       ('a23_ac3b', ['A3_Top_prata', 'A3_Saia_rosa', 'A3_Short_forro_rosa', 'A3_Luva_prata', 'A3_Polaina_branca'], [('frente', (0, 0, 0.65), 2.4), ('34', (0.40, 0.06, 0.95), 0.45)])]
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
