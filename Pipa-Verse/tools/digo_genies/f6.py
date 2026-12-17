import bpy, sys, importlib; sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/digo_genies")
import foto, olhos_sobr as OS; importlib.reload(foto); importlib.reload(OS)
for n in ('Digo_genies_4_olhoD', 'Digo_genies_5_olhoE'):
    m = bpy.data.objects[n].data.materials[0]
    d = [x for x in m.node_tree.nodes if x.type == 'VECT_MATH' and x.operation == 'DOT_PRODUCT'][0]; d.inputs[1].default_value = (0, -1, 0)
foto.ver('olhos_f', ['Digo_genies', 'Esqueleto_Esq_Digo_genies', 'Digo_cabelo'], 'frente', perto=((0, -0.02, 1.35), 0.32), lente=100)
