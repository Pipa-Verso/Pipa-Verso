import bpy
print(bpy.data.filepath)
print("objs", [o.name for o in bpy.data.objects if o.name in ("Genies", "Default", "unified-face")])
print("acoes", sorted(a.name for a in bpy.data.actions if a.name.startswith(("reacao_", "kb_guarda"))))
print("fps", bpy.context.scene.render.fps)
