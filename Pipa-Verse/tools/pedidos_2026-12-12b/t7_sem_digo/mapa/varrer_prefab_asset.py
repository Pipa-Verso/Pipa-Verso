# T7: varre .prefab/.asset de UMA pasta (recursivo) atrás dos GUIDs dos 26 .cs apagados e dos nomes Cap1_/Cap2_.
# Uso: python -I varrer_prefab_asset.py <pasta> <saida.txt>. Lê em binário, por blocos; grava "FIM" no fim.
import os, sys
pasta, saida = sys.argv[1], sys.argv[2]
aqui = os.path.dirname(os.path.abspath(__file__))
guids = {l.split()[0].encode(): l.split(None, 1)[1].strip() for l in open(os.path.join(aqui, 'guids_26.txt'), encoding='utf-8') if l.strip()}
nomes = [b'Cap1_', b'Cap2_']
n = 0; achados = []
for r, _, fs in os.walk(pasta):
    for f in fs:
        if not f.endswith(('.prefab', '.asset')): continue
        p = os.path.join(r, f); n += 1
        try: b = open(p, 'rb').read()
        except OSError as e: achados.append(f'ERRO {p}: {e}'); continue
        for g, nome in guids.items():
            if g in b: achados.append(f'GUID {nome} em {p}')
        for x in nomes:
            if x in b: achados.append(f'NOME {x.decode()} em {p}')
with open(saida, 'w', encoding='utf-8') as o:
    o.write(f'pasta {pasta}: {n} arquivos .prefab/.asset\n'); o.writelines(a + '\n' for a in achados); o.write(f'achados {len(achados)}\nFIM\n')
