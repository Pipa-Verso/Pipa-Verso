import bpy
bpy.app.driver_namespace["carro_motorista"] = "Chevette"
exec(open(r"D:\Pipa Verse\Pipa-Verse\tools\carros_novos\mot\verificar_clipes.py", encoding="utf-8").read(), {"__name__": "__fila__", "bpy": bpy})
