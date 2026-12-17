import bpy, math
v=bpy.data.objects['vassoura']
zs={}
for p in v.data.vertices:
    z=round(p.co.z,2); r=math.hypot(p.co.x,p.co.y); zs.setdefault(z,[]).append(r)
for z in sorted(zs): print(z, len(zs[z]), round(max(zs[z]),4), round(min(zs[z]),4))
g=bpy.data.objects['Genies']; print("genies loc",tuple(g.location), tuple(g.rotation_euler), g.rotation_mode)
print("mat vassoura", [list(map(lambda x: round(x,3), r)) for r in v.matrix_world])
