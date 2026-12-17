"""T06: acha, em toda malha .asset de chão usada na ReeloCity, submalhas que são CÓPIA de outra submalha da mesma malha
(mesmos triângulos em XZ, a poucos mm de altura) — dois chãos um por cima do outro dentro do mesmo objeto.
Uso: python copias_submalha.py chao.pkl saida.txt"""
import sys, pickle, collections, numpy as np
sys.path.insert(0, __import__('os').path.dirname(__file__))
import cena_chao as C
P = pickle.load(open(sys.argv[1], 'rb'))
porm = collections.defaultdict(list)
for p in P:
    porm[(p['malha'], p['malha_id'])].append(p)
out = []
for (mp, mid), ps in porm.items():
    nome, pos, subs = C.ler_malha(C.RAIZ + mp, mid)
    chaves = []
    for t in subs:
        if len(t) == 0: chaves.append({}); continue
        c = pos[t]
        k = {}
        for i, tri in enumerate(c):
            xz = tuple(sorted(tuple(np.round(v[[0, 2]], 3)) for v in tri))
            k[xz] = (i, float(tri[:, 1].mean()))
        chaves.append(k)
    for a in range(len(subs)):
        for b in range(len(subs)):
            if a == b or not chaves[a] or not chaves[b]: continue
            comum = [(chaves[a][x][1] - chaves[b][x][1]) for x in chaves[a] if x in chaves[b]]
            if len(comum) < 4: continue
            dy = np.array(comum)
            if np.median(dy) <= 0 or np.median(dy) > 0.05: continue   # a acima de b, até 5 cm
            objs = sorted(set(p['caminho'] for p in ps))
            out.append('%s fileID %s | sub %d (%d tri) ACIMA de sub %d (%d tri): %d triângulos iguais em XZ, dy mediano %.4f m | objetos: %s' % (
                mp, mid, a, len(subs[a]), b, len(subs[b]), len(comum), float(np.median(dy)), objs))
open(sys.argv[2], 'w', encoding='utf-8').write('\n'.join(out) + '\n')
print(len(out), 'pares de submalha copiada')
