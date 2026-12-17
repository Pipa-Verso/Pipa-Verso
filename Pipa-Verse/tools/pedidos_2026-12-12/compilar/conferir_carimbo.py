# 12/12/2026: prova de que a cópia da compilação está com a versão ATUAL de cada arquivo do projeto que ela usa.
# A cópia reduz texturas e o Unity da cópia regrava .asset/.mat, então md5 projeto x cópia não serve. O sincronizar.py
# grava em web_origem.json o carimbo (tamanho + data) do original que copiou: carimbo == original atual => cópia atual.
import json, os, sys
O = r"D:\Pipa Verse\Pipa-Verse\PipaVerse-Unity63"; W = r"D:\Pipa Verse\PipaVerse-Web"
car = json.load(open(os.path.join(W, 'web_origem.json'), encoding='utf-8'))
iguais = velhos = sumiu_orig = falta_copia = 0; ex = []
for rel, c in car.items():
    if c is None or '/.git/' in rel: continue
    o = os.path.join(O, rel)
    if not os.path.isfile(o): sumiu_orig += 1; continue
    s = os.stat(o)
    if c != f'{s.st_size} {int(s.st_mtime)}': velhos += 1; ex.append(rel); continue
    iguais += 1
print(f'carimbos: total {len(car)}, atuais {iguais}, VELHOS {velhos}, original apagado {sumiu_orig}')
for r in ex[:20]: print('velho na cópia:', r)
sys.exit(1 if velhos else 0)
