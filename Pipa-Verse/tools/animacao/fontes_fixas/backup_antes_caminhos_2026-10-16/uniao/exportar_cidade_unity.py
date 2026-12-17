# [Reelo City unida, 05/10] cópia de tools/exportar_unity_blender.py: exporta só os bairros novos + terreno + ruas (não a Vila).
# Exporta o mapa aberto no Blender (01_chao_bairro_ok_0310_portas.blend) para o Unity, sem alterar o .blend (03/10/2026).
# Saida: tools/mapa_blender/mapa.bin + mapa.json (malhas unicas em espaco local ja em coordenadas Unity: x, z, y e
# triangulos invertidos; objetos com hierarquia, matriz de mundo em Unity, propriedades; materiais; imagens).
# Objetos cujo caminho_unity e um prefab do Unity (ModelosCenario, MataEncosta) ou coisa de runtime (ObjetosMoradores,
# Biruta, Barbearia) NAO tem malha exportada: so o transform (sync). Colecoes excluidas da view layer sao ignoradas.
import bpy, json, os, time, struct, re, collections
import numpy as np
from mathutils import Matrix

T0 = time.time()
RAIZ = r"D:\Pipa Verse\Pipa-Verse"; PASTA = os.path.join(RAIZ, "tools", "uniao", "unity"); os.makedirs(PASTA, exist_ok=True)
UNITY = os.path.join(RAIZ, "PipaVerse-Unity63"); TEXDIR = os.path.join(UNITY, "Assets", "PipaVerse", "Cenario", "Bairros", "Texturas"); os.makedirs(TEXDIR, exist_ok=True)
LISTA_MATS = r"C:\Users\USURIO~2\AppData\Local\Temp\claude\C--Users-Usu-rio-Documents-Pipa-Verse\1209818a-bfbb-45d1-b649-fc9ab537aba9\scratchpad\mats_unity_all.txt"
SYNC = ("ModelosCenario", "MataEncosta"); RUNTIME = ("ObjetosMoradores", "Biruta", "Barbearia")
vl = bpy.context.view_layer; vl.update()
excl = set()


def walk(l):
    if l.exclude: excl.add(l.collection.name)
    for c in l.children: walk(c)


walk(vl.layer_collection)


def col_de(o):
    for c in o.users_collection: return c.name
    return None


def raiz_cu(o):
    cu = o.get("caminho_unity"); return cu.split("/")[0] if cu else None


P = Matrix(((1, 0, 0, 0), (0, 0, 1, 0), (0, 1, 0, 0), (0, 0, 0, 1)))


def unity_mw(o):
    m = P @ o.matrix_world @ P; return [list(r) for r in m]


# ---- classifica objetos
objs = [o for o in bpy.data.objects if o.library is None and col_de(o) not in excl and o.type in ('MESH', 'EMPTY') and not any(c.name.startswith('Bairro_Vila') for c in o.users_collection)]   # Vila (ligada) nunca vai
modo = {}
for o in objs:
    r = raiz_cu(o)
    if r in RUNTIME or col_de(o) in ("Mapa_ObjetosMoradores", "Mapa_Biruta", "Mapa_Barbearia"): modo[o.name] = "skip"
    elif r in SYNC: modo[o.name] = "sync"
    elif o.type == 'MESH' and len(o.data.polygons) > 0: modo[o.name] = "mesh"
    elif o.type == 'EMPTY': modo[o.name] = "empty"
    else: modo[o.name] = "skip"
filhos = collections.defaultdict(list)
for o in objs: filhos[o.parent.name if o.parent else None].append(o)


def util(o):
    if modo.get(o.name) == "mesh": return True
    return any(util(c) for c in filhos[o.name])


for o in objs:
    if modo[o.name] == "empty" and not util(o):
        if o.parent is not None and o.parent.name == "Cidade_original" and any(modo.get(d.name) == "sync" for d in o.children_recursive): modo[o.name] = "sync_modelo"
        else: modo[o.name] = "skip"
