import bpy
bpy.app.driver_namespace["carro_motorista"] = "Chevette"
PASSO = 4
exec(open(r"D:\Pipa Verse\Pipa-Verse\tools\carros_novos\mot\penetracao.py", encoding="utf-8").read(), {"__name__": "__fila__", "bpy": bpy, "PASSO": 4})
