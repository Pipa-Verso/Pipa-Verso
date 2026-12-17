import bpy, sys, importlib
B = r"D:\Pipa Verse\Pipa-Verse\tools\lojas_rodas" + "\\"
exec(open(B + "gerar_loja_skate.py", encoding="utf-8").read(), {"__name__": "__fila__", "bpy": bpy})
sys.path.insert(0, B[:-1]); import rodas_lib as R; importlib.reload(R)
print(R.fotos("skate4", {"dentro_dir": ((14 - 4.2, -2.0, 1.5), (85, 0, 95), 2.6)}))
