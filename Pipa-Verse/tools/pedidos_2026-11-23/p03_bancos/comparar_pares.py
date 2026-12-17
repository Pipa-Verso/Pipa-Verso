"""P03 (24/11/2026): pares ANTIGO × NOVO das malhas trocadas pela O12 (12–16/11), medidos sem Unity.
Pares (fontes: integracao_lp.json do O12G, exportar do O12H, levantamento do O12I, git do resto):
  O12G  prédio original .glb  ×  LP_<nome>.glb (LOD0) e LP_<nome>_LOD1.glb
  O12H  planta original .glb  ×  <nome>_LowPoly.glb
Medidas por par (coordenadas do glTF, origem do LP = centro da pegada no chão; o original é deslocado por centro_no_glb_gltf):
  caixa (largura × altura × fundo) antiga e nova e a diferença;
  Hausdorff NOVA→ANTIGA: distância de cada ponto da superfície nova à superfície antiga (amostragem por área, KD-tree) — p95 e máx;
  Hausdorff ANTIGA→NOVA (o que a nova deixou de cobrir) — p95 e máx;
  integridade da nova: triângulos degenerados, arestas abertas (bordas de 1 face) × as da antiga por m² de área, faces com
  orientação incoerente (aresta usada 2× no mesmo sentido), submalhas vazias, materiais antes/depois.
Veredito (critério escrito no RELATORIO): ESTRAGADO se NaN, degenerado > 1 % dos triângulos, faces viradas > 1 %, caixa
diferente > 0,30 m em qualquer eixo (fora os 9 encolhidos de propósito na divisa, conferidos contra o encolher.json),
Hausdorff NOVA→ANTIGA máx > 3 m (pedaço solto ou espeto longe de toda superfície antiga; o low poly é um redesenho aprovado, então p95 de ~1 m é a simplificação da fachada, não defeito), ou densidade de arestas abertas 3× maior que a do original (rasgo).
Saída: pares_o12.tsv"""
import sys, os, json, math, collections
import numpy as np
from scipy.spatial import cKDTree
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from malha_io import ler, mundo, integridade

R = 'D:/Pipa Verse/Pipa-Verse/'
U = R + 'PipaVerse-Unity63/'
AQUI = os.path.dirname(os.path.abspath(__file__))

def juntar(arq, tirar=()):
    ms = ler(arq) or []
    V = []; T = []; mats = set(); integ = collections.Counter(); area = 0.0
    for m in ms:
        if any(t in (m['nome'] or '') for t in tirar): continue
        P = mundo(m); b = len(V); V += P
        for k, s in enumerate(m['subs']):
            for i in range(0, len(s) - 2, 3): T.append((b + s[i], b + s[i + 1], b + s[i + 2]))
            if m['mats'][k]: mats.add(m['mats'][k])
        it = integridade(m)
        for k in ('tri', 'deg', 'abertas', 'viradas', 'vazias'): integ[k] += it[k]
        integ['nan'] += 1 if it['nan'] else 0; area += it['area']
    return np.array(V, dtype=np.float64).reshape(-1, 3), np.array(T, dtype=np.int64).reshape(-1, 3), mats, integ, area

def amostrar(V, T, n, rng):
    if len(T) == 0: return np.zeros((0, 3))
    a, b, c = V[T[:, 0]], V[T[:, 1]], V[T[:, 2]]
    ar = 0.5 * np.linalg.norm(np.cross(b - a, c - a), axis=1)
    if ar.sum() <= 0: return a
    idx = rng.choice(len(T), size=n, p=ar / ar.sum())
    r1 = np.sqrt(rng.random(n)); r2 = rng.random(n)
    return (1 - r1)[:, None] * a[idx] + (r1 * (1 - r2))[:, None] * b[idx] + (r1 * r2)[:, None] * c[idx]

def medir(antigo, novo, desloc=(0, 0, 0), tirar_novo=('_COL',), tirar_antigo=()):
    rng = np.random.default_rng(7)
    Va, Ta, ma, ia, aa = juntar(antigo, tirar_antigo)
    Vn, Tn, mn, inn, an = juntar(novo, tirar_novo)
    if len(Va) == 0 or len(Vn) == 0: return None
    Va = Va - np.array(desloc)
    ba = np.r_[Va.min(0), Va.max(0)]; bn = np.r_[Vn.min(0), Vn.max(0)]
    sa = amostrar(Va, Ta, 300000, rng); sn = amostrar(Vn, Tn, 120000, rng)
    da, _ = cKDTree(sa).query(sn); dn, _ = cKDTree(sn).query(amostrar(Va, Ta, 120000, rng))
    tri_n = max(1, inn['tri']); tri_a = max(1, ia['tri'])
    return dict(caixa_antiga=ba, caixa_nova=bn, dif_caixa=np.abs(bn - ba).max(),
                h_novo_p95=float(np.percentile(da, 95)), h_novo_max=float(da.max()),
                h_antigo_p95=float(np.percentile(dn, 95)), h_antigo_max=float(dn.max()),
                tri_antigo=ia['tri'], tri_novo=inn['tri'], deg=inn['deg'], deg_pct=100 * inn['deg'] / tri_n,
                viradas=inn['viradas'], viradas_pct=100 * inn['viradas'] / tri_n, vazias=inn['vazias'], nan=inn['nan'],
                abertas_novo_m2=inn['abertas'] / max(an, 1e-6), abertas_antigo_m2=ia['abertas'] / max(aa, 1e-6),
                mats_antes=len(ma), mats_depois=len(mn))

