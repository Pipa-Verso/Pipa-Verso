# põe de volta na cena o esqueleto T e a malha (o passo 3 guarda os dois numa coleção excluída)
import bpy
col = bpy.data.collections["Digo_novo"]
for n in ("Digo_novo_malha",):
    o = bpy.data.objects[n]
    if col not in o.users_collection: col.objects.link(o)
    for c in list(o.users_collection):
        if c != col: c.objects.unlink(o)
print("ok")
