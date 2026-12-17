import bpy
for n in ('Corpo_M_3_pele', 'Corpo_M_6_pele'):
    m = bpy.data.materials[n]; nt = m.node_tree; b = nt.nodes['Principled BSDF']
    for l in list(nt.links):
        if l.to_socket == b.inputs['Base Color']: nt.links.remove(l)
    b.inputs['Base Color'].default_value = (0.55, 0.36, 0.26, 1.0)
print('pele M corrigida')
