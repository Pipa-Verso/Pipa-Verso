VER = [('a23_F2_roxo', ['A2_Vestido_roxo', 'A2_Short_roxo', 'A2_Munhequeira_roxo', 'A2_Meiao'], [('frente', (0, 0, 0.65), 2.5)]), ('a23_F2_azul', ['A2_Vestido_azul', 'A2_Short_azul', 'A2_Munhequeira_azul', 'A2_Meiao'], [('frente', (0, 0, 0.65), 2.5)]), ('a23_F2_dourado', ['A2_Vestido_dourado', 'A2_Short_dourado', 'A2_Munhequeira_dourado', 'A2_Meiao'], [('frente', (0, 0, 0.65), 2.5)]), ('a23_F2_rosa', ['A2_Vestido_rosa', 'A2_Short_rosa', 'A2_Munhequeira_rosa', 'A2_Meiao'], [('frente', (0, 0, 0.65), 2.5)]), ('a23_F2_verde', ['A2_Vestido_verde', 'A2_Short_verde', 'A2_Munhequeira_verde', 'A2_Meiao'], [('frente', (0, 0, 0.65), 2.5)]), ('a23_F2_prata', ['A2_Vestido_prata', 'A2_Short_prata', 'A2_Munhequeira_prata', 'A2_Meiao'], [('frente', (0, 0, 0.65), 2.5)]), ('a23_F2z', ['A2_Vestido_roxo', 'A2_Short_roxo'], [('costas', (0, 0.06, 1.12), 0.35), ('34c', (0.07, 0.06, 1.1), 0.35), ('34', (0.06, -0.03, 1.12), 0.35), ('frente', (0.05, 0, 0.6), 0.35), ('lado', (0, 0, 0.88), 1.6), ('34', (0, 0, 0.88), 1.6)])]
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
