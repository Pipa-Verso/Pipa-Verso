# Passo 2: manequim e guias de camada oficiais da Genies (LT1 rosa, LT2 azul, LB1 verde, HAT amarelo) para comparar
import bpy
for n in ('Genies_guias',):
    c = bpy.data.collections.get(n)
    if c:
        for o in list(c.objects): bpy.data.objects.remove(o, do_unlink=True)
antes = set(bpy.data.objects)
bpy.ops.import_scene.fbx(filepath=r"D:/Pipa Verse/Pipa-Verse/tools/roupas/genies_kit/genies_mannequin_guides.fbx")
novos = [o for o in bpy.data.objects if o not in antes]
c = bpy.data.collections.get('Genies_guias') or bpy.data.collections.new('Genies_guias')
if c.name not in bpy.context.scene.collection.children: bpy.context.scene.collection.children.link(c)
from mathutils import Vector
for o in novos:
    for cc in list(o.users_collection): cc.objects.unlink(o)
    c.objects.link(o)
for o in novos:
    lo = [o.matrix_world @ Vector(v) for v in o.bound_box] if o.type == 'MESH' else []
    zs = [p.z for p in lo]; xs = [p.x for p in lo]; ys = [p.y for p in lo]
    print(o.name, o.type, o.parent.name if o.parent else '-', len(o.data.vertices) if o.type == 'MESH' else '', 
          f"x {min(xs):.3f}..{max(xs):.3f} y {min(ys):.3f}..{max(ys):.3f} z {min(zs):.3f}..{max(zs):.3f}" if lo else '', tuple(round(v,3) for v in o.scale))
# nosso corpo
import numpy as np
for n in ('Corpo_F_6_pele', 'Corpo_M_6_pele'):
    o = bpy.data.objects[n]; P = np.array([o.matrix_world @ v.co for v in o.data.vertices])
    print(n, P.min(0).round(3), P.max(0).round(3))
bpy.ops.wm.save_mainfile()
