VER = [('a23_c3A', ['A3_Top_rosa', 'A3_Saia_prata', 'A3_Short_forro_prata'], [('frente', (0, 0, 0.88), 1.5), ('34', (0, 0, 0.88), 1.5), ('costas', (0, 0, 0.88), 1.5), ('34', (0, 0, 0.74), 0.55), ('sola', (0, 0, 0.74), 0.7)]),
       ('a23_c3B', ['A3_Top_prata', 'A3_Saia_rosa', 'A3_Short_forro_rosa'], [('frente', (0, 0, 0.88), 1.5), ('34c', (0, 0, 0.88), 1.5), ('34', (0, 0.02, 1.08), 0.5)])]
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
