SAIDA="med_ombro_depois.json"
# Esticamento da CAMISETA no ombro/axila e na gola, por ação aprovada (p99 / p99.9 de |log(comprimento/repouso)| das arestas).
import bpy, numpy as np, json
R = bpy.data.objects["Digo_novo_rig"]; M = bpy.data.objects["Digo_novo_malha"]; me = M.data; nv = len(me.vertices); sc = bpy.context.scene
ACOES = globals().get("ACOES", ["digo_andar_APROVADA", "digo_correr_APROVADA", "digo_acenar_APROVADA", "digo_falar_APROVADA", "digo_comemorar_APROVADA", "digo_frustrado"])
def coords():
    ev = M.evaluated_get(bpy.context.evaluated_depsgraph_get()); m = ev.to_mesh(); a = np.empty(nv * 3); m.vertices.foreach_get("co", a); ev.to_mesh_clear()
    W_ = np.array(M.matrix_world); return a.reshape(-1, 3) @ W_[:3, :3].T + W_[:3, 3]
img = bpy.data.images["Image_0"]; Wd, Hd = img.size; px = np.empty(Wd * Hd * 4, np.float32); img.pixels.foreach_get(px); px = px.reshape(Hd, Wd, 4)
uvl = np.empty(len(me.loops) * 2); me.uv_layers.active.data.foreach_get("uv", uvl); uvl = uvl.reshape(-1, 2)
lv = np.empty(len(me.loops), np.int64); me.loops.foreach_get("vertex_index", lv); uvv = np.zeros((nv, 2)); uvv[lv] = uvl
rgb = px[np.clip((uvv[:, 1] % 1) * Hd, 0, Hd - 1).astype(int), np.clip((uvv[:, 0] % 1) * Wd, 0, Wd - 1).astype(int), :3]
verm = (rgb[:, 0] > 0.25) & (rgb[:, 0] > 2 * rgb[:, 1])
act0 = R.animation_data.action; R.animation_data.action = None
for pb in R.pose.bones: pb.matrix_basis.identity()
bpy.context.view_layer.update(); c0 = coords()
ed = np.empty(len(me.edges) * 2, dtype=np.int64); me.edges.foreach_get("vertices", ed); ed = ed.reshape(-1, 2)
ax = np.abs(c0[:, 0]); z = c0[:, 2]
REG = {"ombro": verm & (ax > 0.10) & (ax < 0.40) & (z > 0.90) & (z < 1.32), "gola": verm & (ax < 0.15) & (z > 1.18)}
L0 = np.linalg.norm(c0[ed[:, 0]] - c0[ed[:, 1]], axis=1)
sel = {k: m[ed[:, 0]] & m[ed[:, 1]] & (L0 > 0.002) for k, m in REG.items()}
res = {}
for nome in ACOES:
    a = bpy.data.actions[nome]; R.animation_data.action = a
    f0, f1 = map(int, a.frame_range); pior = {k: np.zeros(int(s.sum())) for k, s in sel.items()}
    for f in range(f0, f1 + 1, 3):
        sc.frame_set(f); c = coords()
        for k, s in sel.items():
            d = np.abs(np.log(np.linalg.norm(c[ed[s, 0]] - c[ed[s, 1]], axis=1) / L0[s])); pior[k] = np.maximum(pior[k], d)
    res[nome] = {k: [round(100 * (np.exp(np.percentile(v, p)) - 1)) for p in (99, 99.9)] for k, v in pior.items()}
    print(nome, res[nome])
R.animation_data.action = act0
json.dump(res, open(r"D:/Pipa Verse/Pipa-Verse/tools/digo_novo/" + globals().get("SAIDA", "med_ombro_antes.json"), "w"))