def main():
    lp = json.load(open(R + 'tools/agentes_2026-11-12/o12g/exportar/integracao_lp.json', encoding='utf-8'))
    try: enc = json.load(open(R + 'tools/agentes_2026-11-12/o12g/exportar/encolher.json', encoding='utf-8'))
    except Exception: enc = {}
    encolhidos = set(k for k in (enc if isinstance(enc, dict) else {}) if not k.startswith('_'))
    pares = []
    for k, v in lp.items():
        if k.startswith('_'): continue
        orig = U + v['original']; c = v.get('centro_no_glb_gltf', [0, 0, 0])
        for lod in ('lod0', 'lod1'):
            novo = U + 'Assets/PipaVerse/Cenario/LowPoly_Predios/Glb/' + v[lod]
            pares.append(('O12G', k, lod, orig, novo, c, k in encolhidos or 'divisa_13_11' in v))
    # O12H: plantas
    for n in ('Arbusto_A', 'Arbusto_B', 'Vinca_branca', 'Vinca_rosa', 'Vinca_vermelha'):
        novo = None
        for raiz, _, fs in os.walk(U + 'Assets/PipaVerse/Cenario/PlantasPraca'):
            for f in fs:
                if f == n + '_LowPoly.glb': novo = os.path.join(raiz, f).replace(os.sep, '/')
        orig = None
        for raiz, _, fs in os.walk(U + 'Assets/PipaVerse/Cenario/PlantasPraca'):
            for f in fs:
                if f.lower() in (n.lower() + '.glb', n.lower() + '_lod0.glb'): orig = os.path.join(raiz, f).replace(os.sep, '/')
        pares.append(('O12H', n, 'lod0', orig, novo, [0, 0, 0], False))
    out = ['etapa\tobjeto\tlod\tantigo\tnovo\tcaixa_antiga(xyz min/max)\tcaixa_nova\tdif_caixa_m\tH_novo→antigo_p95_m\tH_novo_max_m\tH_antigo→novo_p95_m\ttri_antigo\ttri_novo\tdegenerados\tviradas\tsubmalhas_vazias\tNaN\tarestas_abertas/m2_novo\tarestas_abertas/m2_antigo\tmateriais_antes\tmateriais_depois\tencolhido_de_proposito\tveredito\tmotivo']
    cont = collections.Counter()
    for etapa, k, lod, orig, novo, c, enc_ in pares:
        if not orig or not novo or not os.path.exists(orig) or not os.path.exists(novo):
            out.append(f'{etapa}\t{k}\t{lod}\t{orig}\t{novo}\t' + '\t' * 17 + 'SEM_PAR_NO_DISCO\tarquivo antigo ou novo não existe'); cont['SEM_PAR_NO_DISCO'] += 1; continue
        # o original do glTF: origem do LP = centro da pegada no chão (c em coordenadas glTF); o LOD1 tem a mesma origem
        try: m = medir(orig, novo, desloc=c)
        except Exception as e: m = None; err = str(e)
        if m is None:
            out.append(f'{etapa}\t{k}\t{lod}\t{orig}\t{novo}\t' + '\t' * 17 + 'NAO_LIDO\terro de leitura'); cont['NAO_LIDO'] += 1; continue
        motivos = []
        if m['nan']: motivos.append('NaN')
        if m['deg_pct'] > 1: motivos.append(f"degenerados {m['deg_pct']:.1f}%")
        if m['viradas_pct'] > 1: motivos.append(f"faces viradas {m['viradas_pct']:.1f}%")
        if m['dif_caixa'] > 0.30 and not enc_: motivos.append(f"caixa {m['dif_caixa']:.2f} m")
        if m['h_novo_max'] > 3.0: motivos.append(f"pedaço solto/espeto: ponto da nova a {m['h_novo_max']:.2f} m de qualquer superfície antiga")
        if m['abertas_novo_m2'] > 3 * max(m['abertas_antigo_m2'], 0.01): motivos.append(f"rasgos: {m['abertas_novo_m2']:.2f} arestas abertas/m² × {m['abertas_antigo_m2']:.2f}")
        if m['vazias']: motivos.append(f"{m['vazias']} submalhas vazias")
        ver = 'ESTRAGADO' if motivos else 'OK'
        cont[ver] += 1
        f3 = lambda a: '(' + ';'.join('%.2f' % x for x in a) + ')'
        out.append(f"{etapa}\t{k}\t{lod}\t{orig.replace(U, '')}\t{novo.replace(U, '')}\t{f3(m['caixa_antiga'])}\t{f3(m['caixa_nova'])}\t{m['dif_caixa']:.2f}\t{m['h_novo_p95']:.3f}\t{m['h_novo_max']:.3f}\t{m['h_antigo_p95']:.3f}\t{m['tri_antigo']}\t{m['tri_novo']}\t{m['deg']}\t{m['viradas']}\t{m['vazias']}\t{m['nan']}\t{m['abertas_novo_m2']:.3f}\t{m['abertas_antigo_m2']:.3f}\t{m['mats_antes']}\t{m['mats_depois']}\t{enc_}\t{ver}\t{'; '.join(motivos)}")
        print(etapa, k, lod, ver, '; '.join(motivos), flush=True)
    open(os.path.join(AQUI, 'pares_o12.tsv'), 'w', encoding='utf-8').write('\n'.join(out) + '\n')
    print(dict(cont))

if __name__ == '__main__':
    main()
