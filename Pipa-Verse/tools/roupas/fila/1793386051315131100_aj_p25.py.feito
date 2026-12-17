import bpy, numpy as np
for n in ('A1_Calca', 'A1_Calca_Roxo', 'A6_Calca', 'A4_Calca_Pink', 'A7_Calca_Vermelha', 'A11_Calca', 'A9_Calca_azul', 'A14_Short_azul'):
    me = bpy.data.objects[n].data
    P = np.array([v.co[:] for v in me.vertices]); E = np.array([e.vertices[:] for e in me.edges])
    a, b = P[E[:, 0]], P[E[:, 1]]
    cruza = (np.sign(a[:, 0]) != np.sign(b[:, 0])) & (np.minimum(a[:, 2], b[:, 2]) < 0.60) & (np.abs(a[:, 0]) > 1e-5) & (np.abs(b[:, 0]) > 1e-5)
    print(n, 'arestas cruzando o meio abaixo de 0,60:', int(cruza.sum()), 'z', np.round(np.sort(np.minimum(a[cruza, 2], b[cruza, 2]))[:6], 3))