# ---- malhas
malhas = {}; mats_usados = set(); fh = open(os.path.join(PASTA, "cidade.bin"), "wb"); tot_tris = 0


def exportar_malha(me):
    me.calc_loop_triangles()
    nl = len(me.loops); nv = len(me.vertices); nt = len(me.loop_triangles)
    co = np.empty(nv * 3, np.float32); me.vertices.foreach_get("co", co); co = co.reshape(-1, 3)
    li = np.empty(nl, np.int32); me.loops.foreach_get("vertex_index", li)
    nrm = np.empty(nl * 3, np.float32); me.corner_normals.foreach_get("vector", nrm); nrm = nrm.reshape(-1, 3)
    tem_uv = me.uv_layers.active is not None
    if tem_uv:
        uv = np.empty(nl * 2, np.float32); me.uv_layers.active.data.foreach_get("uv", uv); uv = uv.reshape(-1, 2)
    else:
        uv = np.zeros((nl, 2), np.float32)
    tl = np.empty(nt * 3, np.int32); me.loop_triangles.foreach_get("loops", tl); tl = tl.reshape(-1, 3)
    tp = np.empty(nt, np.int32); me.loop_triangles.foreach_get("polygon_index", tp)
    pm = np.empty(len(me.polygons), np.int32); me.polygons.foreach_get("material_index", pm); tm = pm[tp]
    nmat = max(1, len(me.materials)); tm = np.clip(tm, 0, nmat - 1)
    C = np.concatenate([co[li], nrm, uv], axis=1).astype(np.float32)
    Cq = np.ascontiguousarray(np.round(C, 5).astype(np.float32))
    key = Cq.view(np.dtype((np.void, Cq.dtype.itemsize * Cq.shape[1]))).ravel()
    _, idx, inv = np.unique(key, return_index=True, return_inverse=True)
    V = C[idx].copy(); T = inv.ravel()[tl]
    V[:, [1, 2]] = V[:, [2, 1]]; V[:, [4, 5]] = V[:, [5, 4]]       # Blender (x,y,z) -> Unity (x,z,y)
    T = T[:, [0, 2, 1]]                                           # inverte o sentido (reflexao)
    ordem = np.argsort(tm, kind="stable"); T = np.ascontiguousarray(T[ordem]).astype(np.int32); tm = tm[ordem]
    cont = np.bincount(tm, minlength=nmat).astype(np.int32)
    pos = fh.tell()
    fh.write(struct.pack("<iiii", len(V), len(T), nmat, 1 if tem_uv else 0)); fh.write(V.astype(np.float32).tobytes()); fh.write(T.tobytes()); fh.write(cont.tobytes())
    mats = [m.name if m else "sem" for m in me.materials] or ["sem"]
    for m in mats: mats_usados.add(m)
    return {"pos": pos, "nv": int(len(V)), "nt": int(len(T)), "mats": mats, "bmin": V[:, :3].min(axis=0).tolist(), "bmax": V[:, :3].max(axis=0).tolist()}


saida = []; ordem = []


def bfs(o):
    ordem.append(o)
    for c in filhos[o.name]: bfs(c)


for o in objs:
    if o.parent is None or o.parent.name not in modo: bfs(o)
n_mesh = 0
for o in ordem:
    m = modo[o.name]
    if m == "skip": continue
    d = {"n": o.name, "p": o.parent.name if (o.parent and modo.get(o.parent.name, "skip") != "skip") else None, "modo": m, "col": col_de(o), "mw": unity_mw(o),
         "props": {k: (o[k] if isinstance(o[k], (int, float, str)) else str(o[k])) for k in o.keys() if not k.startswith("_")}}
    if m == "mesh":
        if o.data.name not in malhas:
            malhas[o.data.name] = exportar_malha(o.data); n_mesh += 1; tot_tris += malhas[o.data.name]["nt"]
        d["me"] = o.data.name
        pts = [P @ (o.matrix_world @ Matrix.Translation(c)).translation for c in o.bound_box]
        d["bmin"] = [min(p[i] for p in pts) for i in range(3)]; d["bmax"] = [max(p[i] for p in pts) for i in range(3)]
    saida.append(d)
