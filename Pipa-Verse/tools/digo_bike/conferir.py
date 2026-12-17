import bpy
print("arquivo", bpy.data.filepath)
for n in ("Digo_genies", "Digo_corpo", "Genies", "BMX_Azul"): print(n, n in bpy.data.objects)
print("ações do Digo:", sorted(a.name for a in bpy.data.actions if a.name.startswith("digo_")))
C = bpy.data.objects.get("Digo_corpo")
if C: print("grupos de dedo:", sum(1 for g in C.vertex_groups if "HandIndex" in g.name), "modificador:", [m.object.name for m in C.modifiers if m.type == 'ARMATURE'])
