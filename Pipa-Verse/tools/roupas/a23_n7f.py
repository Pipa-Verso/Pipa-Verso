VER = [('a23_n7_8', ['A8_Legging_flare_rosa'], [('frente', (0, -0.06, 0.80), 0.40), ('34', (0, -0.06, 0.80), 0.40), ('lado', (0, 0, 0.47), 1.9)]),
       ('a23_n7_12', ['A12_Ciclista_preto'], [('frente', (0, -0.06, 0.78), 0.40)]),
       ('a23_n7_13', ['A13_Legging_preto'], [('frente', (0, -0.06, 0.78), 0.40)])]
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
