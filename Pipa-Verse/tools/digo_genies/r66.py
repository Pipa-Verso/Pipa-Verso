import bpy, sys, importlib
sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/digo_genies")
import vestir_digo as V, conjuntos as CJ, foto
for m in (V, CJ, foto): importlib.reload(m)
for n in (1, 2, 3):
    objs = CJ.trazer(n); print(n, [o.name for o in objs], [len(o.data.vertices) for o in objs])
    print(V.deformar(objs))
for n in (1, 2, 3):
    CJ.mostrar(n)
    G = ['Digo_genies', 'Digo_cabeca', 'Digo_roupas', f'Digo_conj{n}']
    for v in ('frente', '34', 'costas'): foto.ver(f'c{n}_0_{v}', G, v)
CJ.mostrar(0)
bpy.ops.wm.save_mainfile()
