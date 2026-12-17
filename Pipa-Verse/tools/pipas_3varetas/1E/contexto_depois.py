# 11/11/2026 (agente 1E): copia tools/pipas_3varetas/1D/contexto_cenario.json trocando a matriz de mundo das 15
# PipaRealista_Painel_* pela lida AGORA do YAML salvo da ReeloCity (sem abrir a cena) -> 1E/contexto_depois.json.
# Assim a medição "depois" (p3v_painel_1e.cs depois|...) usa a posição que ficou gravada de verdade no disco.
import re, json, sys, numpy as np, os
CENA = r"D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63/Assets/PipaVerse/Cenas/ReeloCity.unity"
t = open(CENA, encoding='utf-8', errors='replace').read()
NUM = r'-?\d+(?:\.\d+)?(?:[eE][-+]?\d+)?'
def bloco(fid):
    i = t.find('\n--- !u!4 &%s\n' % fid)
    if i < 0: i = t.find('\n--- !u!4 &%s ' % fid)
    j = t.find('\n--- !u!', i + 5); return t[i:j]
def M(b):
    v = lambda k: [float(x) for x in re.findall(NUM, re.search(k + r': ([^\n]*)', b).group(1))]
    lp = v('m_LocalPosition')[:3]; x, y, z, w = v('m_LocalRotation')[:4]; ls = v('m_LocalScale')[:3]
    R = np.array([[1-2*(y*y+z*z), 2*(x*y-z*w), 2*(x*z+y*w)], [2*(x*y+z*w), 1-2*(x*x+z*z), 2*(y*z-x*w)], [2*(x*z-y*w), 2*(y*z+x*w), 1-2*(x*x+y*y)]])
    m = np.eye(4); m[:3, :3] = R @ np.diag(ls); m[:3, 3] = lp; return m
def mundo(fid):
    b = bloco(fid); m = M(b); f = re.search(r'm_Father: \{fileID: (-?\d+)', b).group(1)
    while f != '0':
        b = bloco(f); m = M(b) @ m; f = re.search(r'm_Father: \{fileID: (-?\d+)', b).group(1)
    return m
ctx = json.load(open(r"D:/Pipa Verse/Pipa-Verse/tools/pipas_3varetas/1D/contexto_cenario.json"))
n = 0
for d in ctx['decor']:
    if not d['nome'].startswith('PipaRealista_Painel_'): continue
    i = t.find('\n  m_Name: %s\n' % d['nome']); s = t.rfind('\n--- !u!1 &', 0, i)
    tf = re.search(r'component: \{fileID: (-?\d+)\}', t[s:i]).group(1)
    W = mundo(tf); d['m'] = W.T.flatten().tolist(); n += 1
    print(d['nome'], np.round(W[:3, 3], 4))
out = r"D:/Pipa Verse/Pipa-Verse/tools/pipas_3varetas/1E/contexto_depois.json"
json.dump(ctx, open(out, 'w')); print('trocadas', n, '->', out)
