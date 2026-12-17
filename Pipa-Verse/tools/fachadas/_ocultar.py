import bpy
for o in bpy.data.objects:
    if o.name.endswith(("_PortaSacada", "_Vidro_Alto", "_Porta", "_Vidros", "_Marquise", "_Parede_Baixa", "G121_Parede", "G122_Parede")): o.hide_set(True); o.hide_render = True
