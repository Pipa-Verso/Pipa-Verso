import bpy, shutil
r = bpy.data.objects.get("OF_filtro")
nomes = []
if r:
    for o in [r] + list(r.children_recursive):
        nomes.append(o.name)
    for n in nomes:
        bpy.data.objects.remove(bpy.data.objects[n], do_unlink=True)
print("removidos:", nomes)
print("sobrou filtro?", [o.name for o in bpy.data.objects if "filtro" in o.name.lower()])
bpy.ops.wm.save_mainfile()
src = bpy.data.filepath
dst = src.replace(".blend", "_APROVADO_2026-10-16.blend")
shutil.copy2(src, dst); print("salvo e copia:", dst)
