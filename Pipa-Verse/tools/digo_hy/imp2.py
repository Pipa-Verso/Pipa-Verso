import bpy, sys, importlib
sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/digo_hy"); import foto_lib as fl; importlib.reload(fl)
S = r"D:/Pipa Verse/Pipa-Verse/tools/digo_hy/saida/cabeca4/"
for o in list(bpy.data.objects):
    if o.name.startswith('cabeca_'): bpy.data.objects.remove(o)
for o in bpy.data.objects: o.hide_set(True)
novos = []
for i, s in enumerate([12345, 777, 2024]):
    bpy.ops.import_scene.gltf(filepath=S + f'red_{s}.glb')
    o = bpy.context.selected_objects[0]; o.name = f'c4_{s}'; o.location = (20 + i * 2.4, 0, 0)
    d = o.modifiers.new('dec', 'DECIMATE'); d.ratio = 1.0
    bpy.context.view_layer.objects.active = o; bpy.ops.object.modifier_apply(modifier='dec'); bpy.ops.object.shade_smooth()
    novos.append(o); print(o.name, len(o.data.vertices), [round(v, 3) for v in o.dimensions])
for o in novos:
    for oo in novos: oo.hide_set(oo is not o)
    c = o.matrix_world.translation
    for nm, yaw, p in [('frente', 0, 0), ('lado', 90, 0), ('costas', 180, 0), ('tres4', 35, 10), ('cima_tras', 150, 35)]:
        fl.render(f'c4_{o.name}_{nm}', (c.x, c.y, c.z), 4.2, yaw, p, modo='SOLID', lente=50, res=(800, 800))
for o in novos: o.hide_set(False)
bpy.ops.wm.save_mainfile()
