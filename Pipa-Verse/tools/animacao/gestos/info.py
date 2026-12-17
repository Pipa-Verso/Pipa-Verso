import bpy
arm = [o for o in bpy.data.objects if o.type == 'ARMATURE']
print("armaduras:", [(a.name, len(a.data.bones)) for a in arm])
print("ações:", sorted(a.name for a in bpy.data.actions)[:80])
print("cena:", bpy.context.scene.name, bpy.context.scene.frame_start, bpy.context.scene.frame_end, bpy.context.scene.render.fps)
a = arm[0]
print("ação ativa:", a.animation_data.action.name if a.animation_data and a.animation_data.action else None)
print("ossos braço:", [b.name for b in a.data.bones if 'Right' in b.name and ('Arm' in b.name or 'Hand' in b.name or 'Shoulder' in b.name)][:20])
