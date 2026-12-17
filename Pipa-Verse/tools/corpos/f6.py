import bpy, sys, importlib; sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/corpos")
import foto; importlib.reload(foto)
for o in bpy.data.objects:
    if o.type == 'MESH':
        o.data.shade_smooth()
for t in ['Menino_novo', 'Menina_nova']:
    x = bpy.data.objects['Esq_' + t].location.x
    foto.ver('f6_quadril_' + t, [t, 'Esqueleto_Esq_' + t], '34c', perto=((x, 0, 0.8), 0.9))
    foto.ver('f6_tronco_' + t, [t, 'Esqueleto_Esq_' + t], '34', perto=((x, 0, 0.95), 0.9))
T = ['Menino_antes', 'Menino_novo', 'Menina_nova', 'Menina_antes']
foto.ver('f6_frente', T + ['Esqueleto_Esq_' + t for t in T], 'frente', lente=50, folga=1.0)
