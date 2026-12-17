# Fusca (modelo de gmod com esqueleto): a malha só fica certa com o esqueleto aplicado. Reimporta e "assa" a malha avaliada
# (modificador Armature + matriz de mundo) em cada objeto, depois apaga o esqueleto.
import bpy, os
from mathutils import Matrix, Vector
col = bpy.data.collections["Fusca"]
bpy.data.batch_remove(ids=list(col.all_objects))
antes = set(bpy.data.objects)
bpy.ops.import_scene.gltf(filepath=r"D:\Pipa Verse\Pipa-Verse\Elementos Cenario\Carros\68_vw_beetle_bumblebee_skin_gmod.glb")
novos = [o for o in bpy.data.objects if o not in antes]
for o in novos:
    for c in list(o.users_collection): c.objects.unlink(o)
    col.objects.link(o)
vl = bpy.context.view_layer; vl.update(); dg = bpy.context.evaluated_depsgraph_get()
ms = [o for o in novos if o.type == 'MESH' and not o.name.startswith("Icosphere")]
assados = []
for o in ms:
    me = bpy.data.meshes.new_from_object(o.evaluated_get(dg), preserve_all_data_layers=True, depsgraph=dg)
    me.transform(o.matrix_world)
    n = bpy.data.objects.new("F_" + o.name, me); col.objects.link(n); assados.append(n)
bpy.data.batch_remove(ids=[o for o in novos])
vl.update()
cs = [v.co for o in assados for v in o.data.vertices]
mn = Vector([min(c[k] for c in cs) for k in range(3)]); mx = Vector([max(c[k] for c in cs) for k in range(3)])
print("Fusca assado:", len(assados), "malhas, tamanho", tuple(round(v, 2) for v in mx - mn))
c0 = (mn + mx) / 2
for o in assados: o.data.transform(Matrix.Translation(Vector((0 - c0.x, -c0.y, -mn.z))))
w = bpy.context.window_manager.windows[0]; a = [x for x in w.screen.areas if x.type == 'VIEW_3D'][0]; r = [x for x in a.regions if x.type == 'WINDOW'][0]
rv = a.spaces.active.region_3d
rv.view_location = Vector((17, 0, 1.5)); rv.view_distance = 40; rv.view_rotation = Vector((0.15, -0.9, 0.35)).normalized().to_track_quat('Z', 'Y')
with bpy.context.temp_override(window=w, area=a, region=r): bpy.ops.render.opengl(view_context=True)
bpy.data.images["Render Result"].save_render(r"D:\Pipa Verse\Pipa-Verse\tools\carros\f_prep.png")
bpy.ops.wm.save_mainfile()
