# Carrega no Blender aberto o resto do mapa original (tools/ue/rs/exp_resto.cs -> tools/mapa_blender/resto.bin + resto.json),
# SEM mexer no que já está na cena (morro, bloco). Tudo fica debaixo do Empty "Cidade_original" (na origem), uma coleção
# por raiz do Unity (Mapa_<raiz>), hierarquia do Unity reproduzida com Empties, pivô de cada objeto na posição do Unity.
# Objetos de ReeloCity/ChaoIrregular ficam com transformação identidade (o organizar_mapa_blender.py depende disso).
# Coordenadas Blender (X, Y, Z) = Unity (x, z, y). Pula raízes listadas em PULAR (ex.: MataEncosta vai por instâncias).
import bpy, json, os, struct, time
import numpy as np
from mathutils import Vector

RAIZ = r"D:\Pipa Verse\Pipa-Verse"
PASTA = os.path.join(RAIZ, "tools", "mapa_blender")
UNITY = os.path.join(RAIZ, "PipaVerse-Unity63")
PULAR = {"MataEncosta"}
IDENTIDADE = {"ReeloCity", "ChaoIrregular"}
IDX = json.load(open(os.path.join(PASTA, "resto.json"), encoding="utf-8-sig"))
T0 = time.time()


def material(nome):
    m = bpy.data.materials.get(nome)
    if m is not None: return m
    info = IDX["materiais"].get(nome, {})
    cor = tuple(float(c) for c in info.get("cor", (0.6, 0.6, 0.6)))
    tex = info.get("tex"); shader = info.get("shader", "")
    m = bpy.data.materials.new(nome); m.use_nodes = True
    nt = m.node_tree; bsdf = nt.nodes["Principled BSDF"]; bsdf.inputs["Roughness"].default_value = 0.85
    bsdf.inputs["Base Color"].default_value = (*cor, 1); m.diffuse_color = (*cor, 1)
    if tex and os.path.exists(os.path.join(UNITY, tex)):
        try:
            img = bpy.data.images.load(os.path.join(UNITY, tex), check_existing=True)
        except Exception:
            return m
        it = nt.nodes.new("ShaderNodeTexImage"); it.image = img; it.location = (-500, 0)
        mix = nt.nodes.new("ShaderNodeMix"); mix.data_type = "RGBA"; mix.blend_type = "MULTIPLY"; mix.inputs[0].default_value = 1.0
        mix.inputs[7].default_value = (*cor, 1); mix.location = (-200, 0)
        if "Triplanar" in shader:
            escala = 1.0
            try: escala = float(nome.split("_")[-3])
            except Exception: pass
            tc = nt.nodes.new("ShaderNodeTexCoord"); mp = nt.nodes.new("ShaderNodeMapping")
            mp.inputs["Scale"].default_value = (1.0 / max(escala, 0.05),) * 3
            it.projection = "BOX"; it.projection_blend = 0.2
            nt.links.new(tc.outputs["Object"], mp.inputs["Vector"]); nt.links.new(mp.outputs["Vector"], it.inputs["Vector"])
            tc.location = (-900, 0); mp.location = (-700, 0)
        nt.links.new(it.outputs["Color"], mix.inputs[6]); nt.links.new(mix.outputs[2], bsdf.inputs["Base Color"])
        if min(cor) > 0.9:   # cor média da textura para o modo sólido
            try:
                px = np.array(img.pixels[:], dtype=np.float32).reshape(-1, 4)
                if len(px): m.diffuse_color = (*(float(c) for c in px[:, :3].mean(axis=0)), 1)
            except Exception:
                pass
    return m


def colecao(nome, pai):
    c = bpy.data.collections.get(nome)
    if c is None:
        c = bpy.data.collections.new(nome); pai.children.link(c)
    return c


def carregar():
    sc = bpy.context.scene
    topo = bpy.data.objects.get("Cidade_original")
    if topo is None:
        topo = bpy.data.objects.new("Cidade_original", None); topo.empty_display_type = 'PLAIN_AXES'; topo.empty_display_size = 5
        sc.collection.objects.link(topo)
    cols = {}; empties = {}; n = 0; tris = 0
    with open(os.path.join(PASTA, "resto.bin"), "rb") as fh:
        for ob_info in IDX["objetos"]:
            rn = ob_info["raiz"]
            if rn in PULAR: continue
            if rn not in cols: cols[rn] = colecao("Mapa_" + rn, sc.collection)
            col = cols[rn]
            fh.seek(ob_info["pos"])
            nv, nt, temuv = struct.unpack("<iii", fh.read(12))
            V = np.frombuffer(fh.read(nv * 12), dtype=np.float32).reshape(-1, 3)
            UV = np.frombuffer(fh.read(nv * 8), dtype=np.float32).reshape(-1, 2) if temuv else None
            T = np.frombuffer(fh.read(nt * 12), dtype=np.int32)
            M = np.frombuffer(fh.read(nt), dtype=np.uint8)
            Vb = np.empty_like(V); Vb[:, 0] = V[:, 0]; Vb[:, 1] = V[:, 2]; Vb[:, 2] = V[:, 1]
            partes = ob_info["nome"].split("/"); nome = partes[-1]
            ox, oy, oz = ob_info["origem"]; origem = Vector((ox, oz, oy))
            if rn not in IDENTIDADE: Vb = Vb - np.array(origem, dtype=np.float32)
            me = bpy.data.meshes.new(nome)
            me.vertices.add(nv); me.vertices.foreach_set("co", Vb.ravel())
            me.loops.add(nt * 3); me.loops.foreach_set("vertex_index", T)
            me.polygons.add(nt); me.polygons.foreach_set("loop_start", np.arange(0, nt * 3, 3, dtype=np.int32))
            me.polygons.foreach_set("material_index", M.astype(np.int32))
            if UV is not None:
                uvl = me.uv_layers.new(name="UV"); uvl.data.foreach_set("uv", UV[T].ravel())
            for nm in ob_info["mats"]: me.materials.append(material(nm))
            me.update(); me.validate(clean_customdata=False)
            ob = bpy.data.objects.new(nome, me); col.objects.link(ob)
            ob["caminho_unity"] = rn + "/" + ob_info["nome"]
            # hierarquia: Empties por segmento do caminho (debaixo de Cidade_original)
            pai = topo
            if rn not in IDENTIDADE:
                chave = rn
                for seg in partes[:-1]:
                    chave = chave + "/" + seg
                    if chave not in empties:
                        e = bpy.data.objects.new(seg, None); e.empty_display_type = 'PLAIN_AXES'; e.empty_display_size = 0.5
                        col.objects.link(e); e.parent = pai; e.location = origem if pai is topo else origem - pai.matrix_world.translation
                        empties[chave] = e
                    pai = empties[chave]
                ob.parent = pai; ob.matrix_parent_inverse.identity()
                ob.location = origem - (pai.matrix_world.translation if pai is not topo else Vector((0, 0, 0)))
            else:
                ob.parent = topo
            n += 1; tris += nt
    return n, tris, {k: len(v.objects) for k, v in cols.items()}


n, tris, resumo = carregar()
bpy.context.view_layer.update()
bpy.ops.wm.save_mainfile()
print(f"carregados {n} objetos, {tris} tris em {time.time()-T0:.0f}s: {resumo}")
