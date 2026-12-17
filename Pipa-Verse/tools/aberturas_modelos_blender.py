# Importa os 5 modelos de janela/porta (Elementos Cenario/Janelas, Portas) como malhas de referência "AbGLB_<chave>":
# centradas em X/Y, base em z=0, eixo largo em X, eixo fino em Y, altura em Z; decimadas se > 12 mil tris; cor média no
# modo sólido. Fotografa cada um para o Eduardo conferir. Roda via tools/bl.sh.
import bpy, bmesh, os, time, math, numpy as np
from mathutils import Vector, Matrix

T0 = time.time(); RAIZ = r"D:\Pipa Verse\Pipa-Verse"; PASTA = os.path.join(RAIZ, "tools", "fila_blender")
MODELOS = {"janela_casa": r"Elementos Cenario\Janelas\window.glb", "janela_predio": r"Elementos Cenario\Janelas\janela_correr_central_4_folhas_moveis_grade.glb",
           "porta_casa": r"Elementos Cenario\Portas\door_wood.glb", "porta_predio": r"Elementos Cenario\Portas\door_with_lock.glb", "porta_loja": r"Elementos Cenario\Portas\wooden_door.glb"}
sc = bpy.context.scene; vl = bpy.context.view_layer
w = bpy.context.window_manager.windows[0]; a = [x for x in w.screen.areas if x.type == 'VIEW_3D'][0]; r = [x for x in a.regions if x.type == 'WINDOW'][0]
col = bpy.data.collections.get("Modelos_aberturas") or bpy.data.collections.new("Modelos_aberturas")
if col.name not in sc.collection.children: sc.collection.children.link(col)
for o in list(col.objects): bpy.data.objects.remove(o)
for me in list(bpy.data.meshes):
    if me.name.startswith("AbGLB_") and me.users == 0: bpy.data.meshes.remove(me)
info = {}
for k, rel in MODELOS.items():
    antes = set(bpy.data.objects)
    with bpy.context.temp_override(window=w, area=a, region=r): bpy.ops.import_scene.gltf(filepath=os.path.join(RAIZ, rel))
    vl.update(); novos = [o for o in bpy.data.objects if o not in antes]
    bm = bmesh.new(); mats = []
    for o in novos:
        if o.type != 'MESH': continue
        tmp = o.data.copy(); tmp.transform(o.matrix_world); base = len(mats)
        for m in o.data.materials: mats.append(m)
        for p in tmp.polygons: p.material_index += base
        bm.from_mesh(tmp); bpy.data.meshes.remove(tmp)
    me = bpy.data.meshes.new("AbGLB_" + k); bm.to_mesh(me); bm.free()
    for m in mats: me.materials.append(m)
    for o in novos: bpy.data.objects.remove(o)
    co = np.empty(len(me.vertices) * 3, np.float32); me.vertices.foreach_get("co", co); co = co.reshape(-1, 3)
    d = co.max(0) - co.min(0)
    # eixo fino = menor dos horizontais; se fino for X, gira 90 graus em Z para ficar em Y
    if d[0] < d[1]: me.transform(Matrix.Rotation(math.pi / 2, 4, 'Z')) if False else me.transform(Matrix.Rotation(1.5707963, 4, 'Z'))
    co = np.empty(len(me.vertices) * 3, np.float32); me.vertices.foreach_get("co", co); co = co.reshape(-1, 3)
    me.transform(Matrix.Translation((-(co[:, 0].min() + co[:, 0].max()) / 2, -(co[:, 1].min() + co[:, 1].max()) / 2, -co[:, 2].min())))
    if len(me.polygons) > 12000:
        tmp = bpy.data.objects.new("tmp_dec", me); sc.collection.objects.link(tmp)
        mod = tmp.modifiers.new("dec", 'DECIMATE'); mod.ratio = 12000.0 / len(me.polygons)
        dg = bpy.context.evaluated_depsgraph_get(); novo = bpy.data.meshes.new_from_object(tmp.evaluated_get(dg)); novo.name = "AbGLB_" + k
        for m in me.materials: novo.materials.append(m)
        bpy.data.objects.remove(tmp); bpy.data.meshes.remove(me); me = novo
    me.polygons.foreach_set("use_smooth", [True] * len(me.polygons))
    for m in me.materials:
        if not m or not m.use_nodes: continue
        img = next((n.image for n in m.node_tree.nodes if n.type == 'TEX_IMAGE' and n.image and n.image.size[0] > 0), None)
        if img:
            px = np.array(img.pixels[:], dtype=np.float32).reshape(-1, 4); ok = px[:, 3] > 0.5
            if ok.any(): c = px[ok, :3].mean(axis=0); m.diffuse_color = (float(c[0]), float(c[1]), float(c[2]), 1.0)
    co = np.empty(len(me.vertices) * 3, np.float32); me.vertices.foreach_get("co", co); co = co.reshape(-1, 3); d = co.max(0) - co.min(0)
    info[k] = {"largura": float(d[0]), "espessura": float(d[1]), "altura": float(d[2]), "tris": len(me.polygons)}
    ob = bpy.data.objects.new("Modelo_" + k, me); col.objects.link(ob); ob.location = (-200 + 4 * len(info), 150, 0)
for k, v in info.items(): print(f"  {k:14s} largura {v['largura']:.2f} m  espessura {v['espessura']:.2f} m  altura {v['altura']:.2f} m  tris {v['tris']}")
for me in list(bpy.data.meshes):
    if me.users == 0 and not me.name.startswith("AbGLB_"): bpy.data.meshes.remove(me)
import json; json.dump(info, open(os.path.join(RAIZ, "tools", "aberturas_modelos.json"), "w"), indent=1)
bpy.ops.wm.save_mainfile()
print(f"ok {time.time()-T0:.0f}s")
