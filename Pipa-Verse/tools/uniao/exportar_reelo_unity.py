# [Reelo City -> Unity, 05/10/2026] Exporta o Reelo_City.blend aberto (5 bairros + terreno + ruas + floresta) para o Unity, SEM salvar o .blend.
# Saida em tools/uniao/unity/:
#   cidade.bin + cidade.json  -> malhas unicas (espaco local, ja em coordenadas Unity x,z,y; triangulos invertidos), objetos com
#                                hierarquia + matriz de mundo Unity, materiais (cor, textura, tinta Multiply, normal/bump, alfa, emissao)
#   floresta.json + malhas "ArvF_*" dentro do cidade.bin -> as arvores da colecao Arvores_morro (blocos fundidos) viram
#                                instancias: modelo + matriz Unity por arvore (recuperadas dos blocos, vertice a vertice).
# A Vila (instancias ligadas de Vila do Relo.blend) NAO vai: no jogo ela ja existe.
# Texturas com projecao de caixa por coordenada de objeto (Mapping + Texture Coordinate/Object, BOX) recebem UV calculado aqui.
import bpy, bmesh, json, os, time, struct, re, shutil, collections
import numpy as np
from mathutils import Matrix

T0 = time.time()
RAIZ = r"D:\Pipa Verse\Pipa-Verse"; PASTA = os.path.join(RAIZ, "tools", "uniao", "unity"); os.makedirs(PASTA, exist_ok=True)
UNITY = os.path.join(RAIZ, "PipaVerse-Unity63"); TEXREL = "Assets/PipaVerse/Cenario/ReeloCity/Texturas/"
os.makedirs(os.path.join(UNITY, TEXREL.replace("/", os.sep)), exist_ok=True)
FLORESTA = "Arvores_morro"
vl = bpy.context.view_layer; vl.update()
excl = set()


def walk(l):
    if l.exclude: excl.add(l.collection.name)
    for c in l.children: walk(c)


walk(vl.layer_collection)


def col_de(o):
    for c in o.users_collection: return c.name
    return None


P = Matrix(((1, 0, 0, 0), (0, 0, 1, 0), (0, 1, 0, 0), (0, 0, 0, 1)))


def unity_m(m): return [list(r) for r in (P @ m @ P)]


# ---------------- materiais (lidos antes das malhas: a malha precisa saber quais materiais usam projecao de caixa)
def limpo(s): return re.sub(r"[^A-Za-z0-9_.-]+", "_", s)


imgs_out = {}


def imagem(img, sufixo=""):
    chave = img.name + sufixo
    if chave in imgs_out: return imgs_out[chave]
    fp = bpy.path.abspath(img.filepath) if img.filepath else ""
    ext = os.path.splitext(fp)[1].lower() if fp else ""
    # nome do arquivo = nome COMPLETO da imagem no Blender (unico); so tira a extensao se for de imagem.
    # (bug 05/10: splitext cortava o ".001" de "Image_0.001" e varias texturas de arvore iam para o mesmo Image_0.png -> arvores rosa)
    base = img.name
    if os.path.splitext(base)[1].lower() in (".png", ".jpg", ".jpeg", ".tga", ".tif", ".tiff", ".bmp", ".exr", ".hdr"): base = os.path.splitext(base)[0]
    if fp and os.path.exists(fp) and not img.packed_file and ext in (".png", ".jpg", ".jpeg", ".tga", ".tif", ".tiff", ".bmp", ".exr", ".hdr"):
        rel = TEXREL + "u_" + limpo(base) + sufixo + ext; dest = os.path.join(UNITY, rel.replace("/", os.sep))
        if not os.path.exists(dest) or os.path.getsize(dest) != os.path.getsize(fp): shutil.copyfile(fp, dest)
    else:
        rel = TEXREL + "u_" + limpo(base) + sufixo + ".png"; dest = os.path.join(UNITY, rel.replace("/", os.sep))
        if not os.path.exists(dest):
            c = img.copy(); c.filepath_raw = dest; c.file_format = 'PNG'; c.save(); bpy.data.images.remove(c)
    imgs_out[chave] = rel; return rel


