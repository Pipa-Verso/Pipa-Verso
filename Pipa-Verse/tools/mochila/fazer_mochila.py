# Uma mochila do começo ao fim (mesmo método aprovado na azul e laranja): esconde as outras vestidas, encaixa, faz as
# alças, confere e tira as fotos. MOCHILA global.
import bpy
MOCHILA = globals()["MOCHILA"]
for o in bpy.data.objects:
    if o.name.startswith("VEST_"):
        mostrar = o.name == "VEST_" + MOCHILA
        for c in [o] + list(o.children_recursive):
            if not ("ALCA_ORIGINAL" in c.name): c.hide_set(not mostrar)
D = "D:/Pipa Verse/Pipa-Verse/tools/mochila/"
for f in ("encaixar_mochila.py", "alcas_mochila.py"):
    exec(compile(open(D + f, encoding="utf-8").read(), D + f, "exec"), {"__name__": "__main__", "MOCHILA": MOCHILA})
for o in bpy.data.objects:
    if o.name.startswith("VEST_") and o.name != "VEST_" + MOCHILA:
        for c in [o] + list(o.children_recursive): c.hide_set(True)
