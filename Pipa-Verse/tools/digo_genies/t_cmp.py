import bpy, json
a = bpy.data.objects['Esq_Digo_genies']
J = json.load(open(r"D:/Pipa Verse/Pipa-Verse/tools/digo_genies/juntas_genies.json"))
import math
d = [(n, (a.matrix_world @ a.data.bones[n].head_local - __import__('mathutils').Vector(v)).length) for n, v in J.items() if n in a.data.bones]
d.sort(key=lambda x: -x[1]); print(len(J), len(d), d[:8])
print('Molde/esqueletos', [o.name for o in bpy.data.objects if o.type == 'ARMATURE'])
b = a.data.bones['LeftArmTwist1Bind']; print(b.head_local, b.tail_local, b.matrix_local.to_quaternion())
