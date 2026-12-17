import bpy
from mathutils import Vector
BR = bpy.data.objects["BMX_Azul"]
print("BR", tuple(round(v,3) for v in BR.matrix_world.translation), BR.animation_data.action.name if BR.animation_data and BR.animation_data.action else None)
def cen(o): bb=[o.matrix_world@Vector(c) for c in o.bound_box]; return sum(bb,Vector())/8, min(v.z for v in bb), max(v.z for v in bb)
for o in sorted(BR.children, key=lambda o:o.name):
    c,z0,z1=cen(o); print(f"{o.name:22s} c=({c.x:+.3f},{c.y:+.3f},{c.z:+.3f}) z {z0:.3f}..{z1:.3f} rep={'repouso' in o}")
G=bpy.data.objects["Genies"]; print("G act", G.animation_data.action.name if G.animation_data and G.animation_data.action else None)
print("acoes bmx:", [a.name for a in bpy.data.actions if a.name.startswith(("bmx","pedalar_bmx","parado_bmx"))])
print("twist:", [b.name for b in G.pose.bones if "Twist" in b.name][:12])
print("hips parent:", G.pose.bones["Hips"].parent.name if G.pose.bones["Hips"].parent else None)
