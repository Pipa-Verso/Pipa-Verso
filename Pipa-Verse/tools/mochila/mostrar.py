# Mostra só a mochila MOCHILA vestida (as outras vestidas ficam escondidas)
import bpy
MOCHILA = globals()["MOCHILA"]
for o in bpy.data.objects:
    if o.name.startswith("VEST_"):
        for c in [o] + list(o.children_recursive):
            c.hide_set(not (o.name == "VEST_" + MOCHILA) or ("ALCA_ORIGINAL" in c.name))
