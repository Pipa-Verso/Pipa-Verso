import bpy, mathutils
D = r"D:/Pipa Verse/Pipa-Verse/Elementos Cenario/Dentro das torres/"
def caixa(objs):
    bb = [o.matrix_world @ mathutils.Vector(c) for o in objs if o.type == 'MESH' for c in o.bound_box]
    mn = [min(v[i] for v in bb) for i in range(3)]; mx = [max(v[i] for v in bb) for i in range(3)]
    return [round(v, 3) for v in mn], [round(v, 3) for v in mx], [round(mx[i] - mn[i], 3) for i in range(3)]
ref = bpy.data.collections.get("Ref_Assets_T3") or bpy.data.collections.new("Ref_Assets_T3")
if ref.name not in bpy.context.scene.collection.children: bpy.context.scene.collection.children.link(ref)
for o in list(ref.all_objects): bpy.data.objects.remove(o, do_unlink=True)
for arq in ("sofa_t3.glb", "balcao_recepcao_vazado_t3.glb"):
    antes = set(bpy.data.objects)
    bpy.ops.import_scene.gltf(filepath=D + arq)
    novos = [o for o in bpy.data.objects if o not in antes]
    for o in novos:
        for c in list(o.users_collection): c.objects.unlink(o)
        ref.objects.link(o)
    tri = sum(len(o.data.polygons) for o in novos if o.type == 'MESH')
    print(arq, "objs", len(novos), "faces", tri, "caixa", caixa(novos))
    for o in novos[:12]: print("   ", o.name, o.type, o.parent.name if o.parent else "-", [m.name for m in getattr(o.data, "materials", [])][:6] if o.type == 'MESH' else "")
# elevador: lista do .blend sem trazer ainda
with bpy.data.libraries.load(D + "Elevator_t3.blend", link=False) as (src, dst):
    print("Elevator_t3.blend objetos:", len(src.objects), src.objects[:60])
    print("  colecoes:", src.collections[:20], "acoes:", src.actions[:20])
