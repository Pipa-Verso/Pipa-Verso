import bpy, sys, importlib, numpy as np; sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/roupas")
import camisa, camiseta, moletom, detalhes, foto
for m in (camisa, camiseta, detalhes, moletom, foto): importlib.reload(m)
from mathutils.bvhtree import BVHTree
sc = bpy.context.scene
tmp = bpy.data.collections.get('Moletons_teste') or bpy.data.collections.new('Moletons_teste')
if tmp.name not in sc.collection.children: sc.collection.children.link(tmp)
for o in list(tmp.objects): bpy.data.objects.remove(o)
o = camisa.objeto('T_M6', moletom.montar_capuz(moletom.CAPUZ, False, 'inteiro', com_cordao=False), 'Moletons_teste', (0.65, 0.07, 0.08, 1))
# corcunda: o quanto a silhueta das costas (capuz) passa da silhueta do careca (mesma base) em cada altura
ref = bpy.data.objects['Moletom_M4']
def perfil(ob):
    v = np.array([ob.matrix_world @ x.co for x in ob.data.vertices]); c = v[np.abs(v[:, 0]) < 0.03]
    return {round(z, 2): c[np.abs(c[:, 2] - z) < 0.006][:, 1].max() for z in np.arange(0.95, 1.21, 0.02) if (np.abs(c[:, 2] - z) < 0.006).any()}
a, b = perfil(o), perfil(ref)
print('CORC', [(z, round((a[z] - b[z]) * 1000, 1)) for z in sorted(a) if z in b])
foto.hdri()
G = ['Corpo_F', 'Moletons_teste']
foto.ver('q19_lado', G, 'lado', perto=((0, 0.03, 1.02), 0.75))
foto.ver('q19_34c', G, '34', perto=((0, 0.03, 1.05), 0.9))
foto.ver('q19_costas', G, 'costas', perto=((0, 0.03, 1.05), 0.75))
foto.ver('q19_frente', G, 'frente', perto=((0, 0.0, 1.05), 0.6))