fh.close()
print("objetos:", len(saida), dict(collections.Counter(d["modo"] for d in saida)), "malhas:", n_mesh, "tris:", tot_tris, "(%.0fs)" % (time.time() - T0))


# ---- materiais e imagens
def limpo(s): return re.sub(r"[^A-Za-z0-9_.-]+", "_", s)


imgs_out = {}


def imagem(img):
    if img.name in imgs_out: return imgs_out[img.name]
    fp = bpy.path.abspath(img.filepath) if img.filepath else ""
    assets = os.path.join(UNITY, "Assets")
    if fp and os.path.exists(fp) and os.path.normcase(os.path.abspath(fp)).startswith(os.path.normcase(assets)):
        rel = "Assets/" + os.path.relpath(fp, assets).replace("\\", "/")
    else:
        rel = "Assets/PipaVerse/Cenario/Bairros/Texturas/" + limpo(img.name) + ".png"; dest = os.path.join(UNITY, rel.replace("/", os.sep))
        if not os.path.exists(dest):
            c = img.copy(); c.filepath_raw = dest; c.file_format = 'PNG'; c.save(); bpy.data.images.remove(c)
    imgs_out[img.name] = rel; return rel


unity_mats = {}
if os.path.exists(LISTA_MATS):
    for l in open(LISTA_MATS, encoding="utf-8", errors="ignore"):
        l = l.strip()
        if l: unity_mats.setdefault(os.path.basename(l)[:-4], l)
mats_out = {}
for nome in sorted(mats_usados):
    m = bpy.data.materials.get(nome)
    if m is None:
        mats_out[nome] = {"cor": [0.6, 0.6, 0.6, 1]}; continue
    info = {"cor": list(m.diffuse_color), "rough": 0.8, "metal": 0.0, "alpha": 1.0, "unity": unity_mats.get(nome)}
    if m.use_nodes and m.node_tree:
        b = next((n for n in m.node_tree.nodes if n.type == 'BSDF_PRINCIPLED'), None)
        if b:
            info["cor"] = list(b.inputs["Base Color"].default_value); info["rough"] = float(b.inputs["Roughness"].default_value)
            info["metal"] = float(b.inputs["Metallic"].default_value); info["alpha"] = float(b.inputs["Alpha"].default_value)
            lk = b.inputs["Base Color"].links
            if lk:
                n = lk[0].from_node
                if n.type == 'TEX_IMAGE' and n.image:
                    info["img"] = imagem(n.image); info["proj"] = n.projection
                elif n.type == 'MIX':
                    for l2 in m.node_tree.links:
                        if l2.to_node is n and l2.from_node.type == 'TEX_IMAGE' and l2.from_node.image:
                            info["img"] = imagem(l2.from_node.image); info["proj"] = l2.from_node.projection; info["cor"] = list(n.inputs[7].default_value)
                            for l3 in m.node_tree.links:
                                if l3.to_node is l2.from_node and l3.from_node.type == 'MAPPING': info["escala"] = float(l3.from_node.inputs["Scale"].default_value[0])
            if b.inputs["Alpha"].links: info["alpha_tex"] = True
    mats_out[nome] = info
json.dump({"objetos": saida, "malhas": malhas, "materiais": mats_out, "imagens": imgs_out, "blend": bpy.data.filepath},
          open(os.path.join(PASTA, "cidade.json"), "w", encoding="utf-8"))
print("materiais:", len(mats_out), "no Unity:", sum(1 for v in mats_out.values() if v.get("unity")), "imagens:", len(imgs_out),
      "bin MB:", round(os.path.getsize(os.path.join(PASTA, "cidade.bin")) / 1e6), "(%.0fs)" % (time.time() - T0))
print("sujo:", bpy.data.is_dirty)
