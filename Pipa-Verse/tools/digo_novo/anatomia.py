import bpy, numpy as np
M = bpy.data.objects["Digo_novo_malha"]; nv = len(M.data.vertices)
co = np.empty(nv * 3); M.data.vertices.foreach_get("co", co); co = co.reshape(-1, 3); W = np.array(M.matrix_world); co = co @ W[:3, :3].T + W[:3, 3]
x, y, z = co.T
print("gancho (x≈0, menor z do tronco acima de 0,3):", z[(np.abs(x) < 0.01) & (z > 0.3)].min().round(3))
print("perna esquerda: z | largura x | frente-trás y | centro x,y")
for zs in np.arange(0.60, 0.04, -0.03):
    m = (x > 0.03) & (x < 0.30) & (np.abs(z - zs) < 0.004)
    if m.sum() < 5: continue
    print(f"{zs:.2f} | {x[m].max()-x[m].min():.3f} | {y[m].max()-y[m].min():.3f} | {(x[m].max()+x[m].min())/2:.3f},{(y[m].max()+y[m].min())/2:.3f}")
print("braço esquerdo: x | altura z | frente-trás y | centro z,y")
for xs in np.arange(0.16, 0.86, 0.04):
    m = (np.abs(x - xs) < 0.003) & (z > 1.0)
    if m.sum() < 5: continue
    print(f"{xs:.2f} | {z[m].max()-z[m].min():.3f} | {y[m].max()-y[m].min():.3f} | {(z[m].max()+z[m].min())/2:.3f},{(y[m].max()+y[m].min())/2:.3f}")
