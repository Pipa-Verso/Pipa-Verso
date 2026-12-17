import bpy, sys, importlib
sys.path.insert(0, r"D:\Pipa Verse\Pipa-Verse\tools\lojas_rodas")
import rodas_lib as R; importlib.reload(R)
vl = bpy.context.view_layer
for lc in vl.layer_collection.children:
    if lc.name.startswith("_Fonte"): lc.exclude = True
col = R.L.colecao("_Teste"); R.L.limpar_colecao(col)
for i, c in enumerate(("Vermelha", "Lilas", "Azul", "Preta")):
    R.bmx(f"T_{c}", col, None, c, (i * 1.0, 0, 0))
    print(c, [round(v, 3) for v in R.tamanho_peca(c, "Front Wheel")], [round(v, 3) for v in R.tamanho_peca(c, "Bars")], [round(v, 3) for v in R.tamanho_peca(c, "Frameset")])
R.skate("T_Skate", col, None, (5, 0, 0), estampa=3)
R.skate("T_Skate2", col, None, (5.5, 0, 0.0), rot=(180, 0, 0), estampa=5)
bpy.context.view_layer.update()
a, b = R.bounds([o for o in col.all_objects if o.name.startswith("T_Azul")]); print("azul", a, b)
print(R.fotos("teste", {"bmx": ((2.5, 0, 0.4), (80, 0, 60), 5.5), "skate": ((5.25, 0, 0.1), (60, 0, 30), 1.6)}))
