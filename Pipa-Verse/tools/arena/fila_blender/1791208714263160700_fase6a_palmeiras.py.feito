# FASE 6a — troca todas as palmeiras pela palmeira do asset Elementos Cenario/Arvores/palm_tree_png_realistic.glb
# (folhas + tronco juntados numa malha só, base em z = 0, compartilhada). Remove as outras árvores importadas para teste.
import bpy, bmesh, random
from mathutils import Matrix
col_a = bpy.data.collections["_Arvores_assets"]
raiz = bpy.data.objects["Arv_palm_tree_png_realistic"]
bpy.context.view_layer.update()
# junta as malhas da palmeira em espaço de mundo relativo à base
partes = [o for o in raiz.children_recursive if o.type == 'MESH']
bm = bmesh.new(); mats = []
for o in partes:
    me = o.data.copy(); me.transform(o.matrix_world);
    off = len(mats)
    for m in me.materials: mats.append(m)
    for p in me.polygons: p.material_index += off
    bm.from_mesh(me); bpy.data.meshes.remove(me)
zmin = min(v.co.z for v in bm.verts); cx = sum(v.co.x for v in bm.verts) / len(bm.verts); cy = sum(v.co.y for v in bm.verts) / len(bm.verts)
bmesh.ops.translate(bm, verts=bm.verts, vec=(-cx, -cy, -zmin))
me = bpy.data.meshes.get("PalmeiraAsset") or bpy.data.meshes.new("PalmeiraAsset")
bm.to_mesh(me); bm.free()
me.materials.clear()
for m in mats: me.materials.append(m)
H = max(v.co.z for v in me.vertices)
for m in mats:
    if m and m.use_nodes:
        tex = next((n for n in m.node_tree.nodes if n.type == 'TEX_IMAGE'), None)
        bsdf = next((n for n in m.node_tree.nodes if n.type == 'BSDF_PRINCIPLED'), None)
        if tex and bsdf: m.node_tree.links.new(tex.outputs['Alpha'], bsdf.inputs['Alpha'])
        try: m.surface_render_method = 'DITHERED'
        except Exception: pass
        print("material", m.name, "img", tex.image.name if tex and tex.image else None)
# troca
rnd = random.Random(11); n = 0
for o in bpy.data.objects:
    if o.name.startswith("Palmeira_") and o.type == 'MESH':
        alvo = rnd.uniform(7.5, 9.5) / H
        bpy.context.view_layer.update()
        # base atual: z mínimo em mundo da malha antiga
        zb = min((o.matrix_world @ v.co).z for v in o.data.vertices)
        xb, yb = o.matrix_world.translation.x, o.matrix_world.translation.y
        o.data = me
        o.scale = (alvo, alvo, alvo)
        bpy.context.view_layer.update()
        o.matrix_world.translation = (xb, yb, zb)
        n += 1
# apaga os importados de teste
for o in list(col_a.all_objects): bpy.data.objects.remove(o, do_unlink=True)
bpy.data.collections.remove(col_a)
for m in list(bpy.data.meshes):
    if m.users == 0: bpy.data.meshes.remove(m)
print("palmeiras trocadas", n, "altura do modelo", round(H, 2))
