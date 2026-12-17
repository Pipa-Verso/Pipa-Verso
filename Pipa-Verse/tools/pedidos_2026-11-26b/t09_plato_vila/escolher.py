# t09: escolhe as casas novas no gramado vazio da Vila e gera casas_t09.csv + novo/T09PlatoVila.cs (a partir do .tpl).
# Conta (calcular.py, nível 0, grade de 0,25 m, sufixo _chao):
#  - gramado vazio = Chao_grama_cidade a y≈-0,08 sem patamar por cima, sem rua/calçada/lote (MalhaViaria) e sem nada entre y 0,15 e 9 m
#    (casas, muros, a parede de pedra do patamar, escadas, postes, árvores, plantas por instância, NPCs/bikes/pontos de história a 4 m);
#    folga de 1,5 m de qualquer objeto e 1 m da borda do gramado (calçada).
#  - dois gramados vazios: NOROESTE (x -94,5..-41,3, z -108,5..-75) e NORDESTE (x 41,5..89,8). O NORDESTE tem o ponto de história
#    Pontos/pista_skate_vila em (72, -93) — fica de fora (reservado), só o NOROESTE recebe casas (é o do print: casas de rua à esquerda).
# Regras das casas:
#  - modelos = casas que JÁ estão no platô do campinho (patamar y=3, base 2,95 m), sem rodar nada além de 90°/180°/270° em Y;
#  - fileira A de frente para a avenida norte (porta para -z, giro 180), frente alinhada a 2,5 m da calçada;
#    fileira A2 atrás dela, porta também para -z, de frente para um beco de 3 m que se abre na rua oeste (a coluna B fica na ponta);
#    coluna B de frente para a rua lateral oeste (porta para -x, giro 270), atrás da fileira A, frente alinhada a 2,5 m da calçada;
#  - 2,5 m de grama livre na frente da porta, 1 m entre casas novas (casas da vila são coladas), retângulo da casa (+0,3 m das guarnições) inteiro no gramado com folga;
#  - base da casa = chão (grama a -0,08) - 0,05 m (as casas originais ficam 5 cm abaixo do topo do patamar: base 2,95 sobre 3,00);
#  - >= 4 m do paredão do patamar (pedido do coordenador 26/11), >= 1,5 m de qualquer objeto, >= 1 m da calçada, nada na rua;
#  - variedade: entra primeiro o modelo menos usado (e o maior entre eles); nunca o mesmo da vizinha.
import sys, os, csv, pickle, math
import numpy as np
SCR = sys.argv[1]
AQUI = os.path.dirname(os.path.abspath(__file__))
d = np.load(SCR + '/grade_chao.npz')
livre = d['livre'].copy(); livre0 = d['livre0']
X0, Z0, H = -106.0, -126.0, 0.25
# 26/11 (coordenador): >= 4 m do paredão (paredes da malha Vila_Patamares_pedra), além da folga de 1,5 m de qualquer objeto
FOLGA_PAREDAO = 4.0
from scipy import ndimage
_nomes = pickle.load(open(SCR + '/ocup_nome_chao.pkl', 'rb'))
_ip = [i for i, n in enumerate(_nomes) if n.startswith('parede do patamar')]
_parede = np.isin(d['ocup'], _ip)
dist_paredao = ndimage.distance_transform_edt(~_parede) * H
livre &= dist_paredao >= FOLGA_PAREDAO
print('células de paredão:', int(_parede.sum()))
NX, NZ = livre.shape
casas = pickle.load(open(SCR + '/casas.pkl', 'rb'))
MARG, FRENTE, ENTRE, BECO = 0.3, 2.5, 1.0, 3.0
CHAO = -0.08
BASE = CHAO - 0.05
ZONA = (-94.5, -41.25, -108.5, -75.0)   # gramado noroeste (livre com folga)

modelos = []
for g, c in casas.items():
    if 'lo' not in c: continue
    lo, hi = c['lo'], c['hi']; w, dz = hi[0] - lo[0], hi[2] - lo[2]
    if abs(lo[1] - 2.95) > 0.1 or w > 13 or dz > 9: continue   # só as do platô, de 5 a 13 m de frente (como as vizinhas; sem as em L de 14,6 m)
    modelos.append(dict(g=g, w=w + 2 * MARG, d=dz + 2 * MARG, cx=(lo[0] + hi[0]) / 2, cz=(lo[2] + hi[2]) / 2, y0=lo[1]))
modelos.sort(key=lambda m: -m['w'])
print('modelos do platô:', ' '.join('G%d(%.1fx%.1f)' % (m['g'], m['w'], m['d']) for m in modelos))

def idx(x, z): return int(math.floor((x - X0) / H + 1e-6)), int(math.floor((z - Z0) / H + 1e-6))
def todo(x0, x1, z0, z1, mask):
    i0, k0 = idx(x0, z0); i1, k1 = idx(x1 - 1e-4, z1 - 1e-4)
    if i0 < 0 or k0 < 0 or i1 >= NX or k1 >= NZ: return False
    return bool(mask[i0:i1 + 1, k0:k1 + 1].all())
def bloquear(x0, x1, z0, z1):
    i0, k0 = idx(x0, z0); i1, k1 = idx(x1 - 1e-4, z1 - 1e-4)
    livre[max(i0, 0):min(i1, NX - 1) + 1, max(k0, 0):min(k1, NZ - 1) + 1] = False

