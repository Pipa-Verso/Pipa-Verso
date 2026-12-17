# t09 (26/11/2026): gramados vazios do platô do campinho (patamar y=3 da Vila) e posições das casas novas.
# Tudo lido do disco (cena-fonte, malhas .asset, plantas por instância). Grade de 0,25 m.
#   topo   = altura do topo do patamar (malha Vila_Patamares_pedra, faces para cima)
#   grama  = grama_obj12 (Vila_Mapa_ChaoIrregular) a ~3 m
#   outro  = asfalto/calçada/terra/piso a ~3 m (rua, calçada, caminho, campinho)
#   ocup   = qualquer outro triângulo entre y 3,15 e 12 (casas, muros, escadas, postes, árvores, campinho, a parede do patamar 6)
#            + plantas por instância + NPCs/bikes/skates parados (instâncias de prefab) + pontos de história
# livre = topo 3 & grama & !outro & !ocup; depois afastado (folga) de tudo.
import sys, os, re, pickle, math, csv
import numpy as np
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from arvore import Arvore
import malhas

SCR = sys.argv[1]
AQUI = os.path.dirname(os.path.abspath(__file__))
X0, X1, Z0, Z1, H = -92.0, 92.0, -22.0, 52.0, 0.25
NIVEL = 3.0
INV, SUF = 'inventario.pkl', ''
if len(sys.argv) > 2:   # calcular.py <scr> <nivel> <x0,x1,z0,z1> <inventario.pkl> <sufixo>
    NIVEL = float(sys.argv[2]); X0, X1, Z0, Z1 = (float(v) for v in sys.argv[3].split(',')); INV = sys.argv[4]; SUF = sys.argv[5]
NX, NZ = int((X1 - X0) / H), int((Z1 - Z0) / H)
Y_OB0, Y_OB1 = NIVEL + 0.15, NIVEL + 9.0
FOLGA_OBJ = 1.5      # m entre a casa nova e qualquer coisa (casa, muro, escada, poste...)
FOLGA_BORDA = 1.0    # m da borda do gramado (calçada, caminho, beira do patamar)
FOLGA_NPC = 4.0      # m dos NPCs/bikes/skates parados e pontos de história

a = Arvore(SCR + '/fonte.pkl')
G = pickle.load(open(SCR + '/guids.pkl', 'rb'))
inv = pickle.load(open(SCR + '/' + INV, 'rb'))
plantas = pickle.load(open(SCR + '/plantas.pkl', 'rb'))

def cel(x, z):
    return int(math.floor((x - X0) / H)), int(math.floor((z - Z0) / H))

topo = np.full((NX, NZ), -99.0)
grama = np.zeros((NX, NZ), bool)
outro = np.zeros((NX, NZ), bool)
ocup = np.zeros((NX, NZ), np.int32)    # índice+1 do item que ocupa (para relatório)
ocup_nome = ['']

def tri_celulas(p):
    """Células (ix, iz) cobertas pela projeção XZ do triângulo p (3x3), incluindo as arestas (paredes verticais)."""
    xs, zs = p[:, 0], p[:, 2]
    i0, k0 = cel(xs.min(), zs.min()); i1, k1 = cel(xs.max(), zs.max())
    i0, k0 = max(i0, 0), max(k0, 0); i1, k1 = min(i1, NX - 1), min(k1, NZ - 1)
    if i0 > i1 or k0 > k1: return None
    out = set()
    # arestas
    for u, v in ((0, 1), (1, 2), (2, 0)):
        L = math.hypot(xs[v] - xs[u], zs[v] - zs[u]); n = max(1, int(L / (H * 0.5)))
        for s in range(n + 1):
            t = s / n; x = xs[u] + (xs[v] - xs[u]) * t; z = zs[u] + (zs[v] - zs[u]) * t
            i, k = cel(x, z)
            if 0 <= i < NX and 0 <= k < NZ: out.add((i, k))
    # interior (centro da célula dentro do triângulo)
    ax, az, bx, bz, cx, cz = xs[0], zs[0], xs[1], zs[1], xs[2], zs[2]
    d = (bz - cz) * (ax - cx) + (cx - bx) * (az - cz)
    if abs(d) > 1e-9:
        I = np.arange(i0, i1 + 1); K = np.arange(k0, k1 + 1)
        gx, gz = np.meshgrid(X0 + (I + 0.5) * H, Z0 + (K + 0.5) * H, indexing='ij')
        l1 = ((bz - cz) * (gx - cx) + (cx - bx) * (gz - cz)) / d
        l2 = ((cz - az) * (gx - cx) + (ax - cx) * (gz - cz)) / d
        dentro = (l1 >= 0) & (l2 >= 0) & (1 - l1 - l2 >= 0)
        for i, k in zip(*np.nonzero(dentro)): out.add((I[i], K[k]))
    return out

