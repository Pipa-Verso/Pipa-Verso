VER = [('a23_z4', ['A3_Top_rosa'], [('lado', (0.10, 0.03, 1.00), 0.16), ('34c', (0.10, 0.04, 1.02), 0.16), ('frente', (0, -0.02, 1.10), 0.40)]),
       ('a23_z5', ['A2_Vestido_roxo', 'A2_Short_roxo'], [('lado', (0.10, 0.03, 1.00), 0.16), ('34c', (0.07, 0.06, 1.10), 0.35), ('frente', (0.05, 0, 0.60), 0.35), ('34', (0, 0, 0.65), 2.5)])]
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
