# Vão mínimo entre as malhas das patas (LEI patas separadas): pares FE×FD, TE×TD, FE×TE, FD×TD, em todos os quadros.
import bpy
from mathutils.kdtree import KDTree
arm = bpy.data.objects["Gato_rig"]; g = bpy.data.objects["Gato"]; sc = bpy.context.scene
ACAO = globals().get("ACAO", "correr"); ac = bpy.data.actions[ACAO]; arm.animation_data.action = ac; T = int(ac.frame_end) + 1
G = {"FE": ("mao.E", "dedosf.E"), "FD": ("mao.D", "dedosf.D"), "TE": ("canela.E", "dedost.E"), "TD": ("canela.D", "dedost.D")}
idx = {k: [v.index for v in g.data.vertices if v.groups and g.vertex_groups[max(v.groups, key=lambda e: e.weight).group].name in n] for k, n in G.items()}
pares = [("FE", "FD"), ("TE", "TD"), ("FE", "TE"), ("FD", "TD"), ("FE", "TD"), ("FD", "TE")]
pior = {p: (9, 0) for p in pares}
for f in range(T):
    sc.frame_set(f); bpy.context.view_layer.update(); dg = bpy.context.evaluated_depsgraph_get(); me = g.evaluated_get(dg).to_mesh()
    P = {k: [me.vertices[i].co.copy() for i in ii] for k, ii in idx.items()}
    g.evaluated_get(dg).to_mesh_clear()
    for a, b in pares:
        kd = KDTree(len(P[b])); [kd.insert(c, i) for i, c in enumerate(P[b])]; kd.balance()
        d = min(kd.find(c)[2] for c in P[a])
        if d < pior[(a, b)][0]: pior[(a, b)] = (d, f)
print("vão mínimo entre patas (cm, quadro):", {f"{a}x{b}": (round(d * 100, 1), f) for (a, b), (d, f) in pior.items()})
