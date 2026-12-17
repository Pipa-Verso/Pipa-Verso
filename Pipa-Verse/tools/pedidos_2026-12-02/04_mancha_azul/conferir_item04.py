"""Item 04 (02/12/2026) — conferência contra regressão da "calçada azul". Só leitura (texto). REPROVA se:
 1. a cena fonte voltar a usar as malhas viradas do Parque (Bairro_Parque_Piso_quarteiroes / Bairro_Parque_Calcada_interna);
 2. as calçadas boas do Parque (Calcada_beirarua, Calcada_anel_rua) sumirem da cena ou tiverem face de cima virada para baixo;
 3. alguma calçada do Centro tiver triângulo no slot do Rua_Calcada_Centro (o azul do T06b, que voltou com o 7b);
 4. os geradores voltarem a: criar Piso_quarteiroes/Calcada_interna (gerar_parque.py), listá-los (i07b gerar_b.py), pôr o topo/parede
    no slot azul (gerar_b.py), mandar Rua_Calcada_Centro para a submalha 2 (gerar_c.py), ou fazer faixa sem orientar o tampo para cima
    (gerar_parque.py Malha.faixa, arena_lib.py bm_faixa);
 5. [--derivados, depois da regeração] núcleo/setores ainda com pedaços das malhas viradas, ou algum piso EM USO virado para baixo.
Uso: python conferir_item04.py [--derivados]"""
import os, re, sys, glob
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from leitor import ler
import numpy as np
R = 'D:/Pipa Verse/Pipa-Verse/'; U = R + 'PipaVerse-Unity63/Assets/PipaVerse/'
VIRADAS = {'c696bd7f9e951024aaf3e0099182faca': 'Piso_quarteiroes', '39cc6ecc278c201428da16db41951119': 'Calcada_interna'}
AZUL = '77d321d7ff00ad4468ced77e2c5bc7ea'
falhas = []
cena = open(U + 'Cenas/ReeloCity.unity', encoding='utf-8', errors='replace').read()
for g, n in VIRADAS.items():
    if g in cena: falhas.append('cena fonte usa de novo a malha virada Bairro_Parque_%s' % n)
def virado(arq):
    P, N, C, T = ler(arq); t = T[0]; a, b, c = P[t[:, 0]], P[t[:, 1]], P[t[:, 2]]; g = np.cross(b - a, c - a); L = np.linalg.norm(g, axis=1)
    h = np.abs(g[:, 1]) > 0.9 * L; return (L[h & (g[:, 1] < 0)] / 2).sum()
for n in ('Calcada_beirarua', 'Calcada_anel_rua'):
    arq = U + 'Cenario/ReeloCity/Recortes/Bairro_Parque_%s.asset' % n
    if not os.path.exists(arq): falhas.append('falta a malha ' + arq); continue
    g = re.search(r'guid: (\w+)', open(arq + '.meta', encoding='utf-8').read()).group(1)
    if g not in cena: falhas.append('a cena não usa mais a calçada boa do Parque ' + n)
    v = virado(arq)
    o7b = os.path.join(os.path.dirname(os.path.abspath(__file__)), 'antes', 'Bairro_Parque_%s.asset' % {'Calcada_beirarua': 'Piso_quarteiroes', 'Calcada_anel_rua': 'Calcada_interna'}[n])
    if os.path.exists(o7b):   # recorte do piso do 7b: buffer de vértices tem de ser o MESMO (nenhum vértice novo)
        vb = lambda p: re.search(r'_typelessdata: ([0-9a-f]*)', open(p, encoding='utf-8').read()).group(1)
        if vb(arq) != vb(o7b): falhas.append('%s: vértices diferentes do piso do 7b (não é mais recorte do chão que já existia)' % n)
    if ('m_Name: Calcadas_Parque_%s' % n.split('_', 1)[1]) not in cena: falhas.append('objeto Calcadas_Parque_%s sumiu ou perdeu o prefixo (CorrecaoCalcadas não põe a saia)' % n.split('_', 1)[1])
    if v > 0.01: falhas.append('%s tem %.1f m2 de topo virado para baixo' % (n, v))
