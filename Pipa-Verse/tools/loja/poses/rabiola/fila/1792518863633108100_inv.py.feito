import bpy
G = bpy.data.objects["Genies"]
print(bpy.data.filepath)
print([b.name for b in G.pose.bones if "Right" in b.name and ("Arm" in b.name or "Hand" in b.name and "Thumb" in b.name or "Twist" in b.name)])
print([o.name for o in bpy.data.objects][:40])
print([a.name for a in bpy.data.actions])
d=bpy.data.objects["Default"]; print(len(d.data.vertices), [m.type for m in d.modifiers])
import collections
print(sorted(set(g.name for g in d.vertex_groups if "Right" in g.name and ("Arm" in g.name or "Hand" in g.name)))[:60])
