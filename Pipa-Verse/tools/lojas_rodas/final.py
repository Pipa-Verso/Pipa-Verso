import bpy, sys, importlib
B = r"D:\Pipa Verse\Pipa-Verse\tools\lojas_rodas" + "\\"
for g in ("gerar_bicicletaria.py", "gerar_loja_skate.py"):
    exec(open(B + g, encoding="utf-8").read(), {"__name__": "__fila__", "bpy": bpy})
sys.path.insert(0, B[:-1]); import rodas_lib as R; importlib.reload(R)
print(R.fotos("final", {"skate_dir": ((14 - 4.2, -2.0, 1.5), (85, 0, 95), 2.6), "bikes_dir": ((-4.2, -2.6, 0.7), (85, 0, 95), 1.6), "duas": ((7, 0, 2.8), (82, 0, 180), 26)}))
R.mostrar((7, 0, 2.8), (80, 0, 195), 24)
bpy.ops.wm.save_mainfile()
