"""Item 04 (02/12): as escadas de agarrar dos prédios do Parque (Resources/escadas_mao.json) descem junto com os prédios (−0,10):
topo −0,10 e chao −0,10, só nas entradas 'Predio_NNN' dentro do quarteirão do Parque (x 570..990, z 195..515). Edição textual
número a número (o resto do arquivo fica byte a byte igual). Modos: --conferir | --aplicar (trava travas/escadas_mao.json do item 04)."""
import sys, re, json, os, shutil
ARQ = r'D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63/Assets/PipaVerse/Resources/escadas_mao.json'
t = open(ARQ, encoding='utf-8').read(); n = 0
def troca(m):
    global n
    o = json.loads(m.group(0))
    if not (re.match(r'Predio_\d+$', o.get('predio', '')) and 570 < o['px'] < 990 and 195 < o['pz'] < 515): return m.group(0)
    s = m.group(0); n += 1
    s = re.sub(r'"topo":(-?[\d.]+)', lambda q: '"topo":%s' % repr(round(float(q.group(1)) - 0.10, 4)), s, count=1)
    s = re.sub(r'"chao":(-?[\d.]+)', lambda q: '"chao":%s' % repr(round(float(q.group(1)) - 0.10, 4)), s, count=1)
    return s
novo = re.sub(r'\{"id":[^{}]*?(?:\[[^\]]*\][^{}]*?)*\}', troca, t)
json.loads(novo)
print('escadas do Parque ajustadas:', n)
if '--aplicar' in sys.argv:
    trava = r'D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-12-02/travas/escadas_mao.json/dono.txt'
    if not os.path.exists(trava) or 'item 04' not in open(trava, encoding='utf-8').read(): sys.exit('RECUSADO: sem a trava')
    shutil.copyfile(ARQ, r'D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-12-02/04_mancha_azul/antes/escadas_mao_2026-12-02.json')
    open(ARQ, 'w', encoding='utf-8', newline='').write(novo); print('APLICADO')
