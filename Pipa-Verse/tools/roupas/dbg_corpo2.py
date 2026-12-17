import bpy
f = bpy.data.materials['Corpo_F_3_pele']; bf = f.node_tree.nodes.get('Principled BSDF')
print('F', [(i.name, tuple(i.default_value) if hasattr(i.default_value,'__len__') else i.default_value) for i in bf.inputs if i.name in ('Base Color','Metallic','Roughness','Alpha')])
for n in ('Corpo_M_3_pele', 'Corpo_M_6_pele'):
    m = bpy.data.materials[n]; b = m.node_tree.nodes.get('Principled BSDF')
    print(n, [(l.from_node.name, l.from_socket.name, l.to_socket.name) for l in m.node_tree.links])
    print(n, [(i.name, tuple(i.default_value) if hasattr(i.default_value,'__len__') else i.default_value) for i in b.inputs if i.name in ('Base Color','Metallic','Roughness','Alpha')])
