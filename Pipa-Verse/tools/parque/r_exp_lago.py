import bpy, os
from mathutils import Vector
dest = r"D:\Pipa Verse\Pipa-Verse\PipaVerse-Unity63\Assets\PipaVerse\Agua\TesteLago\lago_parque.glb"
lago = bpy.data.objects["Lago"]
sel = [lago] + list(lago.children_recursive)
for n in ("Terreno_parque", "Terreno_borda_lago", "Passeio_lago", "Ligacao_lago_contorno", "Ligacao_portao_lago", "Ligacao_pavilhao"):
    o = bpy.data.objects.get(n)
    if o: sel.append(o)
pav = bpy.data.objects.get("Pavilhao_apoio")
if pav: sel += [pav] + list(pav.children_recursive)
bpy.ops.object.select_all(action='DESELECT') if bpy.context.mode == 'OBJECT' else None
for o in bpy.data.objects: o.select_set(False)
for o in sel: o.select_set(True)
w = bpy.context.window_manager.windows[0]; a = [x for x in w.screen.areas if x.type == 'VIEW_3D'][0]
with bpy.context.temp_override(window=w, area=a, selected_objects=sel, active_object=lago):
    bpy.ops.export_scene.gltf(filepath=dest, export_format='GLB', use_selection=True, export_apply=True, export_yup=True,
                              export_extras=True, export_image_format='JPEG', export_jpeg_quality=90)
for o in sel: o.select_set(False)
print("exportado", len(sel), "objetos ->", dest, round(os.path.getsize(dest) / 1e6, 1), "MB")
ag = bpy.data.objects["Lago_agua"]; bb = [ag.matrix_world @ Vector(c) for c in ag.bound_box]
print("agua blender x", min(v.x for v in bb), max(v.x for v in bb), "y", min(v.y for v in bb), max(v.y for v in bb), "z", ag.matrix_world.translation.z)
