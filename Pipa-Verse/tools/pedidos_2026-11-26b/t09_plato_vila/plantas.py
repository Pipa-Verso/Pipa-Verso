# t09: posições das plantas por instância (PlantasInstanciadas.Dados) da cena-fonte, para não pôr casa em cima de árvore.
import re, struct, pickle, sys
import numpy as np

def ler(cena, G):
    s = open(cena, encoding='utf-8', errors='replace').read()
    out = []
    for m in re.finditer(r'  Dados: \{fileID: 4900000, guid: ([0-9a-f]+), type: 3\}', s):
        ini = s.rfind('--- !u!114', 0, m.start())
        doc = s[ini:m.start()]
        k = doc.find('  Tipos:')
        if k < 0: continue
        blocos = re.split(r'\n  - Nome: ', doc[k:])[1:]
        niveis = [b.count('Altura:') for b in blocos]
        nomes = [b.split('\n', 1)[0] for b in blocos]
        arq = G.get(m.group(1))
        if not arq: continue
        by = open(arq, 'rb').read(); q = 0
        for t, nN in enumerate(niveis):
            if q >= len(by): break
            n = struct.unpack_from('<i', by, q)[0]; q += 4
            for i in range(n):
                mm = np.array(struct.unpack_from('<16f', by, q)).reshape(4, 4); q += 64
                tam = struct.unpack_from('<f', by, q)[0]; q += 16 + 4 * nN
                esc = max(np.linalg.norm(mm[:3, 0]), np.linalg.norm(mm[:3, 1]), np.linalg.norm(mm[:3, 2]))
                out.append((nomes[t], mm[:3, 3].copy(), tam * esc))
    return out

if __name__ == '__main__':
    SCR = sys.argv[1]
    G = pickle.load(open(SCR + '/guids.pkl', 'rb'))
    p = ler(r'D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63/Assets/PipaVerse/Cenas/ReeloCity.unity', G)
    pickle.dump(p, open(SCR + '/plantas.pkl', 'wb'))
    print(len(p))
    for n, pos, t in p:
        if -90 < pos[0] < 90 and -20 < pos[2] < 50: print(n, pos.round(1), round(t, 1))
