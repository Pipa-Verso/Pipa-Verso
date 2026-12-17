import bpy, bmesh, os
from mathutils import Vector
G = bpy.data.objects["Genies"]; O = G.matrix_world.translation.copy(); O.z = 0
col = bpy.data.collections["Mot_Onibus"]; sc = bpy.context.scene
G.hide_set(True); bpy.data.objects["Default"].hide_set(True)
me = bpy.data.meshes.new("corte_on"); bm = bmesh.new(); bmesh.ops.create_cube(bm, size=1); bm.to_mesh(me); bm.free()
cort = bpy.data.objects.new("corte_onibus", me); sc.collection.objects.link(cort); cort.location = O + Vector((0, 0, 2.55 + 5)); cort.scale = (10, 30, 10); cort.hide_set(True)
mods = []
for o in col.all_objects:
    if o.type == 'MESH' and o.data.polygons:
        m = o.modifiers.new("corte_foto", 'BOOLEAN'); m.operation = 'DIFFERENCE'; m.object = cort; m.solver = 'FLOAT'; mods.append((o, m))
w = bpy.context.window_manager.windows[0]; ar = [x for x in w.screen.areas if x.type == 'VIEW_3D'][0]; r = [x for x in ar.regions if x.type == 'WINDOW'][0]
sp = ar.spaces.active; sp.shading.type = 'MATERIAL'; sp.overlay.show_overlays = False; rv = sp.region_3d; rv.view_perspective = 'PERSP'; sp.lens = 35
for nome, loc, dist, d in (("onibus_cabine_cima", (0.0, -4.3, 1.5), 4.5, (0.05, 0.3, 1)), ("onibus_cabine_persp", (0.5, -4.5, 1.5), 3.5, (-0.5, 0.7, 0.6)), ("onibus_cabine_lado", (0.6, -4.5, 1.6), 3.0, (-1, 0.15, 0.25))):
    rv.view_location = O + Vector(loc); rv.view_distance = dist; rv.view_rotation = Vector(d).normalized().to_track_quat('Z', 'Y')
    with bpy.context.temp_override(window=w, area=ar, region=r): bpy.ops.render.opengl(view_context=True)
    bpy.data.images["Render Result"].save_render(os.path.join(r"D:\Pipa Verse\Pipa-Verse\tools\motorista\fotos", nome + ".png"))
for o, m in mods: o.modifiers.remove(m)
bpy.data.objects.remove(cort)
G.hide_set(False); bpy.data.objects["Default"].hide_set(False)
