import bpy
bpy.app.driver_namespace["carro_motorista"] = "Onibus"
bpy.app.driver_namespace["clipes_motorista"] = ["pe_acel_freio_onibus", "marcha_1_2_onibus", "marcha_2_3_onibus", "marcha_3_4_onibus"]
exec(open(r"D:\Pipa Verse\Pipa-Verse\tools\carros_novos\mot\dirigir_clipes.py", encoding="utf-8").read(), {"__name__": "__fila__", "bpy": bpy})
