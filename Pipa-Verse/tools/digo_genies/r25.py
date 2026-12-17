import bpy, sys, importlib
sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/digo_genies")
import vestir_digo as V, foto; importlib.reload(V); importlib.reload(foto)
V.deformar(V.trazer()); print(V.folga_pescoco(bpy.data.objects['Camiseta_Digo_M'])); print(V.esconder_pele())
for c in bpy.data.collections:
    lc = bpy.context.view_layer.layer_collection.children.get(c.name)
    if lc: lc.hide_viewport = c.name not in ('Digo_genies', 'Digo_cabeca', 'Digo_roupas', 'Esqueleto_Esq_Digo_genies')
G = ['Digo_genies', 'Digo_cabeca', 'Digo_roupas']
foto.ver('v6_frente', G, 'frente'); foto.ver('v6_lado', G, 'lado2'); foto.ver('v6_bermuda', G, 'frente', perto=((0, 0.0, 0.55), 0.8))
bpy.ops.wm.save_mainfile()
