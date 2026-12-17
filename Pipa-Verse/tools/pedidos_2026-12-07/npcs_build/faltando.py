# 07/12/2026: arquivos mudados no projeto (lista_md5_npcs.txt) que não estão na cópia web, mais as dependências deles (por guid)
import os, re, sys
O = r"D:\Pipa Verse\Pipa-Verse\PipaVerse-Unity63"; W = r"D:\Pipa Verse\PipaVerse-Web"; AQ = os.path.dirname(os.path.abspath(__file__))
idx = {}
for r, ds, fs in os.walk(os.path.join(O, 'Assets')):
    for f in fs:
        if f.endswith('.meta'):
            try:
                m = re.search(r'^guid: ([0-9a-f]{32})', open(os.path.join(r, f), encoding='utf-8', errors='ignore').read(), re.M)
                if m: idx[m.group(1)] = os.path.relpath(os.path.join(r, f[:-5]), O).replace(os.sep, '/')
            except OSError: pass
lst = [l.strip() for l in open(os.path.join(AQ, 'lista_md5_npcs.txt'), encoding='utf-8') if l.strip()]
fila = ['Assets/PipaVerse/' + f for f in lst if not os.path.exists(os.path.join(W, 'Assets', 'PipaVerse', f))]
vistos, copiar = set(), []
while fila:
    rel = fila.pop()
    if rel in vistos: continue
    vistos.add(rel)
    if not os.path.exists(os.path.join(W, rel)): copiar.append(rel)
    p = os.path.join(O, rel)
    if p.endswith(('.prefab', '.mat', '.asset', '.controller', '.overrideController')) and os.path.exists(p):
        for g in set(re.findall(r'guid: ([0-9a-f]{32})', open(p, encoding='utf-8', errors='ignore').read())):
            if g in idx: fila.append(idx[g])
open(os.path.join(AQ, 'copiar_extra.txt'), 'w', encoding='utf-8', newline=chr(10)).write(chr(10).join(copiar))
print(len(copiar)); print('\n'.join(copiar))