CHAO = re.compile(r'(asfalto|calcada|terra|piso|chao|Calcada|Asfalto|Chao|Piso|Quadras_novas|Rua_|Faixa)', re.I)
# lê as malhas por arquivo
porArq = {}
for it in inv['itens']: porArq.setdefault(it['path'], set()).add(it['fid'])
mal = {}
for arq, fids in porArq.items():
    try:
        for fid, m in malhas.ler(arq, fids).items(): mal[(arq, fid)] = m
    except Exception as e:
        print('não li', arq, e)

nomes_ob = {}
for it in inv['itens']:
    m = mal.get((it['path'], it['fid']))
    if m is None or len(m['v']) == 0: continue
    M = it['M']; w = (M[:3, :3] @ m['v'].T).T + M[:3, 3]
    T = np.vstack(m['subs']) if m['subs'] else np.zeros((0, 3), int)
    cam = it['cam']; folha = cam.split('/')[-1]
    eh_patamar = 'Vila_Patamares_pedra' in cam
    if folha == 'Casa_G131_Pedras': continue   # malha corrompida (719 de 766 triângulos com 15 m+, vértices de -55 a 55): relatado, não é obstáculo real
    eh_grama = 'grama_obj12' in folha or folha == 'Chao_grama_cidade'
    eh_chao = (not eh_patamar) and (not eh_grama) and ('Vila_Mapa_ChaoIrregular' in cam or 'MalhaViaria' in cam or CHAO.search(folha) is not None)
    P = w[T]                                     # (n,3,3)
    ymin, ymax = P[:, :, 1].min(1), P[:, :, 1].max(1)
    xs, zs = P[:, :, 0], P[:, :, 2]
    perto = (xs.max(1) >= X0) & (xs.min(1) <= X1) & (zs.max(1) >= Z0) & (zs.min(1) <= Z1)
    if eh_patamar:
        n = np.cross(P[:, 1] - P[:, 0], P[:, 2] - P[:, 0]); up = n[:, 1] / np.maximum(np.linalg.norm(n, axis=1), 1e-12) > 0.9
        for j in np.nonzero(perto & up)[0]:
            c = tri_celulas(P[j])
            if c:
                y = P[j, :, 1].mean()
                for i, k in c:
                    if y > topo[i, k]: topo[i, k] = y
        sel = perto & ~up & (ymax > Y_OB0) & (ymin < Y_OB1)     # paredes do patamar acima do nível 3
        idx = len(ocup_nome); ocup_nome.append('parede do patamar (Vila_Patamares_pedra)')
        for j in np.nonzero(sel)[0]:
            c = tri_celulas(P[j])
            if c:
                for i, k in c: ocup[i, k] = idx
        continue
    if eh_grama or eh_chao:
        sel = perto & (np.abs(P[:, :, 1].mean(1) - NIVEL) < 0.5)
        for j in np.nonzero(sel)[0]:
            c = tri_celulas(P[j])
            if c:
                for i, k in c:
                    if eh_grama: grama[i, k] = True
                    else: outro[i, k] = True
        if eh_chao:
            # chão que sobe acima do gramado (meio-fio alto, rampa) conta como ocupado
            sel = perto & (ymin > Y_OB0) & (ymin < Y_OB1)
            if sel.any():
                idx = len(ocup_nome); ocup_nome.append(cam)
                for j in np.nonzero(sel)[0]:
                    c = tri_celulas(P[j])
                    if c:
                        for i, k in c: ocup[i, k] = idx
        continue
    sel = perto & (ymax > Y_OB0) & (ymin < Y_OB1)
    if not sel.any(): continue
    idx = len(ocup_nome); ocup_nome.append(cam)
    for j in np.nonzero(sel)[0]:
        c = tri_celulas(P[j])
        if c:
            for i, k in c: ocup[i, k] = idx

