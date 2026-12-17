import bpy
for c in bpy.data.collections: print("COL", c.name, len(c.objects))
for o in bpy.data.objects:
    if o.parent is None:
        print(o.name, o.type, tuple(round(v,2) for v in o.location), tuple(round(v,2) for v in o.dimensions), [c.name for c in o.users_collection])