va = virado(U + 'Cenario/ReeloCity/Recortes/Bairro_Arena_Rua_asfalto.asset')
if va > 0.01: falhas.append('Bairro_Arena_Rua_asfalto voltou a ter %.1f m2 virados para baixo' % va)
# 3. Centro: triângulos no slot do azul (lista dos renderers da cena com esse material e a submalha correspondente)
REC = U + 'Cenario/ReeloCity/Recortes/Bairro_Centro_Calcada_quadra_%d.asset'
centro = [REC % n for n in range(1, 28) if os.path.exists(REC % n)] + [U + 'Environment/Shops/Shared/MalhasCortadas/Calcada_quadra_15_t18.asset']
ORIG = os.path.join(os.path.dirname(os.path.abspath(__file__)), 'antes', 'centro_original_git')
for arq in centro:
    d = open(arq, encoding='utf-8').read(); subs = [int(b) for a, b in re.findall(r'firstByte: (\d+)\s+indexCount: (\d+)', d)]
    if subs and subs[0] > 0: falhas.append('%s: %d triângulos no slot do Rua_Calcada_Centro (azul do T06b)' % (os.path.basename(arq), subs[0] // 3))
    o = os.path.join(ORIG, os.path.basename(arq))
    if os.path.exists(o):   # triângulo azul APAGADO, nunca trocado de material: as outras submalhas têm que ter o MESMO nº de antes
        so = [int(b) for a, b in re.findall(r'firstByte: (\d+)\s+indexCount: (\d+)', open(o, encoding='utf-8').read())]
        if subs[1:] != so[1:]: falhas.append('%s: outras submalhas mudaram (%s -> %s) — azul trocado de material em vez de apagado' % (os.path.basename(arq), so[1:], subs[1:]))
# 4. geradores
gp = open(R + 'tools/parque/gerar_parque.py', encoding='utf-8').read()
for n in ('"Calcada_interna"', '"Piso_quarteiroes"'):
    if re.search(r'm\.objeto\(%s' % re.escape(n), gp): falhas.append('gerar_parque.py voltou a criar ' + n)
if 'if (p1 - p0).cross(p2 - p0).z < 0: q = q[::-1]' not in gp: falhas.append('gerar_parque.py: Malha.faixa sem orientar o tampo para cima')
al = open(R + 'tools/arena/arena_lib.py', encoding='utf-8').read()
if 'if f.normal.z < 0: f.normal_flip()' not in al.split('def bm_faixa(')[1].split('def ')[0]: falhas.append('arena_lib.py: bm_faixa sem orientar o tampo')
gb = open(R + 'tools/pedidos_2026-11-29/i07b_calcadas/gerar_b.py', encoding='utf-8').read()
for n in ('"Bairro_Parque/Calcada_interna"', '"Bairro_Parque/Piso_quarteiroes"'):
    if n in gb: falhas.append('gerar_b.py voltou a listar ' + n)
if 'AZUL_T06B' not in gb: falhas.append('gerar_b.py voltou a poder pôr o topo no slot do Rua_Calcada_Centro')
gc = open(R + 'tools/pedidos_2026-11-29/i07b_calcadas/gerar_c.py', encoding='utf-8').read()
if '"Rua_Calcada_Centro": 2' in gc: falhas.append('gerar_c.py voltou a mandar Rua_Calcada_Centro para a submalha 2')
if '--derivados' in sys.argv:
    for f in [U + 'Gerado/Cidade/ReeloCity.unity'] + glob.glob(U + 'Gerado/Cidade/Setores/*.unity'):
        t = open(f, encoding='utf-8', errors='replace').read()
        if re.search(r'm_Name: (Piso_quarteiroes|Calcada_interna)_c_', t) and 'Bairro_Parque' in t: falhas.append('%s ainda tem pedaço da malha virada do Parque' % os.path.basename(f))
    print('(para pisos virados em uso: rode normais_celula.py + invertidos_usados.py — esperado só Pedras_lago_v3 e 10_Mobiliario, que são sólidos)')
print('REPROVADO:\n  ' + '\n  '.join(falhas) if falhas else 'OK — sem faixa azul: Parque sem as malhas viradas e com as calçadas boas, Centro sem o azul do T06b, geradores corrigidos')
sys.exit(1 if falhas else 0)
