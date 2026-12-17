# 29/10/2026 — corpo do avatar EXATAMENTE como o jogo monta (sem Unity aberto): base do catálogo + tipo de corpo
# (preset Skinny/Medium/Heavy = "Magro/Médio/Forte" da criação) + forma do menino/menina (FormaCorpo.cs, aprovada) ou do Digo.
# Pose de ligação (T/A do Genies). Tudo em numpy: lê o prefab do esqueleto e o Catalogo.asset (YAML), e as malhas
# pelo unity_mesh. Resultado em coordenadas do Blender (u2b), para virar shape key no corpo importado por importar_pecas.
import re, sys, os, numpy as np
sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/digo_avatar")
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import unity_mesh as um
import formas_aprovado as FA

R = um.RAIZ
ESQ = R + "/Resources/AvatarProprio/EsqueletoAvatar.prefab"
CAT = R + "/Resources/AvatarProprio/Catalogo.asset"


def _v(s):
    return np.array([float(x) for x in re.findall(r'[xyzw]: ([-0-9.eE]+)', s)])


def esqueleto():
    """nome -> (pai, pos local, rot local (x,y,z,w), escala local), na ordem da hierarquia do prefab."""
    txt = open(ESQ, encoding='utf-8').read()
    go, tr = {}, {}
    for bl in txt.split('\n--- ')[1:]:
        cab = bl.split('\n')[0]; fid = re.search(r'&(\d+)', cab).group(1)
        if cab.startswith('!u!1 '): go[fid] = re.search(r'm_Name: (\S+)', bl).group(1)
        elif cab.startswith('!u!4 '):
            tr[fid] = dict(go=re.search(r'm_GameObject: \{fileID: (\d+)\}', bl).group(1),
                           pai=re.search(r'm_Father: \{fileID: (\d+)\}', bl).group(1),
                           r=_v(re.search(r'm_LocalRotation: \{([^}]*)\}', bl).group(1)),
                           p=_v(re.search(r'm_LocalPosition: \{([^}]*)\}', bl).group(1)),
                           s=_v(re.search(r'm_LocalScale: \{([^}]*)\}', bl).group(1)))
    out = {}
    def visitar(fid):
        t = tr[fid]; nome = go[t['go']]
        out[nome] = (go[tr[t['pai']]['go']] if t['pai'] in tr else None, t['p'], t['r'], t['s'])
        for f, u in tr.items():
            if u['pai'] == fid: visitar(f)
    for f, t in tr.items():
        if t['pai'] not in tr: visitar(f)
    return out


def preset(genero, tamanho):
    """Ajustes do tipo de corpo: osso -> (deslocamento local, escala local)."""
    txt = open(CAT, encoding='utf-8').read().split('\n  corpos:')[1].split('\n  atributos:')[0]
    for bl in txt.split('\n  - genero: ')[1:]:
        if bl.startswith(genero) and re.search(r'tamanho: ' + tamanho + r'\b', bl):
            d = {}
            for m in re.finditer(r'- osso: (\S+)\n\s+posicao: \{([^}]*)\}\n\s+escala: \{([^}]*)\}', bl):
                d[m.group(1)] = (_v(m.group(2)), _v(m.group(3)))
            return d
    return {}


def trs(p, q, s):
    x, y, z, w = q
    R = np.array([[1 - 2 * (y * y + z * z), 2 * (x * y - z * w), 2 * (x * z + y * w)],
                  [2 * (x * y + z * w), 1 - 2 * (x * x + z * z), 2 * (y * z - x * w)],
                  [2 * (x * z - y * w), 2 * (y * z + x * w), 1 - 2 * (x * x + y * y)]])
    M = np.eye(4); M[:3, :3] = R * s; M[:3, 3] = p
    return M


def ligacao(partes_malhas):
    """Pose de ligação (matriz no espaço da malha, Unity) de cada osso: Bind pelas bindposes; junta = Bind filho × inverso do local."""
    esq = esqueleto()
    W = {}
    for m, ossos in partes_malhas:
        for n, B in zip(ossos, m['bindposes']):
            if n not in W: W[n] = np.linalg.inv(B)
    for n, (pai, p, r, s) in esq.items():
        if n in W and pai and pai not in W:
            W[pai] = W[n] @ np.linalg.inv(trs(p, r, s))
    return esq, W


def u2b(v): return np.stack([-v[..., 0], -v[..., 2], v[..., 1]], -1)
def b2u(v): return np.stack([-v[..., 0], v[..., 2], -v[..., 1]], -1)


def campo(forma, P_u):
    if forma is None: return np.zeros_like(P_u)
    if forma == 'digo':
        import digo_forma as DF
        return b2u(DF.campo_digo(u2b(P_u)))
    f = FA.campo_menino if forma == 'menino' else FA.campo_menina
    return b2u(f(u2b(P_u)))


def montar(partes, genero='Male', tamanho='Heavy', forma='menino'):
    """partes = [(malha lida pelo unity_mesh, nomes dos ossos)]. Devolve as posições finais (Blender) de cada parte."""
    esq, W = ligacao(partes)
    pre = preset(genero, tamanho)
    # deslocamento de cada junta pela forma (mundo, espaço da malha Unity) — como FormaCorpo.DoCatalogo
    dmundo = {}
    for n, (pai, *_r) in esq.items():
        dp = dmundo.get(pai, np.zeros(3))
        dmundo[n] = campo(forma, W[n][:3, 3][None])[0] if n in W else dp
    # nova pose de ligação: posição local + preset + forma; escala do preset no próprio osso
    Wn = {}
    for n, (pai, p, r, s) in esq.items():
        if n not in W:
            Wn[n] = W.get(n, np.eye(4)); continue
        Wp = W.get(pai); Wpn = Wn.get(pai)
        if Wp is None or Wpn is None:
            M = W[n].copy(); M[:3, 3] += dmundo[n]; Wn[n] = M
        else:
            L = np.linalg.inv(Wp) @ W[n]
            off = pre.get(n, (np.zeros(3), None))[0]
            dloc = np.linalg.inv(Wp)[:3, :3] @ (dmundo[n] - dmundo.get(pai, np.zeros(3)))
            L[:3, 3] += off + dloc
            Wn[n] = Wpn @ L
        if n in pre:
            sc = pre[n][1]
            Wn[n] = Wn[n] @ np.diag([sc[0], sc[1], sc[2], 1.0])
    out = []
    for m, ossos in partes:
        v = m['pos']; nb = len(ossos)
        if 'peso' not in m:   # parte sem pesos (boca, olhos, sobrancelha, cílios): só o campo
            out.append(u2b(v + campo(forma, v))); continue
        w = m['peso']; idx = m['osso'].astype(int)
        dd = np.array([dmundo.get(o, np.zeros(3)) for o in ossos])
        dos = np.zeros_like(v)
        for k in range(4):
            dos += w[:, k:k + 1] * dd[np.clip(idx[:, k], 0, nb - 1)]
        v2 = v + campo(forma, v) - dos
        V = np.zeros_like(v)
        h = np.c_[v2, np.ones(len(v2))]
        for i, n in enumerate(ossos):
            Mi = Wn.get(n, W.get(n)) @ m['bindposes'][i]
            ws = ((idx == i) * w).sum(1)
            if ws.max() <= 0: continue
            V += ws[:, None] * (h @ Mi.T)[:, :3]
        out.append(u2b(V))
    return out
