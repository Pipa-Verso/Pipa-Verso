import sys, importlib, bpy
sys.path.insert(0, r"D:\Pipa Verse\Pipa-Verse\tools\lojas_rodas")
import rodas_lib as R; importlib.reload(R)
X = 14.0
print(R.fotos("skate", {
  "frente": ((X, 0, 3.0), (85, 0, 180), 13),
  "placa": ((X, 0.3, 4.5), (88, 0, 180), 6),
  "calcada": ((X + 1.0, 0.5, 2.0), (80, 0, 215), 10),
  "dentro_porta": ((X, -1.9, 1.5), (82, 0, 180), 4.5),
  "dentro_esq": ((X + 3.6, -2.0, 1.6), (80, 0, 245), 3.2),
  "dentro_dir": ((X - 3.8, -2.0, 1.4), (80, 0, 115), 3.2),
  "dentro_fundo": ((X, -3.2, 1.5), (80, 0, 180), 2.6),
}))
print(R.fotos("bikes2", {"placa": ((0, 0.3, 4.5), (88, 0, 180), 6), "dentro_fundo": ((0, -3.2, 1.5), (80, 0, 180), 2.6), "dentro_esq": ((3.6, -2.0, 1.8), (80, 0, 245), 3.2)}))
import fachadas_lib as L
for n in ("SIGN_ReeloSkate",):
    c = bpy.data.collections[n]; dg = bpy.context.evaluated_depsgraph_get(); top = []
    for o in c.all_objects:
        if o.type == 'MESH': top.append((len(o.evaluated_get(dg).data.polygons), o.name))
    print(sorted(top)[-8:])
