import bpy, sys, importlib; sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/roupas")
import camisa, foto; importlib.reload(camisa); importlib.reload(foto)
# pele de cor lisa só para as fotos
for o in bpy.data.collections['Corpo_F'].objects:
    if o.get('papel') == 'pele':
        m = o.data.materials[0]; nt = m.node_tree
        for n in [n for n in nt.nodes if n.type == 'TEX_IMAGE']: nt.nodes.remove(n)
        nt.nodes['Principled BSDF'].inputs['Base Color'].default_value = (0.55, 0.36, 0.26, 1)
    if o.get('papel') == 'roupa': o.hide_viewport = True
bm = camisa.base(camisa.GARI)
o = camisa.objeto('Camisa_gari', bm, 'Gari', (0.85, 0.22, 0.04, 1))
print('camisa', len(o.data.vertices), 'vért', sum(len(p.vertices)-2 for p in o.data.polygons), 'tri')
foto.ver('a1_frente', ['Corpo_F', 'Gari'], 'frente')
foto.ver('a1_34', ['Corpo_F', 'Gari'], '34')
foto.ver('a1_lado', ['Corpo_F', 'Gari'], 'lado')
