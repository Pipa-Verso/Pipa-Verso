# Traz a Praça do Vento e a Laje Nova (cópias, sem mexer nos arquivos deles) para a prévia, na posição do jogo,
# SEM as casas/prédios genéricos que o plano_bairros.json troca. Ficam em Ctx_<bairro> com um Empty de deslocamento.
import bpy, json, os
R = r"D:\Pipa Verse\Pipa-Verse"
PLANO = json.load(open(R + r"\tools\casas_novas\plano_bairros.json", encoding="utf-8"))
TROCAR = {l["nome"] for l in PLANO["lotes"]}
BAIRROS = {"Praca": (R + r"\cenarios\Mapa Relo City\Praça do vento\Praca_do_Vento.blend", (771.0, 40.0, 0.0)),
           "Laje": (R + r"\cenarios\Mapa Relo City\Laje nova\Laje_Nova.blend", (-10.0, 323.0, 0.25))}
cena = bpy.context.scene
for bairro, (arq, off) in BAIRROS.items():
    nome_ctx = "Ctx_" + bairro
    old = bpy.data.collections.get(nome_ctx)
    if old: bpy.data.batch_remove(list(old.all_objects) + list(old.children_recursive) + [old])
    with bpy.data.libraries.load(arq, link=False) as (src, dst):
        dst.scenes = [src.scenes[0]]
    sc = dst.scenes[0]
    ctx = bpy.data.collections.new(nome_ctx); cena.collection.children.link(ctx)
    raiz = bpy.data.objects.new(nome_ctx + "_desloc", None); raiz.location = off; ctx.objects.link(raiz)
    excl = {lc.collection.name for lc in sc.view_layers[0].layer_collection.children if lc.exclude}
    for c in list(sc.collection.children):
        if c.name in excl: continue
        ctx.children.link(c)
    for o in list(sc.collection.objects): ctx.objects.link(o)
    todos = set(ctx.all_objects)
    fora = set()
    for o in todos:
        p = o
        while p:
            if p.name in TROCAR: fora.add(o); break
            p = p.parent
    bpy.data.batch_remove(list(fora))
    for o in ctx.all_objects:
        if o.parent is None and o != raiz:
            o.parent = raiz
    bpy.data.scenes.remove(sc)
    print(bairro, "contexto", len(ctx.all_objects), "objetos; tirados", len(fora))
