import bpy, numpy as np
for o in bpy.data.objects:
    if o.type in ('ARMATURE', 'MESH') and ("Digo" in o.name or "digo" in o.name):
        info = f"{o.name} {o.type}"
        if o.type == 'ARMATURE': info += f" ossos {len(o.data.bones)} dedos {sum(1 for b in o.data.bones if 'Index' in b.name or 'Thumb' in b.name)}"
        else: info += f" verts {len(o.data.vertices)} grupos {len(o.vertex_groups)} dedos {sum(1 for g in o.vertex_groups if 'Index' in g.name or 'Thumb' in g.name)}"
        print(info)
