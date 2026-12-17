# Mata da encosta por instâncias (tools/ue/exp_mata.cs -> mata.bin/json): 5 malhas, 4076 objetos com dados ligados.
# Cada árvore/arbusto é assentada no morro NOVO (raio para baixo contra Morro_*), já que a encosta antiga não existe mais.
import bpy, json, os, struct, numpy as np
from mathutils import Vector, Matrix
RAIZ = r"D:\Pipa Verse\Pipa-Verse"; PASTA = os.path.join(RAIZ, "tools", "mapa_blender"); UNITY = os.path.join(RAIZ, "PipaVerse-Unity63")
D = json.load(open(os.path.join(PASTA, "mata.json"), encoding="utf-8-sig"))
S = Matrix(((1, 0, 0, 0), (0, 0, 1, 0), (0, 1, 0, 0), (0, 0, 0, 1)))
def material(nome):
    m = bpy.data.materials.get(nome)
    if m: return m
    info = D["materiais"].get(nome, {}); cor = tuple(float(c) for c in info.get("cor", (0.3, 0.5, 0.2)))
    m = bpy.data.materials.new(nome); m.use_nodes = True; nt = m.node_tree; b = nt.nodes["Principled BSDF"]
    b.inputs["Base Color"].default_value = (*cor, 1); m.diffuse_color = (*cor, 1)
    tex = info.get("tex")
    if tex and os.path.exists(os.path.join(UNITY, tex)):
        img = bpy.data.images.load(os.path.join(UNITY, tex), check_existing=True)
        it = nt.nodes.new("ShaderNodeTexImage"); it.image = img; it.location = (-400, 0); nt.links.new(it.outputs["Color"], b.inputs["Base Color"])
        try:
            px = np.array(img.pixels[:], dtype=np.float32).reshape(-1, 4)
            if len(px): m.diffuse_color = (*(float(c) * k for c, k in zip(px[:, :3].mean(axis=0), cor)), 1)
        except Exception: pass
    return m
malhas = {}
with open(os.path.join(PASTA, "mata.bin"), "rb") as fh:
    for k, info in D["malhas"].items():
        fh.seek(info["pos"]); nv, nt, temuv = struct.unpack("<iii", fh.read(12))
        V = np.frombuffer(fh.read(nv * 12), dtype=np.float32).reshape(-1, 3)
        UV = np.frombuffer(fh.read(nv * 8), dtype=np.float32).reshape(-1, 2) if temuv else None
        T = np.frombuffer(fh.read(nt * 12), dtype=np.int32); M = np.frombuffer(fh.read(nt), dtype=np.uint8)
        Vb = np.empty_like(V); Vb[:, 0] = V[:, 0]; Vb[:, 1] = V[:, 2]; Vb[:, 2] = V[:, 1]
        me = bpy.data.meshes.new("Mata_" + k); me.vertices.add(nv); me.vertices.foreach_set("co", Vb.ravel())
        me.loops.add(nt * 3); me.loops.foreach_set("vertex_index", T); me.polygons.add(nt)
        me.polygons.foreach_set("loop_start", np.arange(0, nt * 3, 3, dtype=np.int32)); me.polygons.foreach_set("material_index", M.astype(np.int32))
        if UV is not None: me.uv_layers.new(name="UV").data.foreach_set("uv", UV[T].ravel())
        me.update(); me.validate(clean_customdata=False); malhas[k] = me
sc = bpy.context.scene
col = bpy.data.collections.get("Mapa_MataEncosta") or bpy.data.collections.new("Mapa_MataEncosta")
if col.name not in sc.collection.children: sc.collection.children.link(col)
for o in list(col.objects): bpy.data.objects.remove(o)
raizE = bpy.data.objects.get("Mata")
if raizE is None:
    raizE = bpy.data.objects.new("Mata", None); raizE.empty_display_type = 'PLAIN_AXES'; raizE.empty_display_size = 5; col.objects.link(raizE)
dg = bpy.context.evaluated_depsgraph_get()
morro = [o for o in bpy.data.objects if o.name.startswith("Morro_")]
for o in bpy.data.objects: o.hide_viewport = not o.name.startswith("Morro_")
dg.update()
n = 0; assentadas = 0; dz_max = 0.0
for ins in D["instancias"]:
    me = malhas[ins["malha"]]
    if not me.materials:
        for nm in ins["mats"]: me.materials.append(material(nm))
    ob = bpy.data.objects.new(ins["nome"].split("/")[-1], me); col.objects.link(ob)
    Mu = Matrix([ins["M"][i * 4:(i + 1) * 4] for i in range(4)])
    ob.matrix_world = S @ Mu @ S
    ob.parent = raizE; ob.matrix_parent_inverse.identity()
    p = ob.matrix_world.translation
    hit, loc, nrm, fi, hob, m = sc.ray_cast(dg, Vector((p.x, p.y, 600)), Vector((0, 0, -1)))
    if hit:
        dz = loc.z - p.z; dz_max = max(dz_max, abs(dz)); mw = ob.matrix_world.copy(); mw.translation.z = loc.z; ob.matrix_world = mw; assentadas += 1
    ob["caminho_unity"] = "MataEncosta/" + ins["nome"]; n += 1
for o in bpy.data.objects: o.hide_viewport = False
bpy.ops.wm.save_mainfile()
print(f"mata: {n} instancias, {len(malhas)} malhas, assentadas no morro novo {assentadas}, maior ajuste vertical {dz_max:.1f} m")
