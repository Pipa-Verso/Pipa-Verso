import bpy
antes = set(bpy.data.objects)
w = bpy.context.window_manager.windows[0]
a = [x for x in w.screen.areas if x.type == 'VIEW_3D'][0]
with bpy.context.temp_override(window=w, area=a):
    bpy.ops.import_scene.gltf(filepath=r"D:\Pipa Verse\Pipa-Verse\Elementos Cenario\Arvores\palm_tree_png_realistic.glb")
novos = [o for o in bpy.data.objects if o not in antes]
for o in novos:
    print(o.name, o.type, o.dimensions[:], o.data.name if o.data else "", len(o.data.polygons) if o.type == 'MESH' else "")
    if o.type == 'MESH':
        for mt in o.data.materials:
            print(" mat", mt.name, mt.blend_method if hasattr(mt, "blend_method") else "", [ (n.type, n.image.name if getattr(n, 'image', None) else '') for n in mt.node_tree.nodes])