def disco(x, z, r, nome):
    idx = len(ocup_nome); ocup_nome.append(nome)
    i0, k0 = cel(x - r, z - r); i1, k1 = cel(x + r, z + r)
    for i in range(max(i0, 0), min(i1, NX - 1) + 1):
        for k in range(max(k0, 0), min(k1, NZ - 1) + 1):
            cx, cz = X0 + (i + 0.5) * H, Z0 + (k + 0.5) * H
            if (cx - x) ** 2 + (cz - z) ** 2 <= r * r: ocup[i, k] = idx

# objetos de .glb/.fbx (sem malha legível): disco de 2 m na posição, se estiverem no nível 3
for f in inv['fbx']:
    p = f['pos']
    if NIVEL - 0.5 < p[1] < Y_OB1: disco(p[0], p[2], 2.0, f['cam'])
for p in inv['pis']:
    pos = p['pos']
    if NIVEL - 0.5 < pos[1] < Y_OB1: disco(pos[0], pos[2], FOLGA_NPC, 'prefab ' + os.path.basename(p['src'] or '?') + ' ' + p['pai'])
for nome, pos, tam in plantas:
    if NIVEL - 0.5 < pos[1] < Y_OB1: disco(pos[0], pos[2], max(1.0, tam), 'planta ' + nome)
# transforms vazios de história/pontos (Pontos/*, Cap*/*, marcadores) no nível 3
for tid, t in a.trs.items():
    if t['stripped']: continue
    cam = a.caminho(tid)
    if not (cam.startswith('Pontos/') or '/Cap' in cam or cam.startswith('Cap') or 'Ponto' in cam.split('/')[-1] or 'Spawn' in cam): continue
    p = a.mundo(tid)[:3, 3]
    if X0 < p[0] < X1 and Z0 < p[2] < Z1 and NIVEL - 0.5 < p[1] < NIVEL + 2.5: disco(p[0], p[2], FOLGA_NPC, 'ponto ' + cam)

nivel3 = (np.abs(topo - NIVEL) < 0.2) if NIVEL > 0.5 else (topo < 0.5)
livre0 = nivel3 & grama & ~outro & (ocup == 0)

# folga: distância (em células) até o que não é livre
from scipy import ndimage
dist_obj = ndimage.distance_transform_edt(ocup == 0) * H
dist_borda = ndimage.distance_transform_edt(nivel3 & grama & ~outro) * H
livre = livre0 & (dist_obj >= FOLGA_OBJ) & (dist_borda >= FOLGA_BORDA)
np.savez_compressed(SCR + '/grade' + SUF + '.npz', topo=topo, grama=grama, outro=outro, ocup=ocup, livre0=livre0, livre=livre)
pickle.dump(ocup_nome, open(SCR + '/ocup_nome' + SUF + '.pkl', 'wb'))
print('nível', NIVEL, 'células do nível:', nivel3.sum() * H * H, 'm2; grama no nível 3:', (nivel3 & grama).sum() * H * H,
      'm2; grama vazia:', livre0.sum() * H * H, 'm2; vazia com folga:', livre.sum() * H * H, 'm2')
