VER = [('a23_ac4', ['A2_Meiao', 'A3_Polaina_rosa', 'A2_Vestido_verde', 'A2_Short_verde', 'A2_Munhequeira_verde'], [('frente', (0, 0, 0.25), 0.9), ('34', (0, 0, 0.25), 0.9), ('costas', (0, 0, 0.65), 2.4)]),
       ('a23_ac4b', ['A2_Meiao', 'A3_Luva_rosa'], [('cima', (0.40, 0.06, 0.95), 0.45), ('sola', (0.06, 0.03, 0.22), 0.6)])]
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
