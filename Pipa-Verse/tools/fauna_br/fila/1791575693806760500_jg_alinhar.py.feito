import bpy, math
from mathutils import Vector, Matrix
col = bpy.data.collections["Jaguar"]; sc = bpy.context.scene; arm = [o for o in col.all_objects if o.type == 'ARMATURE'][0]
top = arm
while top.parent: top = top.parent
print("topo", top.name, "rot", tuple(round(math.degrees(x), 1) for x in top.rotation_euler), "loc", tuple(round(x, 3) for x in top.location), "esc", tuple(round(x, 3) for x in top.scale))
arm.animation_data.action = bpy.data.actions["jg_parado_a"]; sc.frame_set(0); bpy.context.view_layer.update(); P = arm.pose.bones
W = lambda n: arm.matrix_world @ P[n].head
fr = (W("Wrist_L_0146") + W("Wrist_R_0114")) / 2; tr = (W("Ankle_L_0222") + W("Ankle_R_0188")) / 2
d = fr - tr; ang = math.atan2(d.x, -d.y)          # quanto girar em Z para a frente apontar para −Y
print("frente-trás", tuple(round(x, 3) for x in d), "giro necessário %.1f°" % math.degrees(ang))
piv = Matrix.Translation((fr + tr) / 2); top.matrix_world = piv @ Matrix.Rotation(-ang, 4, "Z") @ piv.inverted() @ top.matrix_world; bpy.context.view_layer.update()
fr = (W("Wrist_L_0146") + W("Wrist_R_0114")) / 2; tr = (W("Ankle_L_0222") + W("Ankle_R_0188")) / 2; c = (fr + tr) / 2
g = [o for o in col.all_objects if o.type == 'MESH' and len(o.data.vertices) == 12656][0]
me = g.evaluated_get(bpy.context.evaluated_depsgraph_get()).to_mesh(); zmin = min((g.matrix_world @ v.co).z for v in me.vertices); g.evaluated_get(bpy.context.evaluated_depsgraph_get()).to_mesh_clear()
top.matrix_world = Matrix.Translation(Vector((-c.x, -c.y, -zmin))) @ top.matrix_world; bpy.context.view_layer.update()
fr = (W("Wrist_L_0146") + W("Wrist_R_0114")) / 2; tr = (W("Ankle_L_0222") + W("Ankle_R_0188")) / 2
print("depois: frente", tuple(round(x, 3) for x in fr), "trás", tuple(round(x, 3) for x in tr), "chão subiu %.1f mm" % (-zmin * 1000))
bpy.ops.wm.save_mainfile()
