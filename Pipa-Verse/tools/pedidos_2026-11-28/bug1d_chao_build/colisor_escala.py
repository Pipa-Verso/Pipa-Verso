"""bug1d: todo '<nome>_colisor' do núcleo da cópia: escala de mundo do pai (Separar põe localScale = lossyScale, certo só com pai ~1)."""
import sys, numpy as np
from chao_colisores import ler
from cena_chao import quat_mat
cena = 'D:/Pipa Verse/PipaVerse-Web/Assets/PipaVerse/Cenas/ReeloCity.unity'
d = ler(cena)
tr = {x['go']: x for x in d.values() if x['t'] in (4, 224) and 'go' in x}
wc = {}
def mundo(tid):
    if tid in wc: return wc[tid]
    t = d[tid]; M = np.eye(4); M[:3, :3] = quat_mat(t.get('rot', [0, 0, 0, 1])) * np.array(t.get('esc', [1, 1, 1])); M[:3, 3] = t.get('pos', [0, 0, 0])
    f = t.get('father')
    if f and f != '0' and f in d and d[f]['t'] in (4, 224): M = mundo(f) @ M
    wc[tid] = M; return M
tot = ruins = 0; ex = []
for go, t in tr.items():
    n = d.get(go, {}).get('name', '')
    if not n.endswith('_colisor'): continue
    tot += 1
    f = t.get('father')
    if not f or f == '0' or f not in d: continue
    Pm = mundo(f)[:3, :3]; esc = np.linalg.norm(Pm, axis=0)
    if np.abs(esc - 1).max() > 1e-3 or np.linalg.det(Pm) < 0:
        ruins += 1; ex.append((n, np.round(esc, 3), np.linalg.det(Pm)))
print('"_colisor" no núcleo da cópia:', tot, '| com pai de escala != 1 ou espelhado (Separar erra a escala):', ruins)
for e in ex[:20]: print('  ', e)
g = [x for x in d.values() if x['t'] == 1 and x.get('name', '').startswith('Chao_grama_cidade')]
print('objetos Chao_grama_cidade* no núcleo da cópia:', [x['name'] for x in g])
