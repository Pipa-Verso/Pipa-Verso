import bpy
B = r"D:\Pipa Verse\Pipa-Verse\tools\lojas_rodas" + "\\"
for g in ("gerar_bicicletaria.py", "gerar_loja_skate.py"):
    exec(open(B + g, encoding="utf-8").read(), {"__name__": "__fila__", "bpy": bpy})
