# Exporta a casa APROVADA (16/10/2026) num .glb só (quarto + baú + garagem), modificadores aplicados (furo da janela).
# Origem = canto do piso do quarto no Blender (0, 0, 0); a garagem fica em x negativo. Vai para a pasta de espera;
# o Unity recebe a cópia quando estiver fora do Play.
import bpy, os
DEST = r"D:\Pipa Verse\Pipa-Verse\tools\historia\casa\export\Casa_G129.glb"
sel = []
for o in bpy.data.objects:
    ok = ("_corte" not in o.name) and o.type != "LIGHT" and any(c.name in ("Quarto_Crianca", "Bau_Casa", "Garagem") for c in o.users_collection)
    o.hide_set(not ok)
    if ok: sel.append(o)
bpy.ops.object.select_all(action="DESELECT")
for o in sel: o.select_set(True)
bpy.context.view_layer.objects.active = sel[0]
bpy.ops.export_scene.gltf(filepath=DEST, use_selection=True, use_visible=True, export_apply=True, export_format="GLB",
                          export_yup=True, export_image_format="JPEG", export_jpeg_quality=88, export_lights=False, export_cameras=False)
bpy.ops.object.select_all(action="DESELECT")
for o in bpy.data.objects: o.hide_set(False)
for o in bpy.data.objects:
    if "_corte" in o.name or o.type == "LIGHT": o.hide_set(True)
print(len(sel), "objetos ->", DEST, round(os.path.getsize(DEST) / 1e6, 1), "MB")