def origem(sock):
    return sock.links[0].from_node if sock.is_linked else None


def achar_img(n, prof=0):
    """Desce pela cadeia (Mix, RGBtoBW, Separate, Math, Gamma...) ate a primeira Image Texture."""
    if n is None or prof > 6: return None
    if n.type == 'TEX_IMAGE' and n.image: return n
    for i in n.inputs:
        if i.is_linked:
            r = achar_img(i.links[0].from_node, prof + 1)
            if r: return r
    return None


def caixa(tex):
    """(escala xyz, posicao xyz) se a textura usa Mapping <- Texture Coordinate/Object (ou Generated) com projecao BOX/FLAT."""
    m = origem(tex.inputs["Vector"])
    if m is None or m.type != 'MAPPING': return None
    s = m.inputs["Vector"].links[0] if m.inputs["Vector"].is_linked else None
    if s is None or s.from_node.type != 'TEX_COORD' or s.from_socket.name not in ("Object", "Generated"): return None
    return [list(m.inputs["Scale"].default_value), list(m.inputs["Location"].default_value)]


def ler_material(m):
    info = {"cor": list(m.diffuse_color), "rough": 0.8, "metal": 0.0, "alpha": 1.0}
    if not (m.use_nodes and m.node_tree): return info
    nt = m.node_tree
    b = next((n for n in nt.nodes if n.type == 'BSDF_PRINCIPLED'), None)
    if b is None:   # folhas/troncos importados: Emission + Transparent com uma imagem
        t = next((n for n in nt.nodes if n.type == 'TEX_IMAGE' and n.image), None)
        if t:
            info["img"] = imagem(t.image); info["cor"] = [1, 1, 1, 1]
            if any(n.type == 'BSDF_TRANSPARENT' for n in nt.nodes): info["alpha_tex"] = True
            if any(n.type == 'EMISSION' for n in nt.nodes): info["sem_luz"] = True
        return info
    bc = b.inputs["Base Color"]; info["cor"] = list(bc.default_value)
    info["rough"] = float(b.inputs["Roughness"].default_value); info["metal"] = float(b.inputs["Metallic"].default_value)
    info["alpha"] = float(b.inputs["Alpha"].default_value)
    n = origem(bc); tex = None
    if n is not None:
        if n.type == 'TEX_IMAGE' and n.image: tex = n
        elif n.type == 'MIX':
            a, bb, f = n.inputs[6], n.inputs[7], n.inputs[0]    # RGBA: A, B, Factor
            if a.is_linked: tex = achar_img(a.links[0].from_node)
            if not bb.is_linked and not f.is_linked and n.blend_type == 'MULTIPLY':
                fac = float(f.default_value); c = list(bb.default_value)
                info["cor"] = [1 - fac + fac * c[i] for i in range(3)] + [1.0]          # img * lerp(1, B, f)
            elif not bb.is_linked and n.blend_type == 'MIX':
                fac = float(f.default_value); c = list(bb.default_value)
                info["cor"] = [1 - fac + fac * c[i] for i in range(3)] + [1.0]
            else: info["cor"] = [1, 1, 1, 1]
            if tex is None and bb.is_linked: tex = achar_img(bb.links[0].from_node)
        elif n.type == 'VERTEX_COLOR': pass
        else:
            tex = achar_img(n); info["cor"] = [1, 1, 1, 1]
    if tex is not None:
        info["img"] = imagem(tex.image)
        if n is not None and n.type == 'TEX_IMAGE': info["cor"] = [1, 1, 1, 1]
        cx = caixa(tex)
        if cx: info["caixa"] = cx
    # normal / bump
    nn = origem(b.inputs["Normal"])
    if nn is not None and nn.type == 'NORMAL_MAP':
        t = achar_img(origem(nn.inputs["Color"])) if nn.inputs["Color"].is_linked else None
        if t: info["normal"] = imagem(t.image, "_normal" if (tex is not None and t.image == tex.image) else ""); info["normal_forca"] = float(nn.inputs["Strength"].default_value)
    elif nn is not None and nn.type == 'BUMP':
        t = achar_img(origem(nn.inputs["Height"])) if nn.inputs["Height"].is_linked else None
        if t: info["altura"] = imagem(t.image, "_altura"); info["normal_forca"] = float(nn.inputs["Strength"].default_value)
    if b.inputs["Alpha"].is_linked: info["alpha_tex"] = True
    ec = b.inputs.get("Emission Color")
    if ec is not None and ec.is_linked:
        t = achar_img(origem(ec))
        if t: info["emissao"] = imagem(t.image); info["emissao_forca"] = float(b.inputs["Emission Strength"].default_value)
    return info


