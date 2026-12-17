# t09: catálogo das casas da Vila (ReeloCityBairros/Bairro_Vila/Vila_Casas/Casa_G<n>_*) lido do disco.
# Para cada casa: peças, pegada no plano XZ (retângulo alinhado), base (y mínimo), patamar onde está, lado da porta.
import sys, os, re, pickle
import numpy as np
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from arvore import Arvore
import malhas

def catalogo(SCR):
    a = Arvore(SCR + '/fonte.pkl')
    G = pickle.load(open(SCR + '/guids.pkl', 'rb'))
    vc = a.por_caminho('ReeloCityBairros/Bairro_Vila/Vila_Casas')
    vg = a.por_caminho('ReeloCityBairros/Bairro_Vila/Vila_Guarnicoes')
    casas = {}
    re_c = re.compile(r'^(?:Toldo_)?Casa_G(\d+)_')
    for t in a.filhos[vc]:
        n = a.nome(t); m = re_c.match(n)
        if not m or not a.ativo(t): continue
        casas.setdefault(int(m.group(1)), {'pecas': [], 'guarn': []})['pecas'].append(t)
    for t in a.filhos[vg]:
        m = re.match(r'^Guarnicao_G(\d+)_', a.nome(t))
        if m and int(m.group(1)) in casas and a.ativo(t): casas[int(m.group(1))]['guarn'].append(t)
    # malhas das peças (só os filhos diretos com MeshFilter; Z_Rodape etc. ficam junto como filhos)
    porArq = {}
    for g, c in casas.items():
        for t in c['pecas']:
            go = a.trs[t]['go']
            if go in a.mfs:
                fid, guid = a.mfs[go]; porArq.setdefault(G[guid], set()).add(fid)
    mal = {}
    for arq, fids in porArq.items():
        if arq.endswith('.asset'):
            for fid, m in malhas.ler(arq, fids).items(): mal[(arq, fid)] = m
    for g, c in casas.items():
        pts = []; porta = []
        for t in c['pecas']:
            go = a.trs[t]['go']
            if go not in a.mfs: continue
            fid, guid = a.mfs[go]; m = mal.get((G[guid], fid))
            if m is None or len(m['v']) == 0: continue
            M = a.mundo(t); w = (M[:3, :3] @ m['v'].T).T + M[:3, 3]
            nome = a.nome(t)
            if '_Ramal' in nome or 'EscadaMao' in nome: continue
            pts.append(w)
            if '_Porta_' in nome: porta.append(w.mean(0))
        if not pts: continue
        P = np.vstack(pts)
        c['lo'] = P.min(0); c['hi'] = P.max(0); c['n_v'] = len(P)
        c['porta'] = np.mean(porta, 0) if porta else None
        c['xz'] = P[:, [0, 2]]
    return a, G, casas

if __name__ == '__main__':
    SCR = sys.argv[1]
    a, G, casas = catalogo(SCR)
    pickle.dump({g: {k: v for k, v in c.items() if k != 'xz'} for g, c in casas.items()}, open(SCR + '/casas.pkl', 'wb'))
    for g in sorted(casas):
        c = casas[g]
        if 'lo' not in c: print('G%d sem malha' % g); continue
        lo, hi = c['lo'], c['hi']; d = hi - lo
        pt = c['porta']; lado = ''
        if pt is not None:
            cx, cz = (lo[0] + hi[0]) / 2, (lo[2] + hi[2]) / 2
            dx, dz = pt[0] - cx, pt[2] - cz
            lado = ('L' if dx > 0 else 'O') if abs(dx) / max(d[0], 1e-3) > abs(dz) / max(d[2], 1e-3) else ('S+z' if dz > 0 else 'N-z')
        print('G%-4d base y %5.2f  x %7.2f..%7.2f  z %7.2f..%7.2f  tam %5.1f x %5.1f x %5.1f  pecas %d guarn %d porta %s' % (
            g, lo[1], lo[0], hi[0], lo[2], hi[2], d[0], d[2], d[1], len(c['pecas']), len(c['guarn']), lado))
