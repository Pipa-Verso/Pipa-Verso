# [08/10/2026] #7 multidão: versões leves (LOD) de cada variante gravada e a textura de animação (VAT) da caminhada.
# Simplificação por agrupamento: vértices da mesma ilha (componente conexa = mesma região de textura) na mesma célula viram o
# vértice original mais perto do centro do grupo — a malha leve só usa vértices originais, então cada quadro da caminhada é só
# pegar as posições gravadas desses vértices. Saída: PipaVerse-Unity63/Assets/PipaVerse/Resources/Multidao/<ficha>_l<n>.bytes
import glob, os, json, struct, sys, numpy as np
sys.path.insert(0, os.path.dirname(__file__)); from ler import ler
AQUI = os.path.dirname(os.path.abspath(__file__))
SAIDA = os.path.join(AQUI, '..', '..', 'PipaVerse-Unity63', 'Assets', 'PipaVerse', 'Resources', 'Multidao')
os.makedirs(SAIDA, exist_ok=True)
ALVOS = {1: 3500, 2: 600}       # triângulos por nível

def ilhas(nv, tris):
    pai = np.arange(nv)
    def raiz(i):
        while pai[i] != i:
            pai[i] = pai[pai[i]]; i = pai[i]
        return i
    for a, b, c in tris:
        ra, rb, rc = raiz(a), raiz(b), raiz(c)
        pai[rb] = ra; pai[rc] = ra if rc != ra else ra
        pai[raiz(rc)] = ra
    return np.array([raiz(i) for i in range(nv)])

def agrupar(P0, ilha, subs, celula):
    q = np.floor(P0 / celula).astype(np.int64)
    chave = ((ilha.astype(np.int64) * 1000003 + q[:, 0]) * 1000003 + q[:, 1]) * 1000003 + q[:, 2]
    _, grupo = np.unique(chave, return_inverse=True)
    ng = grupo.max() + 1
    cent = np.zeros((ng, 3)); np.add.at(cent, grupo, P0); cont = np.bincount(grupo, minlength=ng)[:, None]; cent /= np.maximum(cont, 1)
    d = np.linalg.norm(P0 - cent[grupo], axis=1)
    ordem = np.lexsort((d, grupo)); rep = np.full(ng, -1); prim = np.r_[True, grupo[ordem][1:] != grupo[ordem][:-1]]
    rep[grupo[ordem][prim]] = ordem[prim]
    novos = []
    for t in subs:
        m = rep[grupo[t]]
        ok = (m[:, 0] != m[:, 1]) & (m[:, 1] != m[:, 2]) & (m[:, 0] != m[:, 2])
        m = m[ok]
        if len(m): m = np.unique(np.sort(m, axis=1) * 0 + m, axis=0)  # remove repetidos mantendo a ordem dos vértices
        novos.append(m)
    return novos

def gravar(nome, d, nivel, subsL, matidx, altura):
    usados = np.unique(np.concatenate([s.ravel() for s in subsL if len(s)]))
    K = len(usados); remap = np.full(d['nv'], -1); remap[usados] = np.arange(K)
    F = d['F']
    with open(os.path.join(SAIDA, f'{nome}_l{nivel}.bytes'), 'wb') as f:
        f.write(struct.pack('<iiffi', K, F, d['dur'], altura, len(subsL)))
        for s, mi in zip(subsL, matidx):
            idx = remap[s].ravel().astype('<i4'); f.write(struct.pack('<ii', mi, len(idx))); f.write(idx.tobytes())
        f.write(d['uv'][usados].astype('<f4').tobytes())
        f.write(d['P'][:, usados, :].astype('<f2').tobytes())
        f.write(d['N'][:, usados, :].astype('<f2').tobytes())
    return K, sum(len(s) for s in subsL)

for c in sorted(glob.glob(os.path.join(AQUI, 'dump', '*.bin'))):
    nome = os.path.basename(c)[:-4]
    d = ler(c); meta = json.load(open(c[:-4] + '.json'))
    # só a pele (SMR): objetos presos ficavam longe do corpo
    keep = [i for i, s in enumerate(meta['submalhas']) if s['fonte'] < 1000]
    subs = [d['subs'][i] for i in keep]; matidx = [meta['submalhas'][i]['sub'] for i in keep]
    usados = np.unique(np.concatenate([s.ravel() for s in subs]))
    P0 = d['P'][0]
    cx = (P0[usados, 0].min() + P0[usados, 0].max()) / 2; cz = (P0[usados, 2].min() + P0[usados, 2].max()) / 2
    d['P'][:, :, 0] -= cx; d['P'][:, :, 2] -= cz
    P0 = d['P'][0]
    altura = float(P0[usados, 1].max())
    # pele escondida pela roupa: triângulos de pele a menos de 3,5 cm da roupa em todos os quadros testados saem
    from scipy.spatial import cKDTree
    mats = [meta['submalhas'][i]['mat'] for i in keep]
    roupa = [k for k, m in enumerate(mats) if 'tecido' in m and 'RaceDefault' not in m]
    pele = [k for k, m in enumerate(mats) if 'Skin' in m]
    if roupa and pele:
        vr = np.unique(np.concatenate([subs[k].ravel() for k in roupa]))
        for k in pele:
            t = subs[k]; esc = np.ones(len(t), bool)
            for q in (0, 6, 12, 18):
                arv = cKDTree(d['P'][q][vr]); dist, _ = arv.query(d['P'][q][t].mean(1))
                esc &= dist < 0.035
            subs[k] = t[~esc]
    ilha = ilhas(d['nv'], np.concatenate(subs))
    # L2: agrupa por material (as ilhas abriam buracos nas costuras)
    sub_id = np.zeros(d['nv'], np.int64)
    for k, t in enumerate(subs): sub_id[t.ravel()] = k
    # pernas e braços separados (esquerda/direita) abaixo do peito: senão a malha liga uma perna na outra e estica ao andar
    lado = (P0[:, 0] > 0) & (P0[:, 1] < 0.62 * altura)
    braco = np.abs(P0[:, 0]) > 0.17
    sub_id = sub_id * 4 + lado * 1 + braco * 2 * (P0[:, 0] > 0) + braco * 3 * (P0[:, 0] <= 0)
    linha = f'{nome:34s} orig {sum(len(s) for s in subs):6d} tri'
    for nivel, alvo in ALVOS.items():
        lo, hi = 0.002, 0.3
        for _ in range(18):
            m = (lo * hi) ** 0.5
            n = sum(len(s) for s in agrupar(P0, ilha if nivel == 1 else sub_id, subs, m))
            if n > alvo: lo = m
            else: hi = m
        sl = agrupar(P0, ilha if nivel == 1 else sub_id, subs, hi)
        K, T = gravar(nome, d, nivel, sl, matidx, altura)
        linha += f' | L{nivel}: célula {hi*100:.1f} cm, {T} tri, {K} vért'
    print(linha, flush=True)
