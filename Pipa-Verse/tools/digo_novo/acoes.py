import bpy
n = sorted(a.name for a in bpy.data.actions)
print(len(n)); print(", ".join(x for x in n if 'APROVADA' not in x))
