"""P03 (23/11/2026): compara a ReeloCity de ANTES da O12 (commit 5f4a2ff8a, 10/11) com a de agora, objeto por objeto:
malha de cada MeshFilter/MeshCollider (guid:fileID), transform (posição/giro/escala) e prefabs (fonte + troca de malha nas
modificações). Saída: tsv com cada diferença e um resumo por tipo e por raiz/bairro.
Uso: python comparar_cenas.py antes.unity depois.unity saida_prefixo"""
import re, sys, collections

DOC = re.compile(r'^--- !u!(\d+) &(-?\d+)( stripped)?\s*$', re.M)

def ler(caminho):
    t = open(caminho, encoding='utf-8', errors='replace').read()
    pos = [(m.start(), m.end(), m.group(1), m.group(2), bool(m.group(3))) for m in DOC.finditer(t)]
    docs = {}
    for i, (a, b, cls, fid, strip) in enumerate(pos):
        fim = pos[i + 1][0] if i + 1 < len(pos) else len(t)
        docs[fid] = (cls, t[b:fim], strip)
    return docs

def campo(txt, nome):
    m = re.search(r'\n\s*' + nome + r': (.*)', txt)
    return m.group(1).strip() if m else None

def ref(v):
    if not v: return None
    m = re.search(r'fileID: (-?\d+)(?:, guid: ([0-9a-f]+))?', v)
    return (m.group(1), m.group(2)) if m else None

def mapa(docs):
    go_nome, tr_de_go, pai, go_de_tr = {}, {}, {}, {}
    pi_pai, pi_fonte, pi_mods, tr_pi = {}, {}, {}, {}
    for fid, (cls, txt, strip) in docs.items():
        if cls == '1' and not strip:
            go_nome[fid] = campo(txt, 'm_Name') or ''
        elif cls in ('4', '224'):
            g = ref(campo(txt, 'm_GameObject'))
            if strip:
                p = ref(campo(txt, 'm_PrefabInstance')); tr_pi[fid] = p[0] if p else None
            if g and g[0] != '0': tr_de_go[g[0]] = fid; go_de_tr[fid] = g[0]
            f = ref(campo(txt, 'm_Father')); pai[fid] = f[0] if f else '0'
        elif cls == '1001':
            tp = re.search(r'm_TransformParent: \{fileID: (-?\d+)', txt)
            pi_pai[fid] = tp.group(1) if tp else '0'
            sp = re.search(r'm_SourcePrefab: \{fileID: (-?\d+), guid: ([0-9a-f]+)', txt)
            pi_fonte[fid] = sp.group(2) if sp else None
            nome = re.search(r'propertyPath: m_Name\n\s*value: (.*)', txt)
            mods = re.findall(r'propertyPath: (m_Mesh|m_LocalPosition\.[xyz]|m_LocalRotation\.[xyzw]|m_LocalScale\.[xyz])\n\s*value: (.*)\n\s*objectReference: (.*)', txt)
            pi_mods[fid] = (nome.group(1).strip() if nome else '?', mods)
    cache = {}
    def caminho_tr(tf, prof=0):
        if tf in cache: return cache[tf]
        if tf == '0' or tf is None or prof > 60: return ''
        if tf in go_de_tr: n = go_nome.get(go_de_tr[tf], '?')
        elif tf in tr_pi and tr_pi[tf] in pi_mods: n = pi_mods[tr_pi[tf]][0]
        else: n = '?'
        p = pai.get(tf, '0')
        if tf in tr_pi and tr_pi[tf] in pi_pai: p = pi_pai[tr_pi[tf]]
        r = (caminho_tr(p, prof + 1) + '/' + n) if p not in ('0', None) else n
        cache[tf] = r; return r
    objs = collections.defaultdict(list)
    for fid, (cls, txt, strip) in docs.items():
        if cls not in ('4', '224') or strip: continue
        g = go_de_tr.get(fid)
        if g is None: continue
        c = caminho_tr(fid)
        trs = (campo(txt, 'm_LocalPosition'), campo(txt, 'm_LocalRotation'), campo(txt, 'm_LocalScale'))
        objs[c].append({'tipo': 'go', 'trs': trs, 'go': g})
    # malhas por GameObject
    malha_go = collections.defaultdict(list)
    for fid, (cls, txt, strip) in docs.items():
        if cls in ('33', '64') and not strip:
            g = ref(campo(txt, 'm_GameObject')); m = ref(campo(txt, 'm_Mesh'))
            if g: malha_go[g[0]].append(('MF' if cls == '33' else 'MC', m))
    for c, l in objs.items():
        for o in l: o['malhas'] = sorted(str(x) for x in malha_go.get(o['go'], []))
    for fid, (nome, mods) in pi_mods.items():
        tp = pi_pai.get(fid, '0')
        c = (caminho_tr(tp) + '/' if tp != '0' else '') + nome
        objs[c].append({'tipo': 'prefab', 'fonte': pi_fonte.get(fid), 'mods': sorted(mods), 'trs': None, 'malhas': sorted(str(m) for m in mods if m[0] == 'm_Mesh')})
    return objs

