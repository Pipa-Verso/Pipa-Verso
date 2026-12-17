import bpy
from mathutils import Vector, Quaternion
bpy.context.view_layer.update()
col = bpy.data.collections["Mot_Fusca"]
for o in col.all_objects:
    if o.type != 'MESH' or not o.data.polygons: continue
    cs = [o.matrix_world @ Vector(c) for c in o.bound_box]
    mn = Vector([min(c[k] for c in cs) for k in range(3)]); mx = Vector([max(c[k] for c in cs) for k in range(3)])
    print(o.name[:16], [m.name for m in o.data.materials][:1], "centro", tuple(round(v, 2) for v in (mn + mx) / 2), "tam", tuple(round(v, 2) for v in mx - mn), len(o.data.polygons))
# foto do interior: esconde a lataria/vidros/cromados externos
oc = []
for o in col.all_objects:
    ms = " ".join(m.name for m in o.data.materials if m) if o.type == 'MESH' else ""
    if any(k in ms for k in ("skin", "nodamage", "glass", "chrome", "black", "lights", "undercarriage")): o.hide_set(True); oc.append(o.name)
bpy.data.objects["Genies"].hide_set(True); bpy.data.objects["Default"].hide_set(True)
w = bpy.context.window_manager.windows[0]; ar = [x for x in w.screen.areas if x.type == 'VIEW_3D'][0]; r = [x for x in ar.regions if x.type == 'WINDOW'][0]
sp = ar.spaces.active; sp.shading.type = 'MATERIAL'; sp.overlay.show_overlays = False; rv = sp.region_3d
for nome, loc, dist, rot, persp in (("fusca_int_topo", (0, 0, 0.8), 4.5, Quaternion((1, 0, 0, 0)), 'ORTHO'), ("fusca_int_lado", (0.3, -0.2, 0.8), 3.5, Vector((1, 0, 0.15)).normalized().to_track_quat('Z', 'Y'), 'ORTHO'),
                                     ("fusca_int_persp", (0.3, -0.4, 0.8), 2.5, Vector((-0.6, 0.6, 0.6)).normalized().to_track_quat('Z', 'Y'), 'PERSP')):
    rv.view_perspective = persp; rv.view_location = Vector(loc); rv.view_distance = dist; rv.view_rotation = rot
    with bpy.context.temp_override(window=w, area=ar, region=r): bpy.ops.render.opengl(view_context=True)
    bpy.data.images["Render Result"].save_render(rf"D:\Pipa Verse\Pipa-Verse\tools\motorista\fotos\{nome}.png")
for n in oc: bpy.data.objects[n].hide_set(False)
bpy.data.objects["Genies"].hide_set(False); bpy.data.objects["Default"].hide_set(False)
rv.view_perspective = 'PERSP'
