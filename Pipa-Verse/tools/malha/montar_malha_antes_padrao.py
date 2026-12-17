# Monta Malha_Viaria.blend (07/10/2026): a malha viária aprovada (tools/malha/malha.json, de geometria.py) + bairros na
# posição nova como referência (retângulos com o nome) + grama. Só para ver/aprovar no Blender; o Unity recebe a malha depois.
import bpy, bmesh, json, math, random
from mathutils import Vector
J = json.load(open(r"D:\Pipa Verse\Pipa-Verse\tools\malha\malha.json"))
for o in list(bpy.data.objects): bpy.data.objects.remove(o)
for c in list(bpy.data.collections): bpy.data.collections.remove(c)
def mat(nome, cor, rug=0.8):
    m = bpy.data.materials.get(nome) or bpy.data.materials.new(nome); m.use_nodes = True
    b = m.node_tree.nodes["Principled BSDF"]; b.inputs["Base Color"].default_value = (*cor, 1); b.inputs["Roughness"].default_value = rug
    m.diffuse_color = (*cor, 1); return m
MATS = {"asfalto": mat("asfalto", (0.05, 0.05, 0.055), 0.9), "calcada": mat("calcada", (0.55, 0.52, 0.47)),
        "grama_canteiro": mat("grama_canteiro", (0.13, 0.28, 0.08)), "tinta_branca": mat("tinta_branca", (0.85, 0.85, 0.83), 0.6),
        "grama": mat("grama", (0.16, 0.24, 0.07)), "lote": mat("lote", (0.45, 0.4, 0.33)), "predio": mat("predio_novo", (0.85, 0.72, 0.55), 0.7), "bairro": mat("bairro_ref", (0.62, 0.52, 0.38)), "bairro_hoje": mat("bairro_hoje", (0.6, 0.12, 0.1)),
        "asfalto_bairro": mat("asfalto_bairro", (0.012, 0.02, 0.07), 0.9)}      # ruas internas: mesmo azul-escuro do asfalto dos bairros
def col(n):
    c = bpy.data.collections.new(n); bpy.context.scene.collection.children.link(c); return c
cm = col("Malha_Viaria"); cr = col("Bairros_novos_ref"); ch = col("Bairros_hoje_ref"); ca = col("Arvores_ref")
for nome, m in J.items():
    if nome.startswith("_"): continue
    me = bpy.data.meshes.new(nome); me.from_pydata(m["v"], [], m["t"]); me.update()
    me.materials.append(MATS[m["mat"]]); o = bpy.data.objects.new(nome, me); cm.objects.link(o)
    print(nome, len(me.polygons), "faces")
# grama da cidade
bm = bmesh.new(); bmesh.ops.create_grid(bm, x_segments=1, y_segments=1, size=1)
me = bpy.data.meshes.new("Grama_ref"); bm.to_mesh(me); bm.free(); me.materials.append(MATS["grama"])
g = bpy.data.objects.new("Grama_ref", me); cm.objects.link(g); g.location = (397, 214, -0.12); g.scale = (700, 420, 1)
# bairros: vista de cima REAL de cada um (ortofoto tirada do Unity: tools/malha/orto/<bairro>_c.jpg), na posição nova
import os
ORTO = r"D:\Pipa Verse\Pipa-Verse\tools\malha\orto"
for nome, r in J["_bairros_novos"].items():
    img = bpy.data.images.load(os.path.join(ORTO, nome + "_a.png"), check_existing=True)
    img.reload()                                                       # sempre a versão do disco (orto_recorte.py muda o arquivo)
    m = bpy.data.materials.new("Orto_" + nome); m.use_nodes = True; nt = m.node_tree; bsdf = nt.nodes["Principled BSDF"]
    tx = nt.nodes.new("ShaderNodeTexImage"); tx.image = img; tx.interpolation = 'Cubic'
    nt.links.new(tx.outputs["Color"], bsdf.inputs["Base Color"]); bsdf.inputs["Roughness"].default_value = 1.0
    nt.links.new(tx.outputs["Alpha"], bsdf.inputs["Alpha"])          # grama do Unity fora do bairro recortada (orto_recorte.py)
    try: m.blend_method = 'CLIP'
    except Exception: pass
    me = bpy.data.meshes.new("Bairro_" + nome)
    me.from_pydata([(r[0], r[2], 0.0), (r[1], r[2], 0.0), (r[1], r[3], 0.0), (r[0], r[3], 0.0)], [], [(0, 1, 2, 3)])
    uv = me.uv_layers.new()
    for li, c in enumerate([(0, 0), (1, 0), (1, 1), (0, 1)]): uv.data[li].uv = c
    me.materials.append(m); o = bpy.data.objects.new("Bairro_" + nome, me); cr.objects.link(o)
# árvores (marcador simples)
bm = bmesh.new(); bmesh.ops.create_uvsphere(bm, u_segments=8, v_segments=6, radius=2.2)
me = bpy.data.meshes.new("Copa"); bm.to_mesh(me); bm.free(); me.materials.append(MATS["grama_canteiro"])
for i, (x, y) in enumerate(J["_arvores"]):
    o = bpy.data.objects.new(f"Arvore_{i:03d}", me); ca.objects.link(o); o.location = (x, y, 4.0)
bpy.ops.wm.save_as_mainfile(filepath=r"D:\Pipa Verse\Pipa-Verse\cenarios\Mapa Relo City\Malha_Viaria.blend")
w = bpy.context.window_manager.windows[0]; a = [x for x in w.screen.areas if x.type == 'VIEW_3D'][0]; sp = a.spaces.active
sp.shading.type = 'MATERIAL'; sp.clip_end = 5000; rv = sp.region_3d; rv.view_perspective = 'ORTHO'
rv.view_location = Vector((397, 214, 0)); rv.view_distance = 1150; rv.view_rotation = Vector((0, 0, 1)).to_track_quat('Z', 'Y')
print("Malha_Viaria.blend salvo")
