import bpy
print([ (a.name, tuple(map(int,a.frame_range))) for a in bpy.data.actions])
print([o.name for o in bpy.context.scene.objects][:40])
