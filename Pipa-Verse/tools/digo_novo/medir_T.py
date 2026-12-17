import bpy, numpy as np
N = bpy.data.objects["Digo_novo_malha"]; R = bpy.data.objects["Digo_novo_rig"]
co = np.empty(len(N.data.vertices) * 3); N.data.vertices.foreach_get("co", co); co = co.reshape(-1, 3)
M = np.array(N.matrix_world); co = co @ M[:3, :3].T + M[:3, 3]
J = {b.name: (np.array(R.matrix_world @ b.head_local), np.array(R.matrix_world @ b.tail_local)) for b in R.data.bones}
for n in ("Hips","Spine","Spine1","Spine2","Neck","Head","LeftShoulder","LeftArm","LeftForeArm","LeftHand","LeftUpLeg","LeftLeg","LeftFoot","LeftToeBase"):
    print(n, J[n][0].round(3), "->", J[n][1].round(3))
x, y, z = co[:, 0], co[:, 1], co[:, 2]
# axila: em cada x de 0.15 a 0.30, menor z do braço (acima de 1.0) e maior z do tronco abaixo
for xs in (0.14, 0.16, 0.18, 0.20, 0.22, 0.25, 0.30):
    m = np.abs(x - xs) < 0.004
    zz = np.sort(z[m]); 
    # lacunas em z
    gaps = [(round(zz[i],3), round(zz[i+1],3)) for i in range(len(zz)-1) if zz[i+1]-zz[i] > 0.02]
    print("x", xs, "z faixa", zz.min().round(3), zz.max().round(3), "lacunas", gaps[:3])
# virilha: menor z em x≈0 do tronco/short
m = np.abs(x) < 0.01; print("x~0 z min (virilha):", z[m & (z > 0.3)].min().round(3))
for zs in (0.80, 0.75, 0.70, 0.65, 0.60, 0.55, 0.50, 0.45):
    mm = np.abs(z - zs) < 0.004; xx = np.sort(x[mm]); gaps = [(round(xx[i],3), round(xx[i+1],3)) for i in range(len(xx)-1) if xx[i+1]-xx[i] > 0.01]
    print("z", zs, "x", xx.min().round(3), xx.max().round(3), "lacunas", gaps)
# tênis esquerdo (x>0): z<0.14
m = (x > 0.02) & (z < 0.13)
s = co[m]; print("tênis E: x", s[:,0].min().round(3), s[:,0].max().round(3), "y (ponta,calcanhar)", s[:,1].min().round(3), s[:,1].max().round(3), "z", s[:,2].min().round(3), s[:,2].max().round(3))
for zs in (0.20, 0.16, 0.13, 0.10):
    mm = (np.abs(z - zs) < 0.004) & (x > 0.02); print(" z", zs, "y", y[mm].min().round(3), y[mm].max().round(3), "x", x[mm].min().round(3), x[mm].max().round(3))
# mão esquerda
m = x > 0.6; h = co[m]; print("mão E: x max", x.max().round(3), "z", h[:,2].min().round(3), h[:,2].max().round(3), "y", h[:,1].min().round(3), h[:,1].max().round(3))
for xs in (0.30, 0.35, 0.40, 0.45, 0.55, 0.62, 0.66, 0.70):
    mm = np.abs(x - xs) < 0.003; print(" x", xs, "z", z[mm].min().round(3), z[mm].max().round(3), "y", y[mm].min().round(3), y[mm].max().round(3), "n", mm.sum())
