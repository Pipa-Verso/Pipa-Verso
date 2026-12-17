# Exporta a oficina APROVADA do quintal do Digo (16/10/2026) em coordenadas do mundo (mesmo referencial do Vila do Relo.blend).
import bpy, os
DEST = r"D:\Pipa Verse\Pipa-Verse\tools\historia\casa\export\Oficina_Quintal_G125.glb"
cols = ("Oficina_assets", "Oficina_Quintal")
sel = [o for o in bpy.data.objects if any(c.name in cols for c in o.users_collection) and o.type in ("MESH", "EMPTY")]
vis = {o.name: o.hide_get() for o in bpy.data.objects}
for o in bpy.data.objects: o.hide_set(o not in sel)
bpy.ops.object.select_all(action="DESELECT")
for o in sel: o.select_set(True)
bpy.context.view_layer.objects.active = sel[0]
bpy.ops.export_scene.gltf(filepath=DEST, use_selection=True, use_visible=True, export_apply=True, export_format="GLB", export_yup=True,
                          export_image_format="JPEG", export_jpeg_quality=88, export_lights=False, export_cameras=False)
for o in bpy.data.objects: o.hide_set(vis.get(o.name, False))
bpy.ops.object.select_all(action="DESELECT")
import mathutils
pts = [o.matrix_world @ mathutils.Vector(c) for o in sel if o.type == "MESH" for c in o.bound_box]
mn = [round(min(p[i] for p in pts), 2) for i in range(3)]; mx = [round(max(p[i] for p in pts), 2) for i in range(3)]
print(len(sel), "objetos ->", round(os.path.getsize(DEST) / 1e6, 1), "MB; caixa Blender", mn, mx)
