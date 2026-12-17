import bpy, sys, importlib
B = r"D:\Pipa Verse\Pipa-Verse\tools\lojas_rodas" + "\\"
exec(open(B + "gerar_loja_skate.py", encoding="utf-8").read(), {"__name__": "__fila__", "bpy": bpy})
sys.path.insert(0, B[:-1]); import rodas_lib as R; importlib.reload(R)
X = 14.0
print(R.fotos("skate3", {"calcada": ((X + 3.8, 1.5, 0.6), (75, 0, 200), 3.0), "dentro_dir": ((X - 4.2, -2.0, 1.5), (85, 0, 95), 2.6), "placa": ((X, 0.3, 4.5), (88, 0, 180), 6)}))
