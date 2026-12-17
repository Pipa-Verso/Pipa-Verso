import bpy
from mathutils import Vector
arm = bpy.data.objects['Genies']; P = arm.pose.bones
o = bpy.data.objects['Opening_Metalic_0']; c = sum((o.matrix_world @ Vector(v) for v in o.bound_box), Vector()) / 8
print("abertura z (lata)", round(c.z, 3))
ms = [m for m in bpy.data.objects if m.type == 'MESH' and m.find_armature() == arm]
print("malhas do Genies:", [(m.name, len(m.data.vertices), m.hide_viewport, m.hide_get()) for m in ms][:12])
