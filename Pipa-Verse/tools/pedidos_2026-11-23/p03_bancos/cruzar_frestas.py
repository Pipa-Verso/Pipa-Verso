"""P03 (24/11/2026): cruza triângulos do "Preenchimento_frestas" com as malhas de VERDADE das cenas de setor (sem Unity).
Alvos:
  A) os 62 triângulos de material de banco tirados longe (> 2,5 m) de qualquer banco/poste com colisor no núcleo (cópia de antes);
  B) os triângulos altos (> 0,3 m de desnível) da submalha 21 (Pavilhao_laje) da malha atual.
Para cada alvo: abre a cena Perto da célula (e as 8 vizinhas), monta no mundo cada MeshFilter (posição/giro/escala pelos pais; malha
.asset lida do disco), amostra a superfície das malhas num raio de 3 m e mede a distância de 7 pontos do triângulo alvo à superfície
mais próxima. COBERTO = todos os pontos a ≤ 2 cm de outra malha (o alvo está colado numa face real: escondido/redundante);
PERTO = ≤ 10 cm; FANTASMA = algum ponto a > 10 cm de qualquer malha (pedaço solto no ar). Diz também qual objeto está mais perto.
Saída: cruzar_frestas.tsv + resumo."""
import os, re, sys, math, collections, json
import numpy as np
from scipy.spatial import cKDTree
AQ = os.path.dirname(os.path.abspath(__file__)); sys.path.insert(0, AQ)
from malha_io import ler
from pares_disco import Cena
R = 'D:/Pipa Verse/Pipa-Verse/'; U = R + 'PipaVerse-Unity63/'
SET = U + 'Assets/PipaVerse/Gerado/Cidade/Setores/'

# guid -> caminho (só .asset)
idx = {}
for raiz, _, fs in os.walk(U + 'Assets'):
    for f in fs:
        if f.endswith('.asset.meta'):
            p = os.path.join(raiz, f)
            try:
                m = re.search(r'^guid: ([0-9a-f]{32})', open(p, encoding='utf-8', errors='replace').read(300), re.M)
                if m: idx[m.group(1)] = p[:-5].replace(os.sep, '/')
            except Exception: pass
print('assets de malha indexados:', len(idx), flush=True)

cache_malha = {}
def malha(guid, fid):
    k = (guid, fid)
    if k in cache_malha: return cache_malha[k]
    p = idx.get(guid); res = None
    if p:
        try:
            ms = ler(p)
            res = next((m for m in ms if m.get('fileid') == fid), ms[0] if len(ms) == 1 else None)
        except Exception: res = None
    cache_malha[k] = res; return res

def qrot(q, P):
    x, y, z, w = q; v = np.asarray(P)
    t = 2 * np.cross(np.array([x, y, z]), v)
    return v + w * t + np.cross(np.array([x, y, z]), t)

cache_cena = {}
def objetos_da_celula(cx, cz):
    """Lista (nome, caminho_malha, V_mundo (n,3), T (m,3)) das malhas visuais das cenas Perto da célula e vizinhas (sem o próprio preenchimento)."""
    out = []
    for dx in (-1, 0, 1):
        for dz in (-1, 0, 1):
            nome = f'Perto_{cx + dx}_{cz + dz}'
            if nome in cache_cena: out += cache_cena[nome]; continue
            arq = SET + nome + '.unity'; lst = []
            if os.path.exists(arq):
                c = Cena(arq)
                for fid, (cl, d) in c.by.items():
                    if cl != '33': continue
                    g = re.search(r'm_GameObject: \{fileID: (-?\d+)', d); mm = re.search(r'm_Mesh: \{fileID: (-?\d+), guid: ([0-9a-f]{32})', d)
                    if not g or not mm: continue
                    go = g.group(1); nm = c.nome.get(go, '?')
                    if nm.startswith('Preenchimento_frestas') or go not in c.go_tr: continue
                    m = malha(mm.group(2), mm.group(1))
                    if not m or not m['pos']: continue
                    pos, rot, esc = c.mundo(c.go_tr[go])
                    V = np.array(m['pos']) * np.array(esc); V = qrot(rot, V) + np.array(pos)
                    T = np.array([t for s in m['subs'] for t in np.array(s, dtype=int).reshape(-1, 3)]) if m['subs'] else np.zeros((0, 3), int)
                    lst.append((nm, idx.get(mm.group(2), '?'), V, T))
            cache_cena[nome] = lst; out += lst
    return out

