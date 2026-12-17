import bpy, sys, importlib
sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/digo_hy"); import foto_lib as fl; importlib.reload(fl)
S = r"D:/Pipa Verse/Pipa-Verse/tools/digo_hy/saida/"
for o in list(bpy.data.objects): bpy.data.objects.remove(o)
x = 0
for nome in ['corpo/shape_12345', 'corpo/shape_777', 'cabeca/shape_12345', 'cabeca/shape_777']:
    bpy.ops.import_scene.gltf(filepath=S + nome + '.glb')
    o = bpy.context.selected_objects[0]; o.name = nome.replace('/', '_'); o.location.x = x; x += 1.3
    bpy.ops.object.shade_smooth()
    print(o.name, len(o.data.vertices), [round(d, 3) for d in o.dimensions])
bpy.ops.wm.save_as_mainfile(filepath=r"D:/Pipa Verse/Pipa-Verse/Animacoes/Blender/digo_hy_2026-10-21.blend")
