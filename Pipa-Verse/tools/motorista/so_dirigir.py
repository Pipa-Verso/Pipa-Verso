import bpy
bpy.app.driver_namespace["clipes_motorista"] = ["dirigir_onibus"]
exec(compile(open(r"D:\Pipa Verse\Pipa-Verse\tools\motorista\dirigir_clipes.py", encoding="utf-8").read(), "dc", "exec"), {"__name__": "__x__", "bpy": bpy})
