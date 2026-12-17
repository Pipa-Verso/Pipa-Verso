import bpy, sys, importlib
sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/digo_genies")
import conjuntos as CJ, foto
for m in (CJ, foto): importlib.reload(m)
mol = bpy.data.objects['Moletom_M5_Digo_M']
for m in mol.data.materials:
    print('mat', m.name, [(n.type, n.name, getattr(n, 'image', None) and n.image.name) for n in m.node_tree.nodes])
nm = [n for m in mol.data.materials for n in m.node_tree.nodes if n.type == 'NORMAL_MAP']
for n in nm: n.inputs['Strength'].default_value = 0.0
CJ.mostrar(2); G = ['Digo_genies', 'Digo_cabeca', 'Digo_roupas', 'Digo_conj2']
foto.ver('c2_24_sem_normal', G, 'frente', perto=((0.0, 0.0, 0.88), 1.0))
for n in nm: n.inputs['Strength'].default_value = 1.0
CJ.mostrar(0)
