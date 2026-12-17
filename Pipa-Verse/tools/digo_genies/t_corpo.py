import sys, types, numpy as np
for n in ('bpy', 'mathutils'):
    m = types.ModuleType(n); m.Vector = object; m.Matrix = object; sys.modules[n] = m
sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/roupas"); sys.path.insert(0, '.')
import importar_pecas as ip, unity_mesh as um, corpo_jogo as CJ
P = ip.ler_peca(ip.PECAS_DIR + "/AvatarBase_recmdZ4c4ENEO817.asset", True)
partes = [(um.ler_malha(p['malha']), p['ossos']) for p in P if p['malha']]
pre = CJ.preset('Male', 'Heavy'); print('preset Heavy:', len(pre), 'ossos;', [k for k in pre][:8])
esq, W = CJ.ligacao(partes); print('juntas com ligação', len(W), 'de', len(esq))
id0 = CJ.montar(partes, 'Male', 'Nada', None)
print('identidade (sem preset/forma): erro max mm', max(float(np.abs(a - CJ.u2b(m['pos'])).max()) for a, (m, _) in zip(id0, partes)) * 1000)
f = CJ.montar(partes, 'Male', 'Nada', 'menino')
print('só forma: desloc max mm', max(float(np.linalg.norm(a - CJ.u2b(m['pos']), axis=1).max()) for a, (m, _) in zip(f, partes)) * 1000)
h = CJ.montar(partes, 'Male', 'Heavy', 'menino')
for a, (m, o) in zip(h, partes): print(m['nome'][:30], len(a), 'desloc max mm', round(float(np.linalg.norm(a - CJ.u2b(m['pos']), axis=1).max()) * 1000, 1), 'zmin', round(float(a[:, 2].min()) * 1000, 1))
np.save('heavy_menino.npy', np.array(h, dtype=object), allow_pickle=True)
