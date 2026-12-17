import bpy
from mathutils import Vector
print("objs:", [o.name for o in bpy.data.objects if o.name in ('Genies', 'Default', 'BMX_Azul', 'BMX_Vermelha', 'BMX_Lilas', 'BMX_Preta')])
G = bpy.data.objects['Genies']; print("Genies", tuple(round(x, 3) for x in G.matrix_world.translation))
for n in ('BMX_Azul', 'BMX_Vermelha', 'BMX_Lilas', 'BMX_Preta'):
    o = bpy.data.objects.get(n)
    if o: print(n, tuple(round(x, 3) for x in o.matrix_world.translation), "rot", tuple(round(x, 2) for x in o.matrix_world.to_euler()), "visível", o.visible_get(), "filhos", len(o.children))
b = bpy.data.objects['BMX_Azul']; print([c.name for c in b.children][:30])
for c in b.children:
    if c.name.startswith('Grip') or c.name.startswith('Bars'):
        bb = [c.matrix_world @ Vector(v) for v in c.bound_box]; m = sum(bb, Vector()) / 8; print(c.name, tuple(round(x, 3) for x in m))
print("acoes bmx:", sorted(a.name for a in bpy.data.actions if 'bmx' in a.name)[:20])
