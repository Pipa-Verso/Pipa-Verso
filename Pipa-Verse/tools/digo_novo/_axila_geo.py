import bpy, numpy as np
d = np.load(r"D:/Pipa Verse/Pipa-Verse/tools/digo_novo/pesos_antes_axila.npz"); W = d["W"]; nomes = list(d["nomes"])
M = bpy.data.objects["Digo_novo_malha"]; me = M.data; nv = len(me.vertices)
co = np.empty(nv * 3); me.vertices.foreach_get("co", co); co = co.reshape(-1, 3); W_ = np.array(M.matrix_world); co = co @ W_[:3, :3].T + W_[:3, 3]
W = W / np.maximum(W.sum(1, keepdims=True), 1e-9)
a = W[:, nomes.index("LeftArm")]; s = W[:, nomes.index("LeftShoulder")]
x, y, z = co.T
print("T-pose? junta LeftArm z ~1.168. Faixa de z/x do lado esquerdo:")
for z0, z1 in ((1.20, 1.26), (1.14, 1.20), (1.08, 1.14), (1.02, 1.08), (0.96, 1.02), (0.90, 0.96)):
    lin = []
    for x0 in np.arange(0.10, 0.36, 0.02):
        m = (x > x0) & (x < x0 + 0.02) & (z > z0) & (z < z1)
        lin.append(f"{a[m].mean():.2f}" if m.sum() > 20 else "  - ")
    print(f"z {z0:.2f}-{z1:.2f} braço:", " ".join(lin))
print("x:", " ".join(f"{v:.2f}" for v in np.arange(0.10, 0.36, 0.02)))
