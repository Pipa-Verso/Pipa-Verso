# Carrega no Blender aberto SÓ o chão do mapa atual (tools/ue/exp_chao.cs -> tools/mapa_blender/chao.bin + chao.json).
# Coordenadas: Blender (X, Y, Z) = Unity (x, z, y). Uma coleção por tipo de piso; materiais com a textura do Unity
# em projeção de caixa (triplanar), como no jogo. Salva em cenarios/novo_mapa/01_chao_bairro.blend
import bpy, json, os, struct
import numpy as np
from mathutils import Vector

RAIZ = r"D:\Pipa Verse\Pipa-Verse"
PASTA = os.path.join(RAIZ, "tools", "mapa_blender")
UNITY = os.path.join(RAIZ, "PipaVerse-Unity63")
SAIDA = os.path.join(RAIZ, "cenarios", "novo_mapa", "01_chao_bairro.blend")
IDX = json.load(open(os.path.join(PASTA, "chao.json"), encoding="utf-8-sig"))

TIPOS = [("grama", "Grama"), ("asfalto", "Asfalto"), ("calcada", "Calcada"), ("terra", "Terra"),
         ("encosta", "Grama"), ("anel", "Grama"), ("inst24_1", "Patamares_pedra"), ("obj15", "Campinho"), ("obj18", "Quadra")]


def tipo_de(nome):
    n = nome.lower()
    for chave, col in TIPOS:
        if chave in n: return col
    return "Outros"


def material(nome):
    m = bpy.data.materials.get(nome)
    if m is not None: return m
    info = IDX["materiais"].get(nome, {})
    cor = tuple(info.get("cor", (0.6, 0.6, 0.6)))
    tex = info.get("tex")
    m = bpy.data.materials.new(nome); m.use_nodes = True
    nt = m.node_tree; bsdf = nt.nodes["Principled BSDF"]; bsdf.inputs["Roughness"].default_value = 0.9
    bsdf.inputs["Base Color"].default_value = (*cor, 1)
    escala = 1.0
    try: escala = float(nome.split("_")[-3])  # tri_<tipo>_<hex>_<escala>_<y>_<n|s>
    except Exception: pass
    if tex and os.path.exists(os.path.join(UNITY, tex)):
        img = bpy.data.images.load(os.path.join(UNITY, tex), check_existing=True)
        px = np.array(img.pixels[:], dtype=np.float32).reshape(-1, 4)
        media = px[:, :3].mean(axis=0) if len(px) else np.array((0.5, 0.5, 0.5))
        m.diffuse_color = (*(float(c) * a for c, a in zip(media, cor)), 1)
        tc = nt.nodes.new("ShaderNodeTexCoord"); mp = nt.nodes.new("ShaderNodeMapping"); it = nt.nodes.new("ShaderNodeTexImage")
        mp.inputs["Scale"].default_value = (1.0 / escala,) * 3
        it.image = img; it.projection = "BOX"; it.projection_blend = 0.2
        mix = nt.nodes.new("ShaderNodeMix"); mix.data_type = "RGBA"; mix.blend_type = "MULTIPLY"; mix.inputs[0].default_value = 1.0
        mix.inputs[7].default_value = (*cor, 1)
        nt.links.new(tc.outputs["Object"], mp.inputs["Vector"]); nt.links.new(mp.outputs["Vector"], it.inputs["Vector"])
        nt.links.new(it.outputs["Color"], mix.inputs[6]); nt.links.new(mix.outputs[2], bsdf.inputs["Base Color"])
        tc.location = (-900, 0); mp.location = (-700, 0); it.location = (-500, 0); mix.location = (-200, 0)
    else:
        m.diffuse_color = (*cor, 1)
    return m


def carregar():
    cols = {}
    with open(os.path.join(PASTA, "chao.bin"), "rb") as fh:
        for ob_info in IDX["objetos"]:
            fh.seek(ob_info["pos"])
            nv, nt, temuv = struct.unpack("<iii", fh.read(12))
            V = np.frombuffer(fh.read(nv * 12), dtype=np.float32).reshape(-1, 3)
            UV = np.frombuffer(fh.read(nv * 8), dtype=np.float32).reshape(-1, 2) if temuv else None
            T = np.frombuffer(fh.read(nt * 12), dtype=np.int32)
            M = np.frombuffer(fh.read(nt), dtype=np.uint8)
            Vb = np.empty_like(V); Vb[:, 0] = V[:, 0]; Vb[:, 1] = V[:, 2]; Vb[:, 2] = V[:, 1]
            nome = ob_info["nome"].split("/")[-1]
            me = bpy.data.meshes.new(nome)
            me.vertices.add(nv); me.vertices.foreach_set("co", Vb.ravel())
            me.loops.add(nt * 3); me.loops.foreach_set("vertex_index", T)
            me.polygons.add(nt); me.polygons.foreach_set("loop_start", np.arange(0, nt * 3, 3, dtype=np.int32))
            me.polygons.foreach_set("material_index", M.astype(np.int32))
            if UV is not None:
                uvl = me.uv_layers.new(name="UV"); uvl.data.foreach_set("uv", UV[T].ravel())
            for nm in ob_info["mats"]: me.materials.append(material(nm))
            me.update(); me.validate(clean_customdata=False)
            col = tipo_de(nome)
            if col not in cols:
                c = bpy.data.collections.new(col); bpy.context.scene.collection.children.link(c); cols[col] = c
            ob = bpy.data.objects.new(nome, me); cols[col].objects.link(ob)
            ob["caminho_unity"] = ob_info["raiz"] + "/" + ob_info["nome"]
    return len(IDX["objetos"]), {k: len(v.objects) for k, v in cols.items()}


for o in list(bpy.data.objects): bpy.data.objects.remove(o)
for c in list(bpy.data.collections): bpy.data.collections.remove(c)
for m in list(bpy.data.meshes): bpy.data.meshes.remove(m)
for m in list(bpy.data.materials): bpy.data.materials.remove(m)
n, resumo = carregar()
w = bpy.context.window_manager.windows[0]
a = [x for x in w.screen.areas if x.type == 'VIEW_3D'][0]
sp = a.spaces.active; sp.shading.type = 'SOLID'; sp.shading.color_type = 'MATERIAL'; sp.clip_end = 3000
sp.shading.light = 'STUDIO'; sp.shading.show_shadows = True; sp.shading.show_cavity = True
rv = sp.region_3d; rv.view_location = Vector((0, -40, 5)); rv.view_distance = 260; rv.view_perspective = 'PERSP'
rv.view_rotation = Vector((0.35, -0.8, 0.75)).normalized().to_track_quat('Z', 'Y')
bpy.context.scene.render.resolution_x = 1600; bpy.context.scene.render.resolution_y = 900
bpy.ops.wm.save_as_mainfile(filepath=SAIDA)
print("objetos", n, resumo)
