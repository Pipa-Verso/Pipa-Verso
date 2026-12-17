import bpy
def corrige(m):
    nt = m.node_tree; bs = [n for n in nt.nodes if n.type == 'BSDF_PRINCIPLED'][0]
    tex = [n for n in nt.nodes if n.type == 'TEX_IMAGE' and any(l.to_socket.name == 'Base Color' for l in n.outputs['Color'].links)][0]
    for l in list(bs.inputs['Alpha'].links): nt.links.remove(l)
    tex.image.alpha_mode = 'STRAIGHT'
    nt.links.new(tex.outputs['Alpha'], bs.inputs['Alpha'])
    m.surface_render_method = 'DITHERED'; m.use_backface_culling = False
    print("corrigido", m.name, tex.image.name)
for n in ("Palm_Tree_by_00amza.001", "MAT_FolhasArvoreVerde_001", "MAT_FolhasArvoreVerde.001"):
    corrige(bpy.data.materials[n])
for a in bpy.context.window_manager.windows[0].screen.areas:
    if a.type == 'VIEW_3D':
        for s in a.spaces:
            if s.type == 'VIEW_3D': print("viewport shading", s.shading.type)
CODE = open(r"D:\Pipa Verse\Pipa-Verse\tools\centro\foto_camera.py", encoding="utf-8").read()
exec(compile(CODE, "f", "exec"), {"bpy": bpy, "VISTA": "persp", "FOTO": "arvores_assets2", "POS": (424, -40, 6), "ALVO": (424, 0, 4), "MODO": "MATERIAL"})
print("engine", bpy.context.scene.render.engine)