# ---------------- objetos
objs = [o for o in bpy.data.objects if o.library is None and o.type in ('MESH', 'EMPTY') and col_de(o) not in excl
        and o.instance_collection is None and not any(c.name.startswith("Bairro_Vila") for c in o.users_collection)
        and o.visible_get()]
flor = {o.name for o in objs if col_de(o) == FLORESTA}
modo = {}
for o in objs:
    if o.name in flor: modo[o.name] = "floresta"
    elif o.type == 'MESH' and len(o.data.polygons) > 0: modo[o.name] = "mesh"
    elif o.type == 'EMPTY': modo[o.name] = "empty"
    else: modo[o.name] = "skip"
filhos = collections.defaultdict(list)
for o in objs: filhos[o.parent.name if o.parent else None].append(o)


def util(o):
    if modo.get(o.name) == "mesh": return True
    return any(util(c) for c in filhos[o.name])


for o in objs:
    if modo[o.name] == "empty" and not util(o): modo[o.name] = "skip"

mats_info = {}


def mat_info(m):
    if m.name not in mats_info: mats_info[m.name] = ler_material(m)
    return mats_info[m.name]


# ---------------- malhas
malhas = {}; fh = open(os.path.join(PASTA, "cidade.bin"), "wb"); tot_tris = 0


def exportar_malha(me, nome):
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
    pm = np.empty(len(me.polygons), np.int32); me.polygons.foreach_get("material_index", pm)
    mats = [m for m in me.materials]
    # UV de caixa (projecao BOX por coordenada do objeto), so nas faces desses materiais
    caixas = {i: mat_info(m)["caixa"] for i, m in enumerate(mats) if m is not None and "caixa" in mat_info(m)}
    if caixas:
        ls = np.empty(len(me.polygons), np.int32); me.polygons.foreach_get("loop_start", ls)
        lt = np.empty(len(me.polygons), np.int32); me.polygons.foreach_get("loop_total", lt)
        pn = np.empty(len(me.polygons) * 3, np.float32); me.polygons.foreach_get("normal", pn); pn = pn.reshape(-1, 3)
        poly_de_loop = np.repeat(np.arange(len(me.polygons)), lt)
        for mi, (esc, loc) in caixas.items():
            sel = pm[poly_de_loop] == mi
            if not sel.any(): continue
            p = co[li[sel]] * np.array(esc, np.float32) + np.array(loc, np.float32)
            ax = np.abs(pn[poly_de_loop[sel]]).argmax(axis=1)
            u = np.where(ax == 0, p[:, 1], p[:, 0]); v = np.where(ax == 2, p[:, 1], p[:, 2])
            uv[sel] = np.stack([u, v], axis=1)
        tem_uv = True
    tl = np.empty(nt * 3, np.int32); me.loop_triangles.foreach_get("loops", tl); tl = tl.reshape(-1, 3)
    tp = np.empty(nt, np.int32); me.loop_triangles.foreach_get("polygon_index", tp)
    tm = pm[tp]; nmat = max(1, len(mats)); tm = np.clip(tm, 0, nmat - 1)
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
    nomes = [m.name if m else "sem" for m in mats] or ["sem"]
    for m in mats:
        if m: mat_info(m)
    return {"pos": pos, "nv": int(len(V)), "nt": int(len(T)), "mats": nomes, "bmin": V[:, :3].min(axis=0).tolist(), "bmax": V[:, :3].max(axis=0).tolist()}


ordem = []


def bfs(o):
    ordem.append(o)
    for c in filhos[o.name]: bfs(c)


