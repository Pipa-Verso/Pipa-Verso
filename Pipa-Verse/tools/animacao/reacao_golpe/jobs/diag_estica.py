ACAO = globals().get("ACAO", "maos_ao_alto"); QS = globals().get("QS", (16,)); LADO = globals().get("LADO", "Right")
# Diagnóstico: arestas esticadas (>1,5) / esmagadas (<0,6) da região ombro/braço — onde ficam e de quais grupos.
import bpy, numpy as np
from collections import Counter
sc = bpy.context.scene; G = bpy.data.objects["Genies"]; ad = G.animation_data; C = bpy.data.objects["Default"]
salvo = ad.action; ad.action = None
for pb in G.pose.bones: pb.matrix_basis.identity()
bpy.context.view_layer.update()
def malha():
    ev = C.evaluated_get(bpy.context.evaluated_depsgraph_get()); me = ev.to_mesh()
    a = np.empty(len(me.vertices) * 3); me.vertices.foreach_get("co", a); ev.to_mesh_clear(); return a.reshape(-1, 3)
R0 = malha()
ED = np.empty(len(C.data.edges) * 2, dtype=np.int64); C.data.edges.foreach_get("vertices", ED); ED = ED.reshape(-1, 2)
GRP = {g.index: g.name for g in C.vertex_groups}
DONO = [GRP[max(v.groups, key=lambda x: x.weight).group] if v.groups else "" for v in C.data.vertices]
L0 = np.linalg.norm(R0[ED[:, 0]] - R0[ED[:, 1]], axis=1); OK = L0 > 0.003
sel = np.array([DONO[i].replace("Bind", "").startswith((LADO + "Arm", LADO + "Shoulder")) and not DONO[i].startswith(LADO + "ArmTwist") or DONO[i].startswith(LADO + "ArmTwist") for i in ED[:, 0]])
ad.action = bpy.data.actions[ACAO]
for q in QS:
    sc.frame_set(q); V = malha()
    L = np.linalg.norm(V[ED[:, 0]] - V[ED[:, 1]], axis=1); r = L / np.maximum(L0, 1e-9)
    m = OK & sel
    est = np.nonzero(m & (r > 1.5))[0]; esm = np.nonzero(m & (r < 0.6))[0]
    print(f"q{q}: esticadas {len(est)} (máx {r[m].max():.2f}) esmagadas {len(esm)} (mín {r[m].min():.2f})")
    print("  esticadas por par de grupos:", Counter(tuple(sorted((DONO[ED[e, 0]], DONO[ED[e, 1]]))) for e in est).most_common(8))
    print("  esmagadas por par de grupos:", Counter(tuple(sorted((DONO[ED[e, 0]], DONO[ED[e, 1]]))) for e in esm).most_common(5))
    top = est[np.argsort(-r[est])][:5]
    print("  piores:", [(round(float(r[e]), 2), DONO[ED[e, 0]], DONO[ED[e, 1]], round(float(L0[e]) * 1000, 1)) for e in top])
ad.action = salvo
