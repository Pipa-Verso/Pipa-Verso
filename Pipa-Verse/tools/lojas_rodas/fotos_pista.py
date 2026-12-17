import sys, importlib, bpy
sys.path.insert(0, r"D:\Pipa Verse\Pipa-Verse\tools\lojas_rodas")
import rodas_lib as R; importlib.reload(R)
for o in bpy.data.collections["GRIND"].objects: o.hide_set(True)
print(R.fotos("pista", {
  "geral": ((0, 0, 0.5), (58, 0, 210), 36),
  "qp_oeste": ((-13.5, 0, 0.8), (78, 0, 250), 9),
  "funbox": ((0, 0, 0.4), (70, 0, 200), 8),
  "escada": ((-6, -8.6, 0.6), (72, 0, 160), 7),
  "rail_bank": ((8, -7, 0.4), (70, 0, 150), 9),
  "coping_perto": ((-15.0, 2.0, 1.2), (70, 0, 230), 1.6),
}))
