import os as _os
AQUI = _os.path.dirname(_os.path.abspath(__file__))
DADOS = _os.path.join(AQUI, 'dados'); _os.makedirs(DADOS, exist_ok=True)
import json, collections, math, os, re
c = json.load(open(_os.path.join(DADOS, 'casas.json'), encoding='utf-8'))
mv = json.load(open(r'D:/Pipa Verse/Pipa-Verse/tools/malha/unity/malha_viaria.json', encoding='utf-8'))
# CAIXAS_REAIS: Praça e Parque medidos pelos objetos da cena (as caixas _bairros_hoje desses dois estão deslocadas)
for _k in list(mv['_bairros_hoje']):
    if _k.startswith('Pra'): mv['_bairros_hoje'][_k] = [620, 922, -50, 132]
    if _k.startswith('Parque'): mv['_bairros_hoje'][_k] = [618, 938, 244, 464]
B = {}
for k, v in mv['_bairros_hoje'].items():
    k = re.sub(r'[^\x00-\x7f]', 'ç', k); B[k] = v
NOME = {'Vila': 'Vila do Reelo', 'Laje Nova': 'Laje Nova', 'Centro': 'Centro', 'Arena': 'Arena Reelo', 'Praça do Vento': 'Praça do Vento', 'Parque Solto': 'Parque Solto'}
def zona(x, z):
    for k, (x0, x1, z0, z1) in B.items():
        if x0 <= x <= x1 and z0 <= z <= z1: return NOME[k], 'dentro'
    best = None
    for k, (x0, x1, z0, z1) in B.items():
        dx = max(x0-x, 0, x-x1); dz = max(z0-z, 0, z-z1); d = math.hypot(dx, dz)
        if best is None or d < best[0]:
            cx, cz = (x0+x1)/2, (z0+z1)/2
            a = math.degrees(math.atan2(x-cx, z-cz)) % 360
            lado = ['norte', 'nordeste', 'leste', 'sudeste', 'sul', 'sudoeste', 'oeste', 'noroeste'][int(((a+22.5) % 360)//45)]
            best = (d, k, lado)
    return 'Quadras ao ' + best[2] + ' de ' + NOME[best[1]], f'{best[0]:.0f} m da borda'
MOD = {
 'Vila_Casa1': 'Casa da Vila tipo 1 — sobrado de bairro (≈5,5 × 7,4 m), escala 0,48 do modelo baixado',
 'Vila_Casa2': 'Casa da Vila tipo 2 — sobrado estreito (≈4,5 × 6 m), escala 0,58',
 'Vila_Casa3': 'Casa da Vila tipo 3 — casa térrea/sobrado de 7,9 × 12 m, alt. 7,5 m, fachada com parede pintada',
 'Praca_Casa2_LP': 'Mansão (Casa2 da Praça, versão leve) — terreno murado 37 × 30 m com piscina e gramado',
 'Galpao': 'Galpão — 12,2 × 15,7 m', 'Mecanica': 'Oficina mecânica — 7,7 × 12 m', 'Loterica': 'Lotérica (marca fictícia) — 7,4 × 3,5 m',
 'LP_Predio1': 'Prédio residencial Predio1 — 24 × 14 m, alt. 14 m',
}
import sys; sys.path.insert(0, AQUI)
from nomes import nome_jogo
for h in c:
    h['zona'], h['zinfo'] = zona(h['x'], h['z'])
    h['rua_eixo'] = h.get('rua_eixo', h['rua'])
    nj = nome_jogo(h['x'], h['z'])
    h['rua'] = nj if nj else 'Sem nome no GPS (eixo interno ' + h['rua_eixo'] + ')'
    if h['modelo'].startswith('Favela_tipo_'): h['desc'] = 'Barraco/casa de favela tipo ' + h['modelo'][-1] + ' (alvenaria sem reboco ou rebocada, laje), cor ' + h['cor']
    else: h['desc'] = MOD.get(h['modelo'], h['modelo']) + '; parede ' + h['cor']
def card(yaw):
    a = yaw % 360
    return ['norte', 'nordeste', 'leste', 'sudeste', 'sul', 'sudoeste', 'oeste', 'noroeste'][int(((a+22.5) % 360)//45)]
base = r'D:/Pipa Verse/Pipa-Verse/design/mapa/cerebro_reelo_city/inventario'
os.makedirs(base, exist_ok=True)
Z = collections.defaultdict(list)
for h in c: Z[h['zona']].append(h)
L = ['# Inventário de TODAS as casas de Reelo City (gerado da cena do jogo)', '',
     'Fonte: `PipaVerse-Unity63/Assets/PipaVerse/Cenas/ReeloCity.unity` lida do disco em 03/12/2026 (raiz `ReeloCityBairros/CasasNovas`).',
     'Coordenadas = Unity (x = leste, z = norte, metros). Rua = nome que o jogo mostra no GPS (`Resources/Trafego/nomes_ruas.json`, faixa de trânsito mais próxima até 40 m); sem faixa por perto = eixo interno da malha viária mais próximo.',
     '"Giro" = rotação Y no Unity (a frente da casa está para a rua indicada).', '',
     f'Total: **{len(c)} casas**. Por zona:', '']
for z, hs in sorted(Z.items(), key=lambda t: -len(t[1])):
    L.append(f'- {z}: {len(hs)}')
L += ['', 'Modelos:', ''] + [f'- `{m}` ×{n}: {MOD.get(m, "casa de favela da Laje Nova (tipos A–D)")}' for m, n in collections.Counter(h['modelo'] for h in c).most_common()]
L += ['', 'Cores de parede (variantes): c1 coral/salmão, c2 amarelo-mostarda, c3 azul-claro, c4 verde-claro, c5 rosa; sem sufixo = cor original do modelo.', '']
for z, hs in sorted(Z.items(), key=lambda t: -len(t[1])):
    L += ['', f'## {z} ({len(hs)} casas)', '']
    R = collections.defaultdict(list)
    for h in hs: R[h['rua']].append(h)
    for ru, rh in sorted(R.items(), key=lambda t: -len(t[1])):
        L += ['', f'### {ru} — {len(rh)} casas', '', '| Casa (nome na cena) | Modelo e cor | Posição x, z (alt.) | Distância ao eixo | Giro |', '|---|---|---|---|---|']
        for h in sorted(rh, key=lambda h: (round(h['x']/20), h['z'])):
            L.append(f"| `{h['id']}` | {h['desc']} | {h['x']:.1f}, {h['z']:.1f} ({h['y']:.1f}) | {h['drua']} m | {h['yaw']:.0f}° |")
open(base + '/casas.md', 'w', encoding='utf-8').write('\n'.join(L))
json.dump(c, open(base + '/casas.json', 'w', encoding='utf-8'), ensure_ascii=False, indent=0)
print(len(L)); [print(z, len(h)) for z, h in sorted(Z.items(), key=lambda t: -len(t[1]))]
