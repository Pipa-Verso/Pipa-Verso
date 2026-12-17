import bpy
print({o.name: o.get("sinal") for o in bpy.data.objects if o.name.startswith(("Fusca_Pedal", "Chevette_Pedal"))})
