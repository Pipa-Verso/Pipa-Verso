import bpy
BR = bpy.data.objects["BMX_Azul"]
for o in BR.children:
    ks = [k for k in o.keys() if not k.startswith("_")]
    if ks != ["repouso"]: print(o.name, ks)
print("BR props:", [k for k in BR.keys()][:5], "colls:", [c.name for c in BR.users_collection])
