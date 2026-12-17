LIGAR = ["Fiacao","Mapa_Barbearia","Mapa_Biruta","Mapa_ChaoIrregular","Mapa_EscadasBlender","Mapa_EscadasFerro","Mapa_EscadasLaje","Mapa_ModelosCenario","Patamares_pedra","Rua","Casas","Mapa_Vasos"]
import bpy
LIGAR = globals().get("LIGAR", [])
for o in bpy.data.objects:
    if o.name.startswith("Vila_") and o.instance_collection: o.hide_viewport = not any(o.name == "Vila_" + n for n in LIGAR)
print("ligadas:", [o.name for o in bpy.data.objects if o.name.startswith("Vila_") and not o.hide_viewport])
