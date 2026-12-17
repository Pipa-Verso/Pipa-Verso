import bpy
bpy.app.driver_namespace["carro_motorista"] = "Chevette"
for a in list(bpy.data.actions):
    pass
g = {"__name__": "__fila__", "bpy": bpy, "PASSO": 4}
src = open(r"D:\Pipa Verse\Pipa-Verse\tools\carros_novos\mot\penetracao.py", encoding="utf-8").read()
src = src.replace('for nome in [a.name for a in bpy.data.actions if a.name.endswith("_" + c) and not a.name.startswith(("Pedal_", "Alavanca_"))]:', 'for nome in ["frear_chevette", "marcha_1_2_chevette"]:')
exec(src, g)
