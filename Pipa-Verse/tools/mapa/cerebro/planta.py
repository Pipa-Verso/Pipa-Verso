import os as _os
AQUI = _os.path.dirname(_os.path.abspath(__file__))
DADOS = _os.path.join(AQUI, 'dados'); _os.makedirs(DADOS, exist_ok=True)
import json, matplotlib, sys
sys.path.insert(0, AQUI)
from nomes import nome_eixo
matplotlib.use('Agg')
import matplotlib.pyplot as plt
from matplotlib.patches import Rectangle
mv = json.load(open(r'D:/Pipa Verse/Pipa-Verse/tools/malha/unity/malha_viaria.json', encoding='utf-8'))
# CAIXAS_REAIS: Praça e Parque medidos pelos objetos da cena (as caixas _bairros_hoje desses dois estão deslocadas)
for _k in list(mv['_bairros_hoje']):
    if _k.startswith('Pra'): mv['_bairros_hoje'][_k] = [620, 922, -50, 132]
    if _k.startswith('Parque'): mv['_bairros_hoje'][_k] = [618, 938, 244, 464]
c = json.load(open(r'D:/Pipa Verse/Pipa-Verse/design/mapa/cerebro_reelo_city/inventario/casas.json', encoding='utf-8'))
r = json.load(open(_os.path.join(DADOS, 'cena.json'), encoding='utf-8'))
fig, ax = plt.subplots(figsize=(22, 16), dpi=110)
ax.set_facecolor('#dfe8d3')
NOMES = {'Vila': 'VILA DO REELO', 'Laje Nova': 'LAJE NOVA', 'Centro': 'CENTRO', 'Arena': 'ARENA REELO', 'Praça do Vento': 'PRAÇA DO VENTO', 'Parque Solto': 'PARQUE SOLTO'}
CORB = {'Vila': '#f4a259', 'Laje Nova': '#bc4b51', 'Centro': '#5b8e7d', 'Arena': '#8cb369', 'Praça do Vento': '#f4e285', 'Parque Solto': '#7fb7be'}
import re
for k, (x0, x1, z0, z1) in mv['_bairros_hoje'].items():
    k = re.sub(r'[^\x00-\x7f]', 'ç', k)
    ax.add_patch(Rectangle((x0, z0), x1-x0, z1-z0, fc=CORB[k], alpha=.25, ec=CORB[k], lw=2))
    ax.text((x0+x1)/2, z1-8, NOMES[k], ha='center', va='top', fontsize=15, weight='bold', color='#333')
for e in mv['_eixos']:
    xs = [p[0] for p in e['pts']]; zs = [p[1] for p in e['pts']]
    lw = 4 if e['classe'] == 'avenida' else 2.2
    ax.plot(xs, zs, color='#555' if e['classe'] == 'avenida' else '#888', lw=lw, solid_capstyle='round', zorder=2)
seen = set()
for e in sorted(mv['_eixos'], key=lambda e: -len(e['pts'])):
    nj = nome_eixo(e) or e['nome']
    if nj in seen: continue
    seen.add(nj); pts = e['pts']; m = pts[len(pts)//2]
    ax.text(m[0], m[1], nj, fontsize=7.5, color='#1d3557', ha='center', va='center', zorder=5,
            bbox=dict(fc='white', ec='none', alpha=.6, pad=.5))
col = {'Vila_Casa1': '#e76f51', 'Vila_Casa2': '#f4a261', 'Vila_Casa3': '#e9c46a', 'Praca_Casa2_LP': '#2a9d8f'}
for h in c:
    ax.plot(h['x'], h['z'], 's', ms=2.6, color=col.get(h['modelo'], '#6d597a'), zorder=3)
P = {'Estatua_Digo': 'Estátua do Digo', 'Hall_da_Fama': 'Hall da Fama', 'Palco': 'Palco', 'Pista_skate': 'Pista de skate', 'PF_Shop_ReeloPipas': 'Reelo Pipas',
     'PF_loja_bikes_vila': 'Reelo Bikes (Vila)', 'PF_loja_skate_vila': 'Reelo Skate (Vila)', 'PF_loja_bikes_laje': 'Reelo Bikes (Laje)', 'PF_loja_skate_laje': 'Reelo Skate (Laje)',
     'PF_loja_bikes_centro': 'Reelo Bikes (Centro)', 'PF_loja_skate_centro': 'Reelo Skate (Centro)', 'Jogador': '★ início do jogador', 'Quadra_basquete': 'Basquete', 'Pavilhao_apoio': 'Pavilhão',
     'Portao_Principal': 'Portão do Parque', 'Predio_Loja_Materiais': 'Loja de Materiais', 'CasaNova_Praca_0521_Praca_Casa2_LP_c2': 'Mansão'}
for t in ['T1', 'T2', 'T3', 'T4', 'T5', 'T6', 'T7', 'T8', 'T9', 'T10', 'T11', 'T12']: pass
for n in r:
    nm = n['name']
    lab = P.get(nm) or (nm.split('_')[1] if nm.startswith('Torre_T') else None)
    if lab:
        ax.plot(n['pos'][0], n['pos'][2], 'o', ms=7, color='#d62828', zorder=6)
        ax.annotate(lab, (n['pos'][0], n['pos'][2]), xytext=(5, 5), textcoords='offset points', fontsize=8.5, weight='bold', color='#9d0208', zorder=7)
ax.set_aspect('equal'); ax.set_xlim(-260, 1060); ax.set_ylim(-170, 620)
ax.set_xlabel('x (leste →) em metros'); ax.set_ylabel('z (norte ↑) em metros')
ax.set_title('Reelo City — planta geral (gerada da cena do jogo, 03/12/2026). Quadradinhos = casas (laranja: Vila tipo 1/2/3; roxo: favela da Laje Nova; verde: mansões)', fontsize=12)
ax.grid(alpha=.25)
plt.tight_layout(); plt.savefig(r'D:/Pipa Verse/Pipa-Verse/design/mapa/cerebro_reelo_city/planta_reelo_city.png')
print('ok')
