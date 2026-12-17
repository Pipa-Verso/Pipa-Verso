# [18/10/2026] Exporta o fundo do lago (coleção Fundo_lago do Lago_Reelo.blend, APROVADO pelo Eduardo) para o Unity:
# tools/uniao/unity/fundo_lago.bin + fundo_lago.json. Diferente do lago3: malhas em coordenadas LOCAIS (as pedras repetem 16 formas)
# e cada objeto leva posição/rotação/escala já em eixos do Unity (Blender x,y,z -> Unity x,z,y; triângulos invertidos).
# Vértice: pos(3) normal(3) uv(2) [cor(4) = atributo "Balanco" das plantas] em float32. Cabeçalho por malha: nv, nt, nmat, bandeiras (1 uv, 2 cor).
import bpy, json, os, struct
import numpy as np
PASTA = r"D:\Pipa Verse\Pipa-Verse\tools\uniao\unity"
fh = open(os.path.join(PASTA, "fundo_lago.bin"), "wb"); malhas = {}; objs = []

def exportar(me):
    me.calc_loop_triangles()
    nl = len(me.loops); nv = len(me.vertices); nt = len(me.loop_triangles)
    co = np.empty(nv * 3, np.float32); me.vertices.foreach_get("co", co); co = co.reshape(-1, 3)
    li = np.empty(nl, np.int32); me.loops.foreach_get("vertex_index", li)
    nrm = np.empty(nl * 3, np.float32); me.corner_normals.foreach_get("vector", nrm); nrm = nrm.reshape(-1, 3)
    uv = np.zeros((nl, 2), np.float32); tem_uv = me.uv_layers.active is not None
    if tem_uv: me.uv_layers.active.data.foreach_get("uv", uv.ravel())
    ca = me.color_attributes.get("Balanco"); cols = None
    if ca is not None:
        c = np.empty(len(ca.data) * 4, np.float32); ca.data.foreach_get("color", c); c = c.reshape(-1, 4)
        cols = c[li] if ca.domain == 'POINT' else c
    tl = np.empty(nt * 3, np.int32); me.loop_triangles.foreach_get("loops", tl); tl = tl.reshape(-1, 3)
    partes = [co[li], nrm, uv] + ([cols] if cols is not None else [])
    C = np.concatenate(partes, axis=1).astype(np.float32)
    Cq = np.ascontiguousarray(np.round(C, 5)); key = Cq.view(np.dtype((np.void, Cq.dtype.itemsize * Cq.shape[1]))).ravel()
    _, idx, inv = np.unique(key, return_index=True, return_inverse=True)
    V = C[idx].copy(); T = inv.ravel()[tl]
    V[:, [1, 2]] = V[:, [2, 1]]; V[:, [4, 5]] = V[:, [5, 4]]; T = np.ascontiguousarray(T[:, [0, 2, 1]]).astype(np.int32)
    flags = (1 if tem_uv else 0) | (2 if cols is not None else 0)
    pos = fh.tell(); fh.write(struct.pack("<iiii", len(V), len(T), 1, flags)); fh.write(V.astype(np.float32).tobytes()); fh.write(T.tobytes()); fh.write(struct.pack("<i", len(T)))
    return {"pos": pos, "nv": int(len(V)), "nt": int(len(T)), "mat": me.materials[0].name if me.materials else "sem", "cor": cols is not None}

for o in bpy.data.collections["Fundo_lago"].all_objects:
    me = o.data
    if me.name not in malhas: malhas[me.name] = exportar(me)
    loc, rot, esc = o.matrix_world.decompose()
    objs.append({"n": o.name, "me": me.name, "col": o.users_collection[0].name,
                 "p": [loc.x, loc.z, loc.y], "r": [-rot.x, -rot.z, -rot.y, rot.w], "s": [esc.x, esc.z, esc.y]})
fh.close()
json.dump({"objetos": objs, "malhas": malhas}, open(os.path.join(PASTA, "fundo_lago.json"), "w", encoding="utf-8"))
print("fundo_lago:", len(objs), "objetos,", len(malhas), "malhas,", sum(m["nt"] for m in malhas.values()), "triângulos únicos; MB %.0f" % (os.path.getsize(os.path.join(PASTA, "fundo_lago.bin")) / 1e6))
