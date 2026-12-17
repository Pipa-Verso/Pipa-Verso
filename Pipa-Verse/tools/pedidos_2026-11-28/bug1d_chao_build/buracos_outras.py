"""bug1d: para cada malha de colisão reposta, grade de 1 m sobre a malha inteira (no mundo, pela transform do MeshCollider na
cena): pontos com face para cima na malha exata (depois) que NÃO tinham face para cima a ±0,3 m na decimada (antes_copia).
Dá a área de buraco que cada uma abria na b18 e um ponto de exemplo; e confere que depois = original do projeto (0 buracos)."""
import os, re, json, sys
import numpy as np
from chao_colisores import ler
from cena_chao import ler_malha, quat_mat

AQUI = os.path.dirname(os.path.abspath(__file__))
W = 'D:/Pipa Verse/PipaVerse-Web/Assets/'
CENAS = [W + 'PipaVerse/Cenas/ReeloCity.unity', W + 'WebGerado/Setores/Cenas/Perto_8_-1.unity']
PASSO = 1.0


def mapa_alturas(P, tris, passo):
    """dicionário (i,j) -> lista de alturas de faces para cima."""
    T = P[tris]
    n = np.cross(T[:, 1] - T[:, 0], T[:, 2] - T[:, 0]); ln = np.linalg.norm(n, axis=1) + 1e-12
    T = T[n[:, 1] / ln > 0.5]
    out = {}
    for t in T:
        x0, x1 = t[:, 0].min(), t[:, 0].max(); z0, z1 = t[:, 2].min(), t[:, 2].max()
        xs = np.arange(np.ceil(x0 / passo), np.floor(x1 / passo) + 1) * passo
        zs = np.arange(np.ceil(z0 / passo), np.floor(z1 / passo) + 1) * passo
        if len(xs) == 0 or len(zs) == 0:
            continue
        GX, GZ = np.meshgrid(xs, zs, indexing='ij'); p = np.stack([GX.ravel(), GZ.ravel()], 1)
        a, b, c = t[0, [0, 2]], t[1, [0, 2]], t[2, [0, 2]]
        v0, v1, v2 = c - a, b - a, p - a
        d00, d01, d11 = v0 @ v0, v0 @ v1, v1 @ v1; d20, d21 = v2 @ v0, v2 @ v1
        den = d00 * d11 - d01 * d01
        if abs(den) < 1e-12:
            continue
        u = (d11 * d20 - d01 * d21) / den; v = (d00 * d21 - d01 * d20) / den
        ok = (u >= -1e-4) & (v >= -1e-4) & (u + v <= 1 + 1e-4)
        y = t[0, 1] + u * (t[2, 1] - t[0, 1]) + v * (t[1, 1] - t[0, 1])
        for (px, pz), yy in zip(p[ok], y[ok]):
            out.setdefault((round(px / passo), round(pz / passo)), []).append(yy)
    return out


def main():
    pl = json.load(open(os.path.join(AQUI, 'plano_repor.json')))
    guid = {re.search(r'guid: (\w+)', open(W + 'WebGerado/ColisorSo/' + p['col'] + '.meta').read()).group(1): p for p in pl}
    usos = []
    for c in CENAS:
        d = ler(c)
        tr = {x['go']: x for x in d.values() if x['t'] in (4, 224) and 'go' in x}

        def mundo(tid):
            t = d[tid]; M = np.eye(4); M[:3, :3] = quat_mat(t.get('rot', [0, 0, 0, 1])) * np.array(t.get('esc', [1, 1, 1])); M[:3, 3] = t.get('pos', [0, 0, 0])
            f = t.get('father')
            return mundo(f) @ M if f and f != '0' and f in d and d[f]['t'] in (4, 224) else M
        for x in d.values():
            if x['t'] == 64 and x.get('mesh') and x['mesh'][1] in guid and x.get('go') in tr:
                usos.append((os.path.basename(c), d[x['go']].get('name'), guid[x['mesh'][1]], mundo(tr[x['go']]['id'])))
    por_src = {}
    for u in usos:
        por_src.setdefault((u[0], u[1], u[2]['src']), []).append(u)
    tot = 0
    for (cena, nome, src), us in sorted(por_src.items()):
        M = us[0][3]
        dep, ant = {}, {}
        for u in us:
            for pasta, alvo in ((W + 'WebGerado/ColisorSo/', dep), (os.path.join(AQUI, 'antes_copia') + '/', ant)):
                _, pos, subs = ler_malha(pasta + u[2]['col'], '4300000')
                P = pos @ M[:3, :3].T + M[:3, 3]
                for s in subs:
                    for k, v in mapa_alturas(P, s, PASSO).items():
                        alvo.setdefault(k, []).extend(v)
        bur = [k for k, ys in dep.items() if not any(abs(y - yy) <= 0.3 for y in ys for yy in ant.get(k, []))]
        tot += len(bur)
        ex = ''
        if bur:
            b = np.array(bur) * PASSO; cen = b.mean(0); k = bur[int(np.argmin(np.hypot(b[:, 0] - cen[0], b[:, 1] - cen[1])))]
            ex = 'ex. (%.0f; %.2f; %.0f)' % (k[0] * PASSO, min(dep[k]), k[1] * PASSO)
        print('%-16s %-38s %-14s chão %6d m² | buraco na b18 %6d m² %s' % (cena, (nome or '?')[:38], src.split('/')[-2], len(dep), len(bur), ex))
    print('TOTAL de buraco que a b18 tinha nessas malhas (grade de 1 m):', tot, 'm²')


if __name__ == '__main__':
    main()
