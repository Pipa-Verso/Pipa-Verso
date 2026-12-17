import bpy
bpy.app.driver_namespace["so_veiculo"] = "Onibus"
exec(compile(open(r"D:\Pipa Verse\Pipa-Verse\tools\carros\animar.py", encoding="utf-8").read(), "animar", "exec"), {"__name__": "__x__", "bpy": bpy})
bpy.app.driver_namespace["so_veiculo"] = None
