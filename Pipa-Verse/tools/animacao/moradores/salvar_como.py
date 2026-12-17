import bpy
p = "D:/Pipa Verse/Pipa-Verse/Animacoes/Blender/golpes_genies_moradores_2026-10-16.blend"
bpy.ops.wm.save_as_mainfile(filepath=p)
print("arquivo:", bpy.data.filepath)
print("objetos:", [o.name for o in bpy.data.objects][:30])
print("acoes:", len(bpy.data.actions), sorted(a.name for a in bpy.data.actions if "APROVADA" in a.name)[:80])
print("fps", bpy.context.scene.render.fps)
