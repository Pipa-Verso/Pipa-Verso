import bpy
exec(compile(open("D:/Pipa Verse/Pipa-Verse/tools/historia/cap2/pipa/modelos_ref/exportar_unity.py", encoding="utf-8").read(), "exportar_unity.py", "exec"), {"__name__": "__fila__", "bpy": bpy, "SO": ["Leao", "Delta_arco_iris", "Plastico_rosa_preto", "Losango_cauda", "Arco_arco_iris"]})
import json
r = json.load(open("D:/Pipa Verse/Pipa-Verse/cenarios/pipa_realista/modelos_ref/export/relatorio.json", encoding="utf-8"))
for k, v in r.items(): print(k, v["tris"].get("cadeias"))
