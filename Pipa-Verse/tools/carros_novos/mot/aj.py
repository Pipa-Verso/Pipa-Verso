import bpy
v = bpy.data.objects["Chevette_Volante"]
if "loc0" in v: v.location = v["loc0"]; del v["loc0"]
bpy.context.view_layer.update()
exec(open(r"D:/Pipa Verse/Pipa-Verse/tools/carros_novos/ajuste_volante.py", encoding="utf-8").read(), {"__name__":"__fila__","bpy":bpy})
