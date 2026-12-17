import bpy
bpy.app.driver_namespace["_pend"] = []
c = bpy.data.objects["Celular_filmar"]; c.parent = None
for n in ("filmar", "filmar_celular"):
    a = bpy.data.actions.get(n)
    if a: a.name = n + "_doB"
print("pronto")
