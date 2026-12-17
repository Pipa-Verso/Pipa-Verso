import bpy
from mathutils import Vector, Matrix
lib = bpy.data.collections["Biblioteca_assets"]
fontes = {"LIB_Arvore_A": "Tree_01_A_LOD1", "LIB_Arvore_B": "Tree_02_B_LOD1", "LIB_Arvore_Willow": "Tree_Willow_B_LOD1",
          "LIB_Arbusto_A": "Bush_01_LOD1", "LIB_Arbusto_B": "SM_FoliageBush_01.327", "LIB_Palmeira": "palmeira",
          "LIB_Poste_rua": "Poste_01", "LIB_Poste_rua_caixa": "Poste_44.001"}
for novo, n in fontes.items():
    o = bpy.data.objects[n]
    me = o.data.copy(); me.name = novo
    me.transform(o.matrix_world)
    vs = [v.co for v in me.vertices]
    mn = Vector([min(v[i] for v in vs) for i in range(3)]); mx = Vector([max(v[i] for v in vs) for i in range(3)])
    c = Vector(((mn.x + mx.x) / 2, (mn.y + mx.y) / 2, mn.z))
    if novo.startswith("LIB_Poste"):
        # pivô na base da haste (posição original do objeto), não no centro do braço
        t = o.matrix_world.translation; c = Vector((t.x, t.y, mn.z))
    me.transform(Matrix.Translation(-c))
    ob = bpy.data.objects.get(novo) or bpy.data.objects.new(novo, me)
    ob.data = me; ob.location = (0, 0, 0)
    if ob.name not in lib.objects: lib.objects.link(ob)
    print(novo, "dim", tuple(round(mx[i] - mn[i], 2) for i in range(3)), "faces", len(me.polygons))
for n in ["Tree_01_A_LOD1", "Tree_02_B_LOD1", "Tree_Willow_B_LOD1", "Tree_01_A_LOD0", "Bush_01_LOD1", "SM_FoliageBush_01.327", "palmeira", "Poste_01", "Poste_02", "Poste_44", "Poste_44.001", "Poste_44_Liso", "Poste_44_Madeira",
          "arvore_palmeira", "arvore_media", "arvore_media2", "arvore_grande", "arvore_arvore_media", "arvore_arvore_media2", "arvore_arvore_grande"]:
    o = bpy.data.objects.get(n)
    if o: bpy.data.objects.remove(o, do_unlink=True)
for o in list(bpy.data.objects):
    if o.users_collection == () and not o.name.startswith("LIB_") and o.type == 'EMPTY': bpy.data.objects.remove(o)
# exclui a biblioteca da view layer (só fonte de malhas)
for lc in bpy.context.view_layer.layer_collection.children:
    if lc.collection == lib: lc.exclude = True
for m in bpy.data.materials:
    if m.use_nodes:
        for nd in m.node_tree.nodes:
            if nd.type == 'TEX_IMAGE' and nd.image:
                print("mat", m.name, "img", nd.image.name, nd.image.size[:], "packed", bool(nd.image.packed_file), nd.image.filepath)
bpy.ops.outliner.orphans_purge(do_recursive=True)
print([o.name for o in lib.objects])
