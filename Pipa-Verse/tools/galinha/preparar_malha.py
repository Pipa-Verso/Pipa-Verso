# Junta as 13 malhas do Sketchfab numa só "Galinha", solda as costuras dos blocos de 65k, reduz e põe no tamanho real.
# A original fica guardada (coleção Galinha_modelo oculta). Frente da galinha = -Y (dedos para -Y).
import bpy, bmesh
ALTURA = 0.46   # galinha caipira adulta, crista incluída
ALVO_V = 14000
src = bpy.data.collections["Galinha_modelo"]
col = bpy.data.collections.get("Galinha") or bpy.data.collections.new("Galinha")
if col.name not in bpy.context.scene.collection.children: bpy.context.scene.collection.children.link(col)
for o in list(col.objects): bpy.data.objects.remove(o, do_unlink=True)
src.hide_viewport = False
bpy.ops.object.select_all(action='DESELECT')
copias = []
for o in src.objects:
    if o.type != 'MESH': continue
    c = o.copy(); c.data = o.data.copy(); c.parent = None; c.matrix_world = o.matrix_world.copy()
    col.objects.link(c); copias.append(c)
bpy.context.view_layer.objects.active = copias[0]
for c in copias: c.select_set(True)
bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
bpy.ops.object.join()
g = bpy.context.active_object; g.name = "Galinha"; g.data.name = "Galinha"
v0 = len(g.data.vertices)
bm = bmesh.new(); bm.from_mesh(g.data)
bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=0.0005)
bm.to_mesh(g.data); bm.free()
v1 = len(g.data.vertices)
# UV extras (TEXCOORD_1..3 do Sketchfab) não são usados pelos materiais: só pesam
while len(g.data.uv_layers) > 1: g.data.uv_layers.remove(g.data.uv_layers[-1])
dec = g.modifiers.new("Reduzir", 'DECIMATE'); dec.ratio = ALVO_V / v1; dec.use_collapse_triangulate = True
bpy.ops.object.modifier_apply(modifier="Reduzir")
v2 = len(g.data.vertices)
h = max((g.matrix_world @ v.co).z for v in g.data.vertices)
s = ALTURA / h
g.scale = (s, s, s); bpy.ops.object.transform_apply(scale=True)
src.hide_viewport = True
bpy.data.collections["Galinha_rig_ref"].hide_viewport = True
print(f"vertices: original {v0}, soldado {v1}, reduzido {v2}; escala {s:.4f}; materiais {[m.name for m in g.data.materials]}")
zs = [v.co for v in g.data.vertices]
print("limites", [round(min(v[i] for v in zs),3) for i in range(3)], [round(max(v[i] for v in zs),3) for i in range(3)])
bpy.ops.wm.save_mainfile()
for vista in ("lado", "tres4"):
    COL="Galinha"; VISTA=vista; NOME="malha_reduzida_" + vista
    exec(open(r"D:\Pipa Verse\Pipa-Verse\tools\galinha\foto.py", encoding="utf-8").read())
