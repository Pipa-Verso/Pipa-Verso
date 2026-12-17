import bpy, time
fora = [o for o in bpy.data.objects if o.library is None and o.type == 'MESH' and (
        (o.name.split(".")[0] == "Terreno" and any(c.name.startswith("Bairro_Arena") or c.name in [x.name for x in bpy.data.collections["Bairro_Arena"].children_recursive] for c in o.users_collection))
        or o.name.split(".")[0] == "Terreno_parque")]
print("chãos antigos retirados:", [o.name for o in fora])
if fora: bpy.data.batch_remove(ids=fora)
ETAPAS = ["terreno", "ruas", "arvores_morro"]
exec(compile(open("D:/Pipa Verse/Pipa-Verse/tools/uniao/terreno_ruas.py", encoding="utf-8").read(), "terreno_ruas.py", "exec"))
for n in ("Terreno_cidade",):
    o = bpy.data.objects.get(n)
    if o: bpy.data.objects.remove(o, do_unlink=True)
t = time.time(); bpy.context.preferences.filepaths.file_preview_type = 'NONE'; bpy.ops.wm.save_mainfile(); print("salvo em %.0fs" % (time.time() - t))
