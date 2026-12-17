import bpy
for o in bpy.data.objects:
    if o.name.startswith("Vila_") and o.instance_collection:
        c = o.instance_collection; obs = list(c.all_objects)
        f = sum(len(x.data.polygons) for x in obs if x.type == 'MESH' and x.data)
        print(f"{o.name:28s} objetos {len(obs):5d}  faces {f:9d}")