escolhidas = []
fundo = [-1e9]
uso = {}
def pegada(m, giro, a, frente):
    """Retângulo (x0,x1,z0,z1) da casa e faixa da frente. giro 180: frente em z=frente (porta -z), a = x inicial.
    giro 270: frente em x=frente (porta -x), a = z inicial."""
    if giro == 180:
        r = (a, a + m['w'], frente, frente + m['d']); f = (a, a + m['w'], frente - FRENTE, frente)
    else:
        r = (frente, frente + m['d'], a, a + m['w']); f = (frente - FRENTE, frente, a, a + m['w'])
    return r, f

def fila(giro, frente, a0, a1):
    a = a0; ant = None
    while a < a1:
        pos = False
        for m in sorted(modelos, key=lambda m: (uso.get(m['g'], 0), -m['w'])):   # o modelo menos usado primeiro, depois o maior
            if m['g'] == ant: continue
            r, f = pegada(m, giro, a, frente)
            if (r[1] if giro == 180 else r[3]) > a1: continue
            if not todo(*r, livre) or not todo(*f, livre0): continue
            escolhidas.append(dict(m=m, giro=giro, r=r)); uso[m['g']] = uso.get(m['g'], 0) + 1
            bloquear(r[0] - ENTRE, r[1] + ENTRE, r[2] - ENTRE, r[3] + ENTRE); bloquear(*f)
            fundo[0] = max(fundo[0], r[3])
            a = (r[1] if giro == 180 else r[3]) + ENTRE; ant = m['g']; pos = True
            break
        if not pos: a += H

x0z, x1z, z0z, z1z = ZONA
# fileira A: frente para a avenida norte
fila(180, z0z + FRENTE, x0z, x1z)
# fileira A2: atrás da A, de frente para um beco de 3 m (aberto para a rua oeste), porta também para -z
fila(180, fundo[0] + BECO, x0z + FRENTE + 7.0, x1z)
# coluna B: frente para a rua oeste, no que sobrar atrás da fileira A
fila(270, x0z + FRENTE, z0z, z1z)

linhas = []
for i, e in enumerate(escolhidas, 1):
    m = e['m']; r = e['r']
    x = (r[0] + r[1]) / 2; z = (r[2] + r[3]) / 2
    kx, kz = math.floor(x / 50), math.floor(z / 50)
    linhas.append(dict(id=i, casa_modelo=m['g'], x=round(x, 3), y=round(BASE, 3), z=round(z, 3), giro=e['giro'],
                       porta={180: '-z (avenida norte)', 270: '-x (rua oeste)'}[e['giro']],
                       x_min=round(r[0] + MARG, 3), x_max=round(r[1] - MARG, 3), z_min=round(r[2] + MARG, 3), z_max=round(r[3] - MARG, 3),
                       origem_cx=round(m['cx'], 3), origem_cz=round(m['cz'], 3), origem_y=round(m['y0'], 3),
                       celula_setor_50m='%d_%d' % (kx, kz), cena_perto_apos_regerar='Perto_%d_%d' % (kx, kz),
                       cena_fonte='Assets/PipaVerse/Cenas/ReeloCity.unity', objeto='ReeloCityBairros/Bairro_Vila/Vila_Casas_T09/Casa_T09_%d_G%d' % (i, m['g'])))
ocup = d['ocup']; outro = d['outro']; grama = d['grama']
dist_obj = ndimage.distance_transform_edt(ocup == 0) * H
dist_rua = ndimage.distance_transform_edt(~outro) * H   # outro = rua/calçada/lote da MalhaViaria e chão que não é grama
def minimo(dm, l):
    i0, k0 = idx(l['x_min'], l['z_min']); i1, k1 = idx(l['x_max'] - 1e-4, l['z_max'] - 1e-4)
    return float(dm[i0:i1 + 1, k0:k1 + 1].min())
for l in linhas:
    l['folga_objeto_m'] = round(minimo(dist_obj, l), 2); l['folga_paredao_m'] = round(minimo(dist_paredao, l), 2); l['folga_calcada_rua_m'] = round(minimo(dist_rua, l), 2)
    print(l['id'], 'G%d' % l['casa_modelo'], l['x'], l['z'], l['giro'], l['x_min'], l['x_max'], l['z_min'], l['z_max'],
          'folga objeto', l['folga_objeto_m'], 'paredão', l['folga_paredao_m'], 'calçada/rua', l['folga_calcada_rua_m'])
with open(os.path.join(AQUI, 'casas_t09.csv'), 'w', encoding='utf-8', newline='') as f:
    w = csv.DictWriter(f, fieldnames=list(linhas[0].keys()), delimiter=';'); w.writeheader(); w.writerows(linhas)
area = sum((l['x_max'] - l['x_min']) * (l['z_max'] - l['z_min']) for l in linhas)
print(len(linhas), 'casas, %.0f m2 de pegada' % area)

dados = '        static readonly Casa[] CASAS = {\n'
for l in linhas:
    dados += ('            new Casa { i = %d, g = %d, cx0 = %.3ff, cz0 = %.3ff, y0 = %.3ff, x = %.3ff, y = %.3ff, z = %.3ff, giro = %.1ff, xmin = %.3ff, xmax = %.3ff, zmin = %.3ff, zmax = %.3ff },\n'
              % (l['id'], l['casa_modelo'], l['origem_cx'], l['origem_cz'], l['origem_y'], l['x'], l['y'], l['z'], l['giro'], l['x_min'], l['x_max'], l['z_min'], l['z_max']))
dados += '        };\n'
tpl = open(os.path.join(AQUI, 'T09PlatoVila.cs.tpl'), encoding='utf-8').read()
os.makedirs(os.path.join(AQUI, 'novo'), exist_ok=True)
open(os.path.join(AQUI, 'novo', 'T09PlatoVila.cs'), 'w', encoding='utf-8').write(tpl.replace('//DADOS\n', dados))
