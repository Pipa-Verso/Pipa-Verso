# O12G lote A — refaz os 3 prédios low poly ao lado dos originais (já importados nas coleções Original_*).
import bpy
g = {}
exec(open(r'D:/Pipa Verse/Pipa-Verse/tools/agentes_2026-11-12/o12g/gerador_predios.py', encoding='utf-8').read(), g)
bpy.app.driver_namespace['o12g_ger'] = g
LOTE = [  # nome, W, D, H (medidos do original), tipo, cor, pastilha, semente
    ('libertad_-_edificio_c', 24.14, 14.44, 14.10, 'A', 'salmao', 'past_bege', 11),
    ('Predio_Q21_047', 14.16, 15.86, 16.41, 'B', 'verde_agua', 'past_branca', 22),
    ('52_residential', 12.76, 15.71, 28.70, 'E', 'creme', 'past_azul', 33),
]
saida = []
for i, (nm, W, D, H, tp, cor, past, sem) in enumerate(LOTE):
    y = -55 - i * 45
    col = bpy.data.collections['LowPoly_' + nm]
    for o in list(col.objects):
        me = o.data; bpy.data.objects.remove(o, do_unlink=True)
        if me and me.users == 0: bpy.data.meshes.remove(me)
    ob = g['predio']('LP_' + nm, W, D, H, tp, cor, past, sem, col, (40, y, 0))
    saida.append((nm, tp, g['tri'](ob)))
print(saida)
