import bpy, shutil
a = bpy.data.actions["parado_bike"]
old = bpy.data.actions.get("parado_bike_APROVADA")
if old and old != a: bpy.data.actions.remove(old)
a.name = "parado_bike_APROVADA"; a.use_fake_user = True; assert a.name == "parado_bike_APROVADA"
print("travado", a.name)
