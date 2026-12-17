# Item 17 (02/12): apaga do arvores.bytes as árvores da FlorestaReelo DENTRO de prédio/casa: tronco dentro da caixa (BoxCollider)
# OU copa entrando ≥ 1,0 m nos dois eixos horizontais (lista de floresta_x.py -> floresta_x_antes.json).
# uso: python apagar_floresta.py simular | aplicar
import struct, json, sys, numpy as np
ARQ = 'D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63/Assets/PipaVerse/Cenario/ReeloCity/Floresta/arvores.bytes'
L = json.load(open('floresta_x_antes.json', encoding='utf-8'))
alvo = {(r['modelo'], r['indice']): r for r in L if r['tronco_dentro'] or min(r['entra_m'][0], r['entra_m'][2]) >= 1.0}
b = open(ARQ, 'rb').read(); p = 0; out = bytearray(); tirou = []; total = 0; q = 0
while p < len(b):
    n, = struct.unpack_from('<i', b, p); p += 4
    M = np.frombuffer(b, np.float32, n * 16, p).reshape(n, 16); p += n * 64; total += n
    fica = np.array([(q, i) not in alvo for i in range(n)], bool)
    for i in np.where(~fica)[0]:
        pos = [round(float(M[i, 3]), 2), round(float(M[i, 7]), 2), round(float(M[i, 11]), 2)]
        assert pos == alvo[(q, int(i))]['pos'], (q, i, pos)          # confere que é a mesma árvore da lista
        tirou.append((q, int(i), pos))
    out += struct.pack('<i', int(fica.sum())) + M[fica].tobytes(); q += 1
assert len(tirou) == len(alvo), (len(tirou), len(alvo))
print(f'árvores {total} -> {total - len(tirou)} (apagadas {len(tirou)})')
for t in tirou: print('  apagada modelo %d #%d em %s (%s)' % (t[0], t[1], t[2], 'tronco dentro' if alvo[t[:2]]['tronco_dentro'] else 'copa entra %s m' % alvo[t[:2]]['entra_m']))
if sys.argv[1:] == ['aplicar']:
    open(ARQ, 'wb').write(bytes(out)); print('GRAVADO', ARQ)
