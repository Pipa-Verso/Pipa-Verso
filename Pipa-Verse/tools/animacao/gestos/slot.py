import bpy
for a in bpy.data.actions:
    if any(s.identifier == 'OBGenies' for s in a.slots) and not a.name.startswith(('kb_', 'subir', 'descer', 'travessia')):
        print(a.name, [s.identifier for s in a.slots], tuple(int(x) for x in a.frame_range))
print("ossos npc_rig:", [b.name for b in bpy.data.objects['npc_rig'].data.bones][:32])
