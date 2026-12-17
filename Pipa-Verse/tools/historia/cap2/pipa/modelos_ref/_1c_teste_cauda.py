import bpy
# 1C: teste da correção no MESMO padrão que falhou (open_mainfile e export no mesmo script da fila), 1 pipa
bpy.ops.wm.open_mainfile(filepath="D:/Pipa Verse/Pipa-Verse/cenarios/pipa_realista/Pipas_Modelos_Referencia.blend")
exec(compile(open("D:/Pipa Verse/Pipa-Verse/tools/historia/cap2/pipa/modelos_ref/exportar_unity.py", encoding="utf-8").read(), "exportar_unity.py", "exec"), {"__name__": "__fila__", "bpy": bpy, "SO": ["Raia_estrela_laranja"]})
