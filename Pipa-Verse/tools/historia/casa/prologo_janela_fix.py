import bpy, os
from mathutils import Vector
O = bpy.data.objects
def bb(objs):
    pts = []
    for o in objs:
        if o.type == "MESH": pts += [o.matrix_world @ Vector(c) for c in o.bound_box]
    return Vector([min(p[i] for p in pts) for i in range(3)]), Vector([max(p[i] for p in pts) for i in range(3)])
c = O["Parede_Fundo_corte0"]; qa, qb = bb([O["Quadro001_Material #23_0"]]); ca, cb = bb([c])
c.location.x += (qa.x + qb.x) / 2 - (ca.x + cb.x) / 2
bpy.context.view_layer.update(); ca, cb = bb([c])
print("furo", round(ca.x,3), round(cb.x,3), "quadro", round(qa.x,3), round(qb.x,3))
bpy.context.preferences.filepaths.save_version = 0
bpy.ops.wm.save_as_mainfile(filepath=r"D:\Pipa Verse\Pipa-Verse\cenarios\prologo\Prologo_Quartos.blend")
bpy.ops.wm.save_as_mainfile(filepath=r"D:\Pipa Verse\Pipa-Verse\cenarios\prologo\Prologo_Quartos_APROVADO_2026-10-16.blend", copy=True)
# exporta só o quarto da criança para a espera (o Unity recebe fora do Play)
DEST = r"D:\Pipa Verse\Pipa-Verse\tools\historia\casa\export\Quarto_Crianca.glb"
for o in O: o.hide_set("_corte" in o.name or o.name == "Sol_Preview")
col = bpy.data.collections["Quarto_Crianca"]
bpy.ops.object.select_all(action="DESELECT")
sel = [o for o in col.all_objects if "_corte" not in o.name]
for o in sel: o.select_set(True)
bpy.context.view_layer.objects.active = sel[0]
bpy.ops.export_scene.gltf(filepath=DEST, use_selection=True, use_visible=True, export_apply=True, export_format="GLB", export_yup=True,
                          export_image_format="AUTO", export_lights=False, export_cameras=False)
print("exportado", round(os.path.getsize(DEST) / 1e6, 1), "MB")
