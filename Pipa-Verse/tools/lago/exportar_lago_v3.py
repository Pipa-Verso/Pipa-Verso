# [05/10/2026] Exporta o lago v3 (Lago_Reelo.blend, aprovado no Blender) para o Unity: tools/uniao/unity/lago3.bin + lago3.json.
# Formato igual ao cidade.bin (coordenadas Unity x,z,y; triangulos invertidos), mas o cabecalho traz bandeiras em vez de "temUV":
#   bit 1 = tem UV, bit 2 = tem cor por vertice (atributo "Mistura": R terra, G areia, B cascalho; grama = 1 - R - G - B).
#   Vertice: pos(3) normal(3) uv(2) [cor(4)] em float32.
import bpy, json, os, struct
import numpy as np
PASTA = r"D:\Pipa Verse\Pipa-Verse\tools\uniao\unity"
NOMES = ["Chao_grama_cidade", "Chao_lago", "Chao_lago_margem", "Chao_riacho", "Lago_agua", "Riacho_agua", "Pedras_lago"]
fh = open(os.path.join(PASTA, "lago3.bin"), "wb"); malhas = {}; objs = []

def exportar(o):
    me = o.data; me.calc_loop_triangles()
    nl = len(me.loops); nv = len(me.vertices); nt = len(me.loop_triangles)
    co = np.empty(nv * 3, np.float32); me.vertices.foreach_get("co", co); co = co.reshape(-1, 3)
    W = np.array(o.matrix_world, np.float32); co = co @ W[:3, :3].T + W[:3, 3]          # ja em mundo (objetos sem transform no Unity)
    li = np.empty(nl, np.int32); me.loops.foreach_get("vertex_index", li)
    nrm = np.empty(nl * 3, np.float32); me.corner_normals.foreach_get("vector", nrm); nrm = nrm.reshape(-1, 3)
    uv = np.zeros((nl, 2), np.float32); tem_uv = me.uv_layers.active is not None
    if tem_uv: me.uv_layers.active.data.foreach_get("uv", uv.ravel())
    ca = me.color_attributes.get("Mistura"); cols = None
    if ca is not None:
        c = np.empty(len(ca.data) * 4, np.float32); ca.data.foreach_get("color", c); c = c.reshape(-1, 4)
        cols = c[li] if ca.domain == 'POINT' else c
    tl = np.empty(nt * 3, np.int32); me.loop_triangles.foreach_get("loops", tl); tl = tl.reshape(-1, 3)
    tp = np.empty(nt, np.int32); me.loop_triangles.foreach_get("polygon_index", tp)
    pm = np.empty(len(me.polygons), np.int32); me.polygons.foreach_get("material_index", pm); nmat = max(1, len(me.materials)); tm = np.clip(pm[tp], 0, nmat - 1)
    partes = [co[li], nrm, uv] + ([cols] if cols is not None else [])
    C = np.concatenate(partes, axis=1).astype(np.float32)
    Cq = np.ascontiguousarray(np.round(C, 5)); key = Cq.view(np.dtype((np.void, Cq.dtype.itemsize * Cq.shape[1]))).ravel()
    _, idx, inv = np.unique(key, return_index=True, return_inverse=True)
    V = C[idx].copy(); T = inv.ravel()[tl]
    V[:, [1, 2]] = V[:, [2, 1]]; V[:, [4, 5]] = V[:, [5, 4]]; T = T[:, [0, 2, 1]]
    ordem = np.argsort(tm, kind="stable"); T = np.ascontiguousarray(T[ordem]).astype(np.int32); tm = tm[ordem]
    cont = np.bincount(tm, minlength=nmat).astype(np.int32)
    flags = (1 if tem_uv else 0) | (2 if cols is not None else 0)
    pos = fh.tell(); fh.write(struct.pack("<iiii", len(V), len(T), nmat, flags)); fh.write(V.astype(np.float32).tobytes()); fh.write(T.tobytes()); fh.write(cont.tobytes())
    return {"pos": pos, "nv": int(len(V)), "nt": int(len(T)), "mats": [m.name if m else "sem" for m in me.materials] or ["sem"], "cor": cols is not None}

for n in NOMES:
    o = bpy.data.objects[n]; malhas[n] = exportar(o); objs.append({"n": n, "me": n})
fh.close()
json.dump({"objetos": objs, "malhas": malhas}, open(os.path.join(PASTA, "lago3.json"), "w", encoding="utf-8"))
print("lago3:", [(n, malhas[n]["nt"], malhas[n]["mats"], malhas[n]["cor"]) for n in NOMES], "MB %.0f" % (os.path.getsize(os.path.join(PASTA, "lago3.bin")) / 1e6))
