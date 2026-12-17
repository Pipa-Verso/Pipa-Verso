import bpy, os
R = r"D:\Pipa Verse\Pipa-Verse\cenarios\Mapa Relo City"
MAPAS = {"Arena": r"Arena Relo\Arena_Reelo.blend", "Centro": r"Centro\Centro_Reelo.blend", "LajeNova": r"Laje nova\Laje_Nova.blend",
         "Parque": r"Parque Solto\Parque_Solto.blend", "Praca": r"Praça do vento\Praca_do_Vento.blend"}
for nome, rel in MAPAS.items():
    with bpy.data.libraries.load(os.path.join(R, rel), link=True) as (src, dst):
        dst.scenes = list(src.scenes)[:1]
    sc = dst.scenes[0]; vl = sc.view_layers[0]
    print("==", nome, "cena", sc.name, "objetos soltos na raiz:", len(sc.collection.objects))
    def anda(lc, nivel):
        c = lc.collection
        n = len(c.all_objects)
        print("   " * nivel + f"- {c.name}  ({n} obj){'  [EXCLUIDA]' if lc.exclude else ''}{'  [oculta]' if lc.hide_viewport or c.hide_viewport else ''}")
        if nivel < 2:
            for k in lc.children: anda(k, nivel + 1)
    for k in vl.layer_collection.children: anda(k, 1)
    for o in list(sc.collection.objects)[:10]: print("      raiz:", o.name, o.type)
    for l in list(bpy.data.libraries): bpy.data.batch_remove(ids=[l])
