import bpy
B = r"D:\Pipa Verse\Pipa-Verse\tools\lojas_rodas" + "\\"
for g in ("gerar_bicicletaria.py", "gerar_loja_skate.py"):
    exec(open(B + g, encoding="utf-8").read(), {"__name__": "__fila__", "bpy": bpy, "SUFIXO": "_Centro", "ALT_PAREDE": 4.35, "PLACA_Z": 2.75})
import sys, importlib; sys.path.insert(0, B[:-1]); import rodas_lib as R; importlib.reload(R)

print(R.fotos("centro2", {"bikes": ((40, 0, 2.6), (86, 0, 180), 11), "cima": ((40, -2, 0), (0, 0, 0), 22), "dentro": ((43.6, -2.0, 1.8), (80, 0, 245), 3.2)}))
