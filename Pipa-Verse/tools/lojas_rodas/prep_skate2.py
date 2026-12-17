import bpy, bmesh, math, os
from mathutils import Matrix, Vector
TEX = r"D:\Pipa Verse\Pipa-Verse\PipaVerse-Unity63\Assets\SkateBoard\Textures"
fs = bpy.data.collections["_Fonte_Skate"]
dg = bpy.context.evaluated_depsgraph_get()
C = Vector((-7.925, -2.317, -1.2)); S = 0.01
T = Matrix.Scale(S, 4) @ Matrix.Translation(-C)
def malha(src, idx=None):
    me = bpy.data.meshes.new_from_object(src.evaluated_get(dg)); me.transform(T @ src.matrix_world)
    if idx is None: return me
    bm = bmesh.new(); bm.from_mesh(me); bm.verts.ensure_lookup_table()
    vis = set(); partes = []
    for v in bm.verts:
        if v in vis: continue
        pilha = [v]; g = []; vis.add(v)
        while pilha:
            a = pilha.pop(); g.append(a)
            for e in a.link_edges:
                b = e.other_vert(a)
                if b not in vis: vis.add(b); pilha.append(b)
        partes.append(g)
    manter = set(v for i in idx for v in partes[i])
    bmesh.ops.delete(bm, geom=[v for v in bm.verts if v not in manter], context='VERTS')
    bm.to_mesh(me); bm.free(); return me
def obj(nome, me):
    o = bpy.data.objects.get(nome)
    if o: bpy.data.objects.remove(o, do_unlink=True)
    me.name = nome; o = bpy.data.objects.new(nome, me); fs.objects.link(o)
    for p in me.polygons: p.use_smooth = True
    return o
src = bpy.data.objects["Skating_Board"]
deck = obj("SK_Deck", malha(src, [3])); trucks = obj("SK_Trucks", malha(src, [0, 1, 2, 4, 5, 6]))
rodas = [malha(bpy.data.objects[w]) for w in ("Wheels2", "Wheels4", "Wheels5", "Wheels6")]
bm = bmesh.new()
for r in rodas: bm.from_mesh(r)
me = bpy.data.meshes.new("SK_Rodas"); bm.to_mesh(me); bm.free(); obj("SK_Rodas", me)
# uma roda sozinha centrada (eixo em X)
r1 = malha(bpy.data.objects["Wheels2"]); c = sum((v.co for v in r1.vertices), Vector()) / len(r1.vertices)
r1.transform(Matrix.Translation(-c)); obj("SK_Roda", r1)
# materiais: 11 estampas do pacote (albedo) + metal/suavidade
ms = bpy.data.images.load(os.path.join(TEX, "Metalic_Smoothnes.png"), check_existing=True); ms.colorspace_settings.name = "Non-Color"
for k in range(11):
    nome = f"MAT_Skate_Estampa_{k}"
    m = bpy.data.materials.get(nome) or bpy.data.materials.new(nome); m.use_nodes = True
    nt = m.node_tree; nt.nodes.clear()
    out = nt.nodes.new("ShaderNodeOutputMaterial"); b = nt.nodes.new("ShaderNodeBsdfPrincipled")
    nt.links.new(b.outputs[0], out.inputs[0])
    arq = "SkateB_Mat_AlbedoTransparency.png" if k == 0 else f"SkateB_Mat_AlbedoTransparency {k}.png"
    ti = nt.nodes.new("ShaderNodeTexImage"); ti.image = bpy.data.images.load(os.path.join(TEX, "Base", arq), check_existing=True)
    nt.links.new(ti.outputs["Color"], b.inputs["Base Color"])
    tm = nt.nodes.new("ShaderNodeTexImage"); tm.image = ms
    sep = nt.nodes.new("ShaderNodeSeparateColor"); nt.links.new(tm.outputs["Color"], sep.inputs[0])
    nt.links.new(sep.outputs[0], b.inputs["Metallic"])
    inv = nt.nodes.new("ShaderNodeMath"); inv.operation = 'SUBTRACT'; inv.inputs[0].default_value = 1.0
    nt.links.new(tm.outputs["Alpha"], inv.inputs[1]); nt.links.new(inv.outputs[0], b.inputs["Roughness"])
for n in ("SK_Deck", "SK_Trucks", "SK_Rodas", "SK_Roda"):
    o = bpy.data.objects[n]; o.data.materials.clear(); o.data.materials.append(bpy.data.materials["MAT_Skate_Estampa_1"])
    xs = [v.co.x for v in o.data.vertices]; ys = [v.co.y for v in o.data.vertices]; zs = [v.co.z for v in o.data.vertices]
    print(n, "x %.3f..%.3f y %.3f..%.3f z %.3f..%.3f" % (min(xs), max(xs), min(ys), max(ys), min(zs), max(zs)), "faces", len(o.data.polygons))
# esconde as fontes (não aparecem nem exportam)
arm = bpy.data.objects["SkateBoard"]
for o in [arm] + list(arm.children_recursive): o.hide_set(True); o.hide_render = True
bpy.ops.wm.save_mainfile()
