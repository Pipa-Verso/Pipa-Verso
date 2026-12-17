import bpy, bmesh
from mathutils import Vector, Matrix
lib_src = bpy.data.collections["Arvores_glb"]
lib = bpy.data.collections["Biblioteca_assets"]
bpy.context.view_layer.update()
mapa = {"arvore_tree1.glb": "LIB_ArvoreGLB_1", "arvore_tree2.glb": "LIB_ArvoreGLB_2", "teste_arvore_2.glb": "LIB_ArvoreGLB_3",
        "teste_arvore_4.glb": "LIB_ArvoreGLB_4", "palm_tree_png_realistic.glb": "LIB_PalmeiraGLB"}
alt = {}
for f, novo in mapa.items():
    ms = [o for o in lib_src.objects if o.type == 'MESH' and o["glb"] == f]
    bm = bmesh.new(); mats = []
    for o in ms:
        me = o.data.copy(); me.transform(o.matrix_world)
        # reindexa materiais para a lista comum
        idx = []
        for m in me.materials:
            if m not in mats: mats.append(m)
            idx.append(mats.index(m))
        for p in me.polygons: p.material_index = idx[p.material_index] if idx else 0
        bm.from_mesh(me); bpy.data.meshes.remove(me)
    me = bpy.data.meshes.get(novo)
    if me: me.name = novo + "_velho"
    me = bpy.data.meshes.new(novo); bm.to_mesh(me); bm.free()
    for m in mats: me.materials.append(m)
    vs = [v.co for v in me.vertices]
    mn = Vector([min(v[i] for v in vs) for i in range(3)]); mx = Vector([max(v[i] for v in vs) for i in range(3)])
    # centro do tronco: média XY dos vértices nos 5 % mais baixos
    baixo = [v for v in vs if v.z < mn.z + 0.05 * (mx.z - mn.z)]
    cx = sum(v.x for v in baixo) / len(baixo); cy = sum(v.y for v in baixo) / len(baixo)
    me.transform(Matrix.Translation((-cx, -cy, -mn.z)))
    ob = bpy.data.objects.get(novo) or bpy.data.objects.new(novo, me)
    ob.data = me; ob.matrix_world = Matrix.Identity(4)
    if ob.name not in lib.objects: lib.objects.link(ob)
    for m in mats:
        if m.use_nodes:
            nt = m.node_tree; bs = next((n for n in nt.nodes if n.type == 'BSDF_PRINCIPLED'), None)
            ti = next((n for n in nt.nodes if n.type == 'TEX_IMAGE' and n.image), None)
            if bs and ti and not bs.inputs["Alpha"].is_linked and "olha" in m.name or "Leaves" in m.name or "Palm" in m.name:
                pass
        if hasattr(m, "surface_render_method"): m.surface_render_method = 'DITHERED'
    alt[novo] = round(mx.z - mn.z, 3)
    print(novo, "faces", len(me.polygons), "dim", [round(mx[i] - mn[i], 2) for i in range(3)], "mats", [m.name for m in mats])
for o in list(lib_src.objects): bpy.data.objects.remove(o, do_unlink=True)
bpy.data.collections.remove(lib_src)
bpy.ops.outliner.orphans_purge(do_recursive=True)
print("ALT", alt)
