import bpy
for o in bpy.data.objects:
    if o.type=='MESH' and o.visible_get() and o.dimensions.x>3 and o.dimensions.y>3:
        zs=[(o.matrix_world@v.co).z for v in o.data.vertices]; print("chão?", o.name, round(min(zs),4), round(max(zs),4), len(zs))
