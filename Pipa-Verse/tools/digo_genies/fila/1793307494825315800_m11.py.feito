import bpy, numpy as np
for n in ('Digo_genies_4_olhoD', 'Digo_genies_5_olhoE'):
    o = bpy.data.objects[n]; P = np.array([v.co[:] for v in o.data.shape_keys.key_blocks['Digo'].data])
    m = o.data.materials[0]; sub = [x for x in m.node_tree.nodes if x.type == 'VECT_MATH' and x.operation == 'SUBTRACT'][0]
    dot = [x for x in m.node_tree.nodes if x.type == 'VECT_MATH' and x.operation == 'DOT_PRODUCT'][0]
    print(n, 'média', P.mean(0).round(4), 'min', P.min(0).round(4), 'max', P.max(0).round(4), 'centro mat', [round(v, 4) for v in sub.inputs[1].default_value], 'frente', [round(v,3) for v in dot.inputs[1].default_value], m.name)