def amostras(V, T, dens=400.0, rng=np.random.default_rng(3)):
    if len(T) == 0: return np.zeros((0, 3))
    a, b, c = V[T[:, 0]], V[T[:, 1]], V[T[:, 2]]
    ar = 0.5 * np.linalg.norm(np.cross(b - a, c - a), axis=1)
    n = np.clip((ar * dens).astype(int) + 3, 3, 4000)
    pts = []
    for i in range(len(T)):
        r1 = np.sqrt(rng.random(n[i])); r2 = rng.random(n[i])
        pts.append((1 - r1)[:, None] * a[i] + (r1 * (1 - r2))[:, None] * b[i] + (r1 * r2)[:, None] * c[i])
    return np.vstack(pts + [a, b, c])

def pontos_tri(a, b, c):
    return np.array([a, b, c, (a + b + c) / 3, (a + b) / 2, (b + c) / 2, (a + c) / 2])

def main():
    A = R + 'tools/pedidos_2026-11-23/p03_bancos/antes/frestas_2026-11-24/Preenchimento_frestas_t18.asset'
    src_antes = ler(A)[0]; Pa = np.array(src_antes['pos'])
    src_hoje = ler(U + 'Assets/PipaVerse/Environment/Shops/Shared/MalhasCortadas/Preenchimento_frestas_t18.asset')[0]; Ph = np.array(src_hoje['pos'])
    # bancos/postes do núcleo (pares_disco.tsv) para separar "perto" × "longe"
    import csv
    B = np.array([[float(v) for v in r['objeto_pos'].strip('()').split(';')][::2] for r in csv.DictReader(open(AQ + '/pares_disco.tsv', encoding='utf-8'), delimiter='\t')])
    alvos = []
    for si, nm in ((15, 'Madeira_clara'), (31, 'Madeira_clara.001'), (29, 'Metal_preto.001')):
        T = np.array(src_antes['subs'][si], dtype=int).reshape(-1, 3)
        for k, t in enumerate(T):
            a, b, c = Pa[t[0]], Pa[t[1]], Pa[t[2]]; ce = (a + b + c) / 3
            d = np.sqrt(((B - ce[[0, 2]]) ** 2).sum(1)).min()
            alvos.append(('A_banco_' + nm, si, k, a, b, c, d))
    T = np.array(src_hoje['subs'][21], dtype=int).reshape(-1, 3)
    for k, t in enumerate(T):
        a, b, c = Ph[t[0]], Ph[t[1]], Ph[t[2]]
        if max(a[1], b[1], c[1]) - min(a[1], b[1], c[1]) > 0.3: alvos.append(('B_Pavilhao_laje', 21, k, a, b, c, -1))
    print('alvos:', len(alvos), collections.Counter(x[0] for x in alvos), flush=True)
    linhas = ['grupo\tsub\ttri\tdist_banco_m\tcelula\tcentro\tdist_max_cm\tdist_media_cm\tobjeto_mais_perto\tmalha\tveredito']
    cont = collections.Counter()
    por_cel = collections.defaultdict(list)
    for x in alvos:
        ce = (x[3] + x[4] + x[5]) / 3; por_cel[(int(ce[0] // 50), int(ce[2] // 50))].append(x)
    for (cx, cz), lst in sorted(por_cel.items()):
        objs = objetos_da_celula(cx, cz)
        for grupo, si, k, a, b, c, dban in lst:
            ce = (a + b + c) / 3; pts = pontos_tri(a, b, c)
            melhor = (1e9, '?', '?'); S_all = []; donos = []
            for nm, cam, V, T in objs:
                if len(T) == 0: continue
                lo = V.min(0) - 3; hi = V.max(0) + 3
                if not (np.all(ce >= lo) and np.all(ce <= hi)): continue
                tc = (V[T[:, 0]] + V[T[:, 1]] + V[T[:, 2]]) / 3
                sel = np.abs(tc - ce).max(1) < 3.5
                if not sel.any(): continue
                S = amostras(V, T[sel]); S_all.append(S); donos += [(nm, cam)] * len(S)
            if not S_all:
                dmax = dmed = float('inf'); dono = ('nenhum objeto a 3 m', '-')
            else:
                S = np.vstack(S_all); tr = cKDTree(S); d, i = tr.query(pts)
                dmax, dmed = float(d.max()), float(d.mean()); dono = donos[int(i[3])]
            ver = 'COBERTO' if dmax <= 0.02 else 'PERTO' if dmax <= 0.10 else 'FANTASMA'
            cont[(grupo, ver)] += 1
            linhas.append(f'{grupo}\t{si}\t{k}\t{dban:.2f}\t{cx}_{cz}\t({ce[0]:.2f};{ce[1]:.2f};{ce[2]:.2f})\t{dmax * 100:.1f}\t{dmed * 100:.1f}\t{dono[0]}\t{os.path.basename(dono[1])}\t{ver}')
        print('célula', cx, cz, 'ok', flush=True)
    open(AQ + '/cruzar_frestas.tsv', 'w', encoding='utf-8').write('\n'.join(linhas) + '\n')
    for k, v in sorted(cont.items()): print(k, v)

if __name__ == '__main__':
    main()
