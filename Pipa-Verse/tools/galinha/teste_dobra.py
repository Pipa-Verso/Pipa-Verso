import bpy, math
from mathutils import Vector, Quaternion
g = bpy.data.objects["Galinha"]; arm = bpy.data.objects["Galinha_rig"]
# vértices sem peso -> osso mais perto
def dist_seg(p, a, b):
    ab = b - a; t = max(0, min(1, (p - a).dot(ab) / ab.length_squared)); return (a + ab * t - p).length
n = 0
for v in g.data.vertices:
    if sum(x.weight for x in v.groups) < 1e-4:
        bn = min(arm.data.bones, key=lambda b: dist_seg(v.co, b.head_local, b.tail_local))
        g.vertex_groups[bn.name].add([v.index], 1.0, 'REPLACE'); n += 1
print("corrigidos", n)
# resumo: em que altura cada grupo pega
for vg in g.vertex_groups:
    zs = [v.co.z for v in g.data.vertices for x in v.groups if x.group == vg.index and x.weight > 0.5]
    if zs: print(f"{vg.name:10s} n{len(zs):5d} z {min(zs):.3f}..{max(zs):.3f}")
# pose de teste
for pb in arm.pose.bones: pb.rotation_mode = 'XYZ'; pb.rotation_euler = (0, 0, 0)
arm.pose.bones["pescoco"].rotation_euler = (math.radians(-50), 0, 0)
arm.pose.bones["coxa.E"].rotation_euler = (math.radians(-40), 0, 0)
arm.pose.bones["perna.E"].rotation_euler = (math.radians(60), 0, 0)
arm.pose.bones["canela.E"].rotation_euler = (math.radians(-40), 0, 0)
arm.pose.bones["dedos.E"].rotation_euler = (math.radians(40), 0, 0)
bpy.context.view_layer.update()
for vista in ("lado", "tres4"):
    COL="Galinha"; VISTA=vista; NOME="dobra_" + vista; OBJS=["Galinha"]
    exec(open(r"D:\Pipa Verse\Pipa-Verse\tools\galinha\foto.py", encoding="utf-8").read())
for pb in arm.pose.bones: pb.rotation_euler = (0, 0, 0)
bpy.ops.wm.save_mainfile()
