import bpy, math
col = bpy.data.collections.get('Rotulos') or bpy.data.collections.new('Rotulos')
if col.name not in bpy.context.scene.collection.children: bpy.context.scene.collection.children.link(col)
for o in list(col.objects): bpy.data.objects.remove(o)
mt = bpy.data.materials.get('Rotulo') or bpy.data.materials.new('Rotulo'); mt.diffuse_color = (0.05, 0.05, 0.08, 1)
for nome, txt in (('Menino_antes', 'MENINO (como está)'), ('Menino_novo', 'MENINO NOVO'), ('Menina_nova', 'MENINA NOVA'), ('Menina_antes', 'MENINA (como está)')):
    cu = bpy.data.curves.new('R_' + nome, 'FONT'); cu.body = txt; cu.align_x = 'CENTER'; cu.size = 0.07
    o = bpy.data.objects.new('R_' + nome, cu); col.objects.link(o)
    o.location = (bpy.data.objects['Esq_' + nome].location.x, -0.1, 1.58); o.rotation_euler = (math.radians(90), 0, 0)
    o.data.materials.append(mt)
for c in bpy.context.view_layer.layer_collection.children: c.hide_viewport = False
for w in bpy.context.window_manager.windows:
    for a in w.screen.areas:
        if a.type == 'VIEW_3D':
            sp = a.spaces[0]; sp.shading.type = 'MATERIAL'; sp.overlay.show_overlays = True
            sp.overlay.show_bones = False
            r3 = sp.region_3d; r3.view_perspective = 'PERSP'
            r3.view_location = (0, 0, 0.8); r3.view_rotation = (0.7071, 0.7071, 0, 0); r3.view_distance = 4.2
            sp.lens = 50
bpy.ops.wm.save_mainfile()
import shutil; shutil.copy(bpy.data.filepath, bpy.data.filepath.replace('.blend', '_v1_2026-10-29.blend'))
print(bpy.data.filepath)