for o in objs:
    if o.parent is None or o.parent.name not in modo: bfs(o)
saida = []; n_mesh = 0
for o in ordem:
    m = modo[o.name]
    if m in ("skip", "floresta"): continue
    pai = o.parent.name if (o.parent and modo.get(o.parent.name, "skip") not in ("skip", "floresta")) else None
    d = {"n": o.name, "p": pai, "modo": m, "col": col_de(o), "mw": unity_m(o.matrix_world),
         "props": {k: (o[k] if isinstance(o[k], (int, float, str)) else str(o[k])) for k in o.keys() if not k.startswith("_")}}
    if m == "mesh":
        if o.data.name not in malhas:
            malhas[o.data.name] = exportar_malha(o.data, o.data.name); n_mesh += 1; tot_tris += malhas[o.data.name]["nt"]
        d["me"] = o.data.name
    saida.append(d)
print("objetos:", len(saida), dict(collections.Counter(d["modo"] for d in saida)), "malhas unicas:", n_mesh, "tris unicos:", tot_tris, "(%.0fs)" % (time.time() - T0))

# ---------------- Vila do Relo (instancias ligadas do Vila do Relo.blend): agora faz parte do mapa novo, mesmas posicoes.
# Ficam de fora so as colecoes que no Unity sao objetos de jogo (Biruta, Barbearia, ObjetosMoradores) e os prefabs do ModelosCenario/MataEncosta.
VILA_FORA = ("Mapa_ModelosCenario", "Mapa_Barbearia", "Mapa_Biruta", "Mapa_ObjetosMoradores", "Mapa_MataEncosta")
saida.append({"n": "Bairro_Vila", "p": None, "modo": "empty", "col": "Bairro_Vila", "mw": unity_m(Matrix.Identity(4)), "props": {}})
nv0 = len(saida)
for inst in [o for o in bpy.data.objects if o.name.startswith("Vila_") and o.instance_type == 'COLLECTION' and o.instance_collection]:
    cv = inst.instance_collection
    if cv.name in VILA_FORA: continue
    grupo = "Vila_" + cv.name
    saida.append({"n": grupo, "p": "Bairro_Vila", "modo": "empty", "col": "Bairro_Vila", "mw": unity_m(inst.matrix_world), "props": {}})
    for o in cv.all_objects:
        if o.type != 'MESH' or len(o.data.polygons) == 0 or o.hide_render or o.hide_viewport: continue
        cu = o.get("caminho_unity")
        if cu and cu.split("/")[0] in ("ModelosCenario", "MataEncosta", "ObjetosMoradores", "Biruta", "Barbearia"): continue
        if any(c.name in VILA_FORA for c in o.users_collection): continue
        if o.data.name not in malhas:
            malhas[o.data.name] = exportar_malha(o.data, o.data.name); n_mesh += 1; tot_tris += malhas[o.data.name]["nt"]
        saida.append({"n": o.name, "p": grupo, "modo": "mesh", "col": grupo, "mw": unity_m(inst.matrix_world @ o.matrix_world), "me": o.data.name, "props": {}})
print("Vila:", len(saida) - nv0, "objetos; total malhas unicas:", n_mesh, "tris unicos:", tot_tris, "(%.0fs)" % (time.time() - T0))

# ---------------- floresta: recupera cada arvore dos blocos fundidos (modelo + giro em Z + escala + posicao)
modelos = []
for base, alvo in (("ArvGLB_copa", 700), ("ArvGLB_folhas", 900)):     # mesma decimacao de lago_floresta.etapa_floresta (os modelos nao ficam salvos no .blend)
    nome = base + "_floresta"
    if bpy.data.meshes.get(nome) is None:
        src = next(m for m in bpy.data.meshes if m.name.split(".")[0] == base)
        tmp = bpy.data.objects.new("tmp_dec", src.copy()); bpy.context.scene.collection.objects.link(tmp)
        md = tmp.modifiers.new("d", 'DECIMATE'); md.ratio = min(1.0, alvo / max(1, len(src.polygons)))
        vl.update(); me = bpy.data.meshes.new_from_object(tmp.evaluated_get(bpy.context.evaluated_depsgraph_get())); me.name = nome
        dados = tmp.data; bpy.data.objects.remove(tmp, do_unlink=True); bpy.data.meshes.remove(dados)
    modelos.append(bpy.data.meshes[nome])
