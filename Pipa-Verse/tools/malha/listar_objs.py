import bpy, collections
for arq in [r"D:\Pipa Verse\Pipa-Verse\cenarios\Mapa Relo City\Praça do vento\Praca_do_Vento.blend",
            r"D:\Pipa Verse\Pipa-Verse\cenarios\Mapa Relo City\Parque Solto\Parque_Solto.blend"]:
    with bpy.data.libraries.load(arq, link=True) as (src, dst): nomes = list(src.objects); cols = list(src.collections)
    pref = collections.Counter(n.split("_")[0] + "_" + (n.split("_")[1] if "_" in n else "") for n in nomes)
    print(arq.split("\\")[-1], len(nomes), "objetos; coleções:", cols[:40]); print(pref.most_common(60))
