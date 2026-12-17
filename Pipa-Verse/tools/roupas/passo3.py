# Passo 3: Fashion Kit oficial (peças prontas para o manequim), numa coleção escondida, para escolher golas/bolsos/botões/bonés
import bpy
from mathutils import Vector
antes = set(bpy.data.objects)
bpy.ops.import_scene.fbx(filepath=r"D:/Pipa Verse/Pipa-Verse/tools/roupas/genies_kit/genies_fashionKit.fbx")
novos = [o for o in bpy.data.objects if o not in antes]
c = bpy.data.collections.get('Genies_kit') or bpy.data.collections.new('Genies_kit')
if c.name not in bpy.context.scene.collection.children: bpy.context.scene.collection.children.link(c)
for o in novos:
    for cc in list(o.users_collection): cc.objects.unlink(o)
    c.objects.link(o)
bpy.context.view_layer.layer_collection.children['Genies_kit'].hide_viewport = True
for o in sorted(novos, key=lambda o: o.name):
    if o.type != 'MESH': continue
    P = [o.matrix_world @ Vector(v) for v in o.bound_box]
    lo = Vector(map(min, *P)); hi = Vector(map(max, *P))
    print(f"{o.name}: {len(o.data.polygons)} faces, tam {tuple(round(x,3) for x in (hi-lo))}, centro {tuple(round(x,2) for x in (hi+lo)/2)}")
bpy.ops.wm.save_mainfile()
