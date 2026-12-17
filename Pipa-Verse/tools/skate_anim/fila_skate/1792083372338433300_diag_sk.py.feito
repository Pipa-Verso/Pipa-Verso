import bpy
SK = bpy.data.objects['Skate']
print("filhos:", [(o.name, o.type, len(o.data.vertices) if o.type=='MESH' else 0) for o in SK.children_recursive])
G = bpy.data.objects['Default']; print("grupos pé:", [g.name for g in G.vertex_groups if 'Foot' in g.name or 'Toe' in g.name])
