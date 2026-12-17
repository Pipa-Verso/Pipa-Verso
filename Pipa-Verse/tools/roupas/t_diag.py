import bpy, sys, importlib; sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/roupas")
import poses as P, foto; importlib.reload(P); importlib.reload(foto)
foto.hdri()
o = bpy.data.objects['Calca_gari']; orig = o.data.materials[0]
m = bpy.data.materials.get('diag_azul') or bpy.data.materials.new('diag_azul'); m.use_nodes = True
m.node_tree.nodes['Principled BSDF'].inputs['Base Color'].default_value = (0.0, 0.25, 1.0, 1)
o.data.materials[0] = m
esq = bpy.data.objects['Esq_F']
for pose in ('sentar',):
    P.aplicar(esq, pose)
    for v in ('34', 'lado', 'frente'):
        foto.ver(f'dg_{pose}_{v}', ['Corpo_F', 'Gari'], v, perto=((0, -0.15, 0.78), 0.75))
P.zerar(esq); o.data.materials[0] = orig; bpy.data.materials.remove(m)
print('material devolvido', o.data.materials[0].name)
