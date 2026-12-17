import bpy, mathutils, math, sys
sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/elevador")
import importlib, foto_lib; importlib.reload(foto_lib)
D = r"D:/Pipa Verse/Pipa-Verse/Elementos Cenario/Dentro das torres/Elevator_t3.blend"
col = bpy.data.collections.get("Comparar_Original") or bpy.data.collections.new("Comparar_Original")
if col.name not in bpy.context.scene.collection.children: bpy.context.scene.collection.children.link(col)
for o in list(col.all_objects): bpy.data.objects.remove(o, do_unlink=True)
with bpy.data.libraries.load(D, link=False) as (src, dst):
    dst.objects = list(src.objects)
objs = [o for o in dst.objects if o]
for o in objs: col.objects.link(o)
bpy.context.view_layer.update()
for o in objs:
    print(o.name, "mods", [(m.type, m.name) for m in o.modifiers], "oculto_no_arquivo", o.hide_get(), o.hide_viewport, "verts", len(o.data.vertices) if o.type == 'MESH' else "")
cab = [o for o in objs if o.name.startswith("Cabin")][0]
vs = [cab.matrix_world @ v.co for v in cab.data.vertices]
c = mathutils.Vector(((min(v.x for v in vs) + max(v.x for v in vs)) / 2, (min(v.y for v in vs) + max(v.y for v in vs)) / 2, min(v.z for v in vs)))
alvo = mathutils.Vector((440.0, 520.0, 0.15))
for o in objs:
    mw = o.matrix_world.copy(); mw.translation += alvo - c; o.matrix_world = mw
bpy.context.view_layer.update()
# mesma vista relativa: dentro da cabine, olhando o fundo (−Y), e de fora olhando a frente
foto_lib.foto("h1_original_dentro", (440.0, 520.0 - 0.86, 1.5), 1.1, 180, 0, lente=14)
foto_lib.foto("h2_original_fora", (440.0, 520.0, 1.3), 5, 200, 12, lente=24)
foto_lib.foto("h3_original_dentro_lado", (440.0, 520.0, 1.4), 0.9, 120, 0, lente=14)
foto_lib.foto("h4_minha_dentro_lado", (413.9, 464.2 + 0.0, 1.4), 0.9, 120, 0, lente=14)
foto_lib.foto("h5_minha_fora", (413.9, 464.2, 1.3), 5, 200, 12, lente=24)
