import bpy
sc = bpy.context.scene; sc.eevee.taa_samples = 32; sc.eevee.taa_render_samples = 32
CODE = open(r"D:\Pipa Verse\Pipa-Verse\tools\centro\foto_camera.py", encoding="utf-8").read()
exec(compile(CODE, "f", "exec"), {"bpy": bpy, "VISTA": "persp", "FOTO": "arvores_assets", "POS": (424, -40, 6), "ALVO": (424, 0, 4), "MODO": "MATERIAL"})
