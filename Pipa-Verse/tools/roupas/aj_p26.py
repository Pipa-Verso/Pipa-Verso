import bpy, numpy as np
B = r"D:/Pipa Verse/Pipa-Verse/Roupas/Meninas/Conjuntos_Ali_antes_pesos_2026-10-30.blend"
with bpy.data.libraries.load(B) as (src, dst): dst.objects = ['A1_Calca', 'A11_Calca']
for ob in dst.objects:
    me = ob.data
    P = np.array([v.co[:] for v in me.vertices]); E = np.array([e.vertices[:] for e in me.edges])
    a, b = P[E[:, 0]], P[E[:, 1]]
    cruza = (np.sign(a[:, 0]) != np.sign(b[:, 0])) & (np.minimum(a[:, 2], b[:, 2]) < 0.60) & (np.abs(a[:, 0]) > 1e-5) & (np.abs(b[:, 0]) > 1e-5)
    meio = (np.abs(P[:, 0]) < 1e-5) & (P[:, 2] < 0.6)
    print(me.name, 'original: cruzando', int(cruza.sum()), 'vértices em x=0 abaixo de 0,6:', int(meio.sum()), 'z', np.round(np.sort(P[meio, 2])[:5], 3))
    bpy.data.objects.remove(ob); bpy.data.meshes.remove(me)
