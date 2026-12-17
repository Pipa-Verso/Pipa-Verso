import bpy
o = bpy.data.objects['Digo_genies_6_pele']; a = o.modifiers[0].object; print('arm', a.name, a.data.pose_position, a.animation_data and a.animation_data.action)
ruins = [(p.name, tuple(round(x, 3) for x in p.rotation_quaternion), tuple(round(x, 3) for x in p.location), tuple(round(x,3) for x in p.scale)) for p in a.pose.bones if (p.rotation_quaternion.angle > 1e-3 or p.location.length > 1e-4 or abs(p.scale.x-1)>1e-3)]
print(len(ruins), ruins[:12])
