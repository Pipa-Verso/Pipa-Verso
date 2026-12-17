# 16/10/2026: do plano aprovado (placas_plano.json) para o arquivo que o jogo lê (Resources/GTA4/placas_transito.json):
# cada placa ganha o modelo em Resources/Placas/<codigo> (R-19 pelo valor da via). Saída na pasta do kit (copiado à parte).
# 11/12/2026 (pedido 11/12, item 7): as posições valem as do jogo (placas fora do asfalto, corrigidas no Unity); o plano é
# refeito delas por plano_do_jogo.py — gerar de novo dá o mesmo arquivo do jogo (conferido: 270 de 270 iguais).
import json, os, collections
B = os.path.dirname(__file__)
plano = json.load(open(os.path.join(B, 'placas_plano.json'), encoding='utf-8'))['placas']
MOD = {'R-1': 'R-1', 'R-2': 'R-2', 'R-3': 'R-3', 'R-24a_dir': 'R-24a_dir', 'A-2a': 'A-2a', 'A-2b': 'A-2b', 'A-32b': 'A-32b'}
saida = []; falta = collections.Counter()
for p in plano:
    cod = p['codigo']
    m = f"R-19_{p['valor']}" if cod == 'R-19' else MOD.get(cod)
    if not m or not os.path.exists(os.path.join(B, 'fbx', m + '.fbx')): falta[cod] += 1; continue
    saida.append({'codigo': m, 'modelo': 'Placas/' + m, 'pos': p['pos'], 'yaw': p['yaw']})
os.makedirs(os.path.join(B, 'unity', 'Assets', 'PipaVerse', 'Resources', 'GTA4'), exist_ok=True)
json.dump({'placas': saida}, open(os.path.join(B, 'unity', 'Assets', 'PipaVerse', 'Resources', 'GTA4', 'placas_transito.json'), 'w', encoding='utf-8'), ensure_ascii=False, indent=0)
print(len(saida), 'placas', dict(collections.Counter(e['codigo'] for e in saida)), 'sem modelo:', dict(falta))
