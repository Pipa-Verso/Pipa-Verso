import bpy, sys, importlib; sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/digo_genies")
import cabelo, foto; importlib.reload(cabelo); importlib.reload(foto)
print(cabelo.fazer())
# prévia: sobrancelha e cílios escuros como os do Digo (no jogo vêm do catálogo com a cor da ficha)
for n, cor in (('Digo_genies_9_sobrancelha', (0.03, 0.02, 0.015, 1)), ('Digo_genies_10_cilios', (0.02, 0.015, 0.01, 1))):
    m = bpy.data.objects[n].data.materials[0]; nt = m.node_tree
    for x in [x for x in nt.nodes if x.type == 'TEX_IMAGE']: nt.nodes.remove(x)
    nt.nodes['Principled BSDF'].inputs['Base Color'].default_value = cor
C = ['Digo_genies', 'Esqueleto_Esq_Digo_genies', 'Digo_cabelo']
for v in ('frente', '34', 'lado2', 'costas'):
    foto.ver('h4_' + v, C, v, perto=((0, 0.02, 1.36), 0.6))
bpy.ops.wm.save_mainfile()
