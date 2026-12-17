import sys, importlib, bpy
sys.path.insert(0, r"D:\Pipa Verse\Pipa-Verse\tools\lojas_rodas")
import rodas_lib as R; importlib.reload(R)
# esconde o contexto da casa (paredes do lado) só para olhar dentro
print(R.fotos("bikes", {
  "frente": ((0, 0, 3.0), (85, 0, 180), 13),
  "calcada": ((1.0, 0.5, 2.0), (80, 0, 215), 10),
  "placa": ((0, 0.3, 4.5), (88, 0, 180), 6),
  "dentro_porta": ((0, -1.9, 1.5), (82, 0, 180), 4.5),
  "dentro_esq": ((3.6, -2.0, 1.8), (80, 0, 245), 3.2),
  "dentro_dir": ((-3.8, -2.0, 1.4), (80, 0, 115), 3.2),
  "dentro_fundo": ((0, -3.2, 1.6), (85, 0, 180), 3.8),
}))
