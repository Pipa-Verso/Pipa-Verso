import bpy
from mathutils import Vector
ARQ = "D:/Pipa Verse/Pipa-Verse/Roupas/Quebrada/Tenis_QuebradaStore.blend"
antes = set(bpy.data.objects)
with bpy.data.libraries.load(ARQ, link=False) as (src, dst):
    dst.objects = ['Tenis_T2_M', 'Corpo_M_6_pele']
novos = [o for o in bpy.data.objects if o not in antes]
for o in novos:
    print(o.name, o.type, "pai", o.parent.name if o.parent else None, o.parent_type, o.parent_bone, "mw", [[round(c, 3) for c in r] for r in o.matrix_world])
    if o.type == 'MESH':
        cs = [v.co for v in o.data.vertices]
        print("   bbox local x", round(min(c.x for c in cs), 3), round(max(c.x for c in cs), 3), "y", round(min(c.y for c in cs), 3), round(max(c.y for c in cs), 3), "z", round(min(c.z for c in cs), 3), round(max(c.z for c in cs), 3), "grupos", [g.name for g in o.vertex_groups][:12], "mods", [(m.type, m.object.name if getattr(m, 'object', None) else None) for m in o.modifiers])
    if o.type == 'ARMATURE':
        for b in ('Hips', 'LeftFootBind', 'LeftToeBaseBind', 'LeftFoot'):
            if b in o.data.bones: print("   ", b, [round(c, 4) for c in o.data.bones[b].head_local])
for o in novos: bpy.data.objects.remove(o)
t = bpy.data.objects['Tenis_P01c']; G = bpy.data.objects['Genies']
print("Genies bones com Bind no pé:", [b.name for b in G.data.bones if 'Foot' in b.name or 'Toe' in b.name])
