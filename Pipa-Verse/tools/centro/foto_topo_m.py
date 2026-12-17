import bpy
CODE = open(r"D:\Pipa Verse\Pipa-Verse\tools\centro\foto_camera.py", encoding="utf-8").read()
exec(compile(CODE, "f", "exec"), {"bpy": bpy, "MODO": "MATERIAL", "VISTA": "persp", "FOTO": "m_topo", "POS": (0, -1, 520), "ALVO": (0, 0, 0)})
exec(compile(CODE, "f", "exec"), {"bpy": bpy, "MODO": "MATERIAL", "VISTA": "persp", "FOTO": "m_canteiro", "POS": (-60, 15, 14), "ALVO": (-40, 30, 0)})
