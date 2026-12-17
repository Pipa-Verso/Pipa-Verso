import bpy, sys, importlib, json
sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/digo_genies")
for n in ['Digo_genies_6_pele','Digo_cabeca','Camiseta_Digo_M','Bone_N1_Digo_M','Moletom_M5_Digo_M']:
    me = bpy.data.objects[n].data; print(n, [u.name for u in me.uv_layers], me.uv_layers.active.name if me.uv_layers.active else None)
import exportar_unity_digo as E; importlib.reload(E)
man = E.exportar()
print(json.dumps({k: man[k] for k in ('conjuntos', 'relatorio', 'faces')}, ensure_ascii=False))
print(json.dumps(man['materiais'], ensure_ascii=False))
