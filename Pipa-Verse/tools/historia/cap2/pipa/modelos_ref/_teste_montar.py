import bpy
SO = ["Raia_estrela_laranja", "Leao", "Plastico_rosa_preto", "Losango_chevron"]
exec(compile(open("D:/Pipa Verse/Pipa-Verse/tools/historia/cap2/pipa/modelos_ref/montar.py", encoding="utf-8").read(), "montar.py", "exec"), {"__name__": "__fila__", "bpy": bpy, "SO": SO})
