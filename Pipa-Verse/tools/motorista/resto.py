import bpy
bpy.app.driver_namespace["clipes_motorista"] = ["frear_onibus", "pe_acel_freio_onibus", "marcha_1_2_onibus", "marcha_2_3_onibus", "marcha_3_4_onibus"]
exec(compile(open(r"D:\Pipa Verse\Pipa-Verse\tools\motorista\dirigir_clipes.py", encoding="utf-8").read(), "dc", "exec"), {"__name__": "__x__", "bpy": bpy})
