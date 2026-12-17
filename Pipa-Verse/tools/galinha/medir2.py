import bpy
from mathutils import Vector
sc = bpy.context.scene
arm = bpy.data.objects["Object_5.001"]; rig = bpy.data.objects["chicken-rig"]
ac = bpy.data.actions["chicken-rig|rest"]
for ob in (arm, rig):
    ob.animation_data.action = ac; ob.animation_data.action_slot = [s for s in ac.slots if s.name_display == ob.name][0]
sc.frame_set(0)
M = arm.matrix_world
for pb in arm.pose.bones:
    h = M @ pb.head; t = M @ pb.tail
    print(f"{pb.name:20s} cab {tuple(round(x,1) for x in h)} ponta {tuple(round(x,1) for x in t)} escala {tuple(round(x,2) for x in pb.scale)}")
dg = bpy.context.evaluated_depsgraph_get()
for n in ("Object_30", "Object_24.001", "Object_25"):
    o = bpy.data.objects[n]; oe = o.evaluated_get(dg); me = oe.to_mesh(); vs = [o.matrix_world @ v.co for v in me.vertices]
    print(n, "min", [round(min(v[i] for v in vs),1) for i in range(3)], "max", [round(max(v[i] for v in vs),1) for i in range(3)]); oe.to_mesh_clear()
# galinha modelo: perfil das pernas (Object_22 dir / Object_24 esq): largura por altura
for n in ("Object_22", "Object_24"):
    o = bpy.data.objects[n]; vs = [o.matrix_world @ v.co for v in o.data.vertices]
    for z0 in (0.0, 0.03, 0.06, 0.1, 0.15, 0.2, 0.25, 0.28, 0.3):
        f = [v for v in vs if z0 <= v.z < z0 + 0.03]
        if f: print(n, f"z{z0:.2f}", "n", len(f), "x", round(min(v.x for v in f),3), round(max(v.x for v in f),3), "y", round(min(v.y for v in f),3), round(max(v.y for v in f),3))
# corpo: centro de massa por fatia de y (para achar pescoço/cabeça)
corpo = [bpy.data.objects[n] for n in ("Object_5","Object_6","Object_7","Object_8","Object_9","Object_10")]
vs = [o.matrix_world @ v.co for o in corpo for v in o.data.vertices[::7]]
for y0 in [x/10 for x in range(-10, 10)]:
    f = [v for v in vs if y0 <= v.y < y0 + 0.1]
    if f: print(f"y{y0:+.1f}", "n", len(f), "z", round(min(v.z for v in f),2), round(max(v.z for v in f),2), "x", round(min(v.x for v in f),2), round(max(v.x for v in f),2))
