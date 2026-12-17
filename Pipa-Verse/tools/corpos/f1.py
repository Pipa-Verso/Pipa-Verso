import bpy, sys, importlib; sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/corpos")
import foto; importlib.reload(foto)
for o in bpy.data.objects:
    if o.type == 'MESH' and o.get('papel') == 'pele':
        m = o.data.materials[0]; m.node_tree.nodes['Principled BSDF'].inputs['Base Color'].default_value = (0.55, 0.36, 0.26, 1)
        m.node_tree.nodes['Principled BSDF'].inputs['Roughness'].default_value = 0.6
T = ['Menino_antes', 'Menino_novo', 'Menina_nova', 'Menina_antes']
for v in ['frente', 'lado', '34']:
    foto.ver('f1_' + v, T + ['Esqueleto_Esq_' + t for t in T], v, lente=50, folga=1.0)