TV = []
for me in modelos:
    a = np.empty(len(me.vertices) * 3, np.float32); me.vertices.foreach_get("co", a); TV.append(a.reshape(-1, 3).astype(np.float64))
arvores = [[], []]; residuo_max = 0.0; falhas = 0
for nome in sorted(flor):
    me = bpy.data.objects[nome].data; Mw = bpy.data.objects[nome].matrix_world
    V = np.empty(len(me.vertices) * 3, np.float32); me.vertices.foreach_get("co", V); V = V.reshape(-1, 3).astype(np.float64)
    c = 0; N = len(V)
    while c < N:
        ok = False
        for q, A in enumerate(TV):
            n = len(A)
            if c + n > N: continue
            B = V[c:c + n]
            ma, mb = A.mean(axis=0), B.mean(axis=0); a0, b0 = A - ma, B - mb
            na = np.sqrt((a0 ** 2).sum()); s = np.sqrt((b0 ** 2).sum()) / na
            # giro em Z: Procrustes 2D
            h = (a0[:, 0] * b0[:, 1] - a0[:, 1] * b0[:, 0]).sum(); g = (a0[:, 0] * b0[:, 0] + a0[:, 1] * b0[:, 1]).sum()
            th = np.arctan2(h, g); ct, st = np.cos(th), np.sin(th)
            R = np.array([[ct, -st, 0], [st, ct, 0], [0, 0, 1]])
            t = mb - s * (R @ ma)
            res = np.abs((s * (A @ R.T) + t) - B).max()
            if res < 0.01:
                M = Matrix.Translation(t) @ Matrix.Rotation(th, 4, 'Z') @ Matrix.Scale(s, 4)
                arvores[q].append([x for r in unity_m(Mw @ M) for x in r]); residuo_max = max(residuo_max, res); c += n; ok = True; break
        if not ok: falhas += 1; break
print("floresta:", len(arvores[0]) + len(arvores[1]), "arvores (copa %d, folhas %d), residuo max %.4f, blocos com falha %d" % (len(arvores[0]), len(arvores[1]), residuo_max, falhas))
# modelos completos + versao distante (decimada) de cada arvore
flor_malhas = []
for me in modelos:
    nm = "ArvF_" + me.name; malhas[nm] = exportar_malha(me, nm)
    tmp = bpy.data.objects.new("tmp_lod", me); bpy.context.scene.collection.objects.link(tmp)
    md = tmp.modifiers.new("d", 'DECIMATE'); md.ratio = 0.18; vl.update()
    lod = bpy.data.meshes.new_from_object(tmp.evaluated_get(bpy.context.evaluated_depsgraph_get()))
    bpy.data.objects.remove(tmp, do_unlink=True)
    nl = nm + "_longe"; malhas[nl] = exportar_malha(lod, nl); bpy.data.meshes.remove(lod)
    flor_malhas.append({"perto": nm, "longe": nl, "faces_perto": len(me.polygons), "tris_longe": malhas[nl]["nt"]})
fh.close()
json.dump({"modelos": flor_malhas, "matrizes": arvores}, open(os.path.join(PASTA, "floresta.json"), "w", encoding="utf-8"))
json.dump({"objetos": saida, "malhas": malhas, "materiais": mats_info, "imagens": imgs_out, "blend": bpy.data.filepath},
          open(os.path.join(PASTA, "cidade.json"), "w", encoding="utf-8"))
print("materiais:", len(mats_info), "caixa:", sum(1 for v in mats_info.values() if "caixa" in v), "normal:", sum(1 for v in mats_info.values() if "normal" in v),
      "bump:", sum(1 for v in mats_info.values() if "altura" in v), "imagens:", len(imgs_out),
      "bin MB:", round(os.path.getsize(os.path.join(PASTA, "cidade.bin")) / 1e6), "(%.0fs)" % (time.time() - T0))
print("sujo:", bpy.data.is_dirty)