def num(s):
    return [float(x) for x in re.findall(r'-?\d+(?:\.\d+)?(?:e-?\d+)?', s or '')]

def main():
    a, d, saida = sys.argv[1], sys.argv[2], sys.argv[3]
    A = mapa(ler(a)); print('antes', sum(len(v) for v in A.values()), 'objetos'); D = mapa(ler(d)); print('depois', sum(len(v) for v in D.values()), 'objetos')
    linhas = []; resumo = collections.Counter(); raiz = collections.Counter()
    for c in sorted(set(A) | set(D)):
        la, ld = A.get(c, []), D.get(c, [])
        r0 = '/'.join(c.split('/')[:3])
        if not ld: linhas.append(('SAIU', c, len(la), '')); resumo['saiu'] += len(la); raiz[(r0, 'saiu')] += len(la); continue
        if not la: linhas.append(('ENTROU', c, len(ld), '')); resumo['entrou'] += len(ld); raiz[(r0, 'entrou')] += len(ld); continue
        if len(la) != len(ld): linhas.append(('QUANTIDADE', c, f'{len(la)}->{len(ld)}', '')); resumo['quantidade'] += 1; continue
        for oa, od in zip(la, ld):
            if oa['malhas'] != od['malhas']:
                linhas.append(('MALHA', c, ';'.join(oa['malhas']), ';'.join(od['malhas']))); resumo['malha trocada'] += 1; raiz[(r0, 'malha')] += 1
            if oa.get('fonte') != od.get('fonte'):
                linhas.append(('FONTE_PREFAB', c, oa.get('fonte'), od.get('fonte'))); resumo['prefab trocado'] += 1
            if oa['trs'] and od['trs']:
                pa, pd = num(oa['trs'][0]), num(od['trs'][0]); ra, rd = num(oa['trs'][1]), num(od['trs'][1]); sa, sd = num(oa['trs'][2]), num(od['trs'][2])
                dp = max((abs(x - y) for x, y in zip(pa, pd)), default=0); dr = max((abs(x - y) for x, y in zip(ra, rd)), default=0); ds = max((abs(x - y) for x, y in zip(sa, sd)), default=0)
                if dp > 0.005 or dr > 0.001 or ds > 0.001:
                    linhas.append(('TRANSFORM', c, f'dpos={dp:.3f} drot={dr:.4f} desc={ds:.4f}', f'{oa["trs"][0]} -> {od["trs"][0]} | {oa["trs"][1]} -> {od["trs"][1]} | {oa["trs"][2]} -> {od["trs"][2]}'))
                    resumo['transform mudou'] += 1; raiz[(r0, 'transform')] += 1
            elif oa.get('mods') != od.get('mods'):
                linhas.append(('MODS_PREFAB', c, str(oa.get('mods'))[:300], str(od.get('mods'))[:300])); resumo['mods prefab'] += 1; raiz[(r0, 'mods')] += 1
    with open(saida + '.tsv', 'w', encoding='utf-8') as o:
        o.write('tipo\tcaminho\tantes\tdepois\n')
        for l in linhas: o.write('\t'.join(str(x) for x in l) + '\n')
    with open(saida + '_resumo.txt', 'w', encoding='utf-8') as o:
        o.write(f'{a}\n{d}\n\n')
        for k, v in resumo.most_common(): o.write(f'{k}: {v}\n')
        o.write('\npor raiz (3 níveis):\n')
        for (r, k), v in sorted(raiz.items(), key=lambda x: -x[1]): o.write(f'  {v:6d}  {k:10s} {r}\n')
    print(open(saida + '_resumo.txt', encoding='utf-8').read()[:4000])

if __name__ == '__main__':
    main()
