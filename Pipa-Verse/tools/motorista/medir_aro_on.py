import bpy, numpy as np
from mathutils import Vector
D = r"D:\Pipa Verse\Pipa-Verse\tools\motorista"
bpy.app.driver_namespace["clipes_motorista"] = ["__nenhum__"]
g = {"__name__": "__x__", "bpy": bpy}; exec(compile(open(D + r"\dirigir_clipes.py", encoding="utf-8").read(), "dc", "exec"), g)
bpy.app.driver_namespace["clipes_motorista"] = None
gg = g["g"]; CV, NV, O = gg["CV"], gg["NV"], gg["O"]
o = bpy.data.objects["Volante_Mercedes_0"]; M = o.matrix_world
P = np.array([tuple(M @ v.co) for v in o.data.vertices]); c = np.array(CV); n = np.array(NV)
v = P - c; h = v @ n; pl = v - np.outer(h, n); r = np.linalg.norm(pl, axis=1)
print("normal", tuple(round(x, 2) for x in NV), "centro", tuple(round(x, 3) for x in CV - O))
hist = np.histogram(r, bins=24, range=(0, r.max()))
for cnt, a in zip(hist[0], hist[1]): print(" r %.3f  %d" % (a, cnt))
ext = r > r.max() - 0.045
print("aro externo: r %.3f..%.3f  h %.3f..%.3f" % (r[ext].min(), r[ext].max(), h[ext].min(), h[ext].max()))
# centro do tubo: ajusta círculo (raio médio entre min e max) e tubo = metade da largura
rc = (r[ext].min() + r[ext].max()) / 2; hc = (h[ext].min() + h[ext].max()) / 2
print("sugestão raio %.3f tubo radial %.4f tubo normal %.4f desloc normal %.4f" % (rc, (r[ext].max() - r[ext].min()) / 2, (h[ext].max() - h[ext].min()) / 2, hc))
anel = P[ext]; cc = Vector(anel.mean(axis=0))
print("centro do anel externo", tuple(round(x, 3) for x in cc - O), "desvio do CV (cm)", round((cc - CV).length * 100, 2))
v2 = anel - np.array(cc); h2 = v2 @ n; r2 = np.linalg.norm(v2 - np.outer(h2, n), axis=1)
print("raio a partir do centro novo: %.3f..%.3f" % (r2.min(), r2.max()))
import math
UPV = gg["UPV"]; LADO = gg["LADO"]
ang = np.degrees(np.arctan2(v2 @ np.array(UPV), v2 @ np.array(LADO)))
# onde os raios encostam no aro: vértices do volante perto do raio interno do aro, por ângulo
v3 = P - np.array(cc); h3 = v3 @ n; r3 = np.linalg.norm(v3 - np.outer(h3, n), axis=1); a3 = np.degrees(np.arctan2(v3 @ np.array(UPV), v3 @ np.array(LADO)))
sel = (r3 > 0.10) & (r3 < 0.16)
print("ângulos (0 = esquerda do motorista, 90 = topo) com raio/travessa entre 10 e 16 cm:", sorted(set(int(round(a / 10) * 10) for a in a3[sel])))
