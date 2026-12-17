"""P08 pente fino: para cada shader próprio com névoa POR VÉRTICE, os materiais que o usam, os renderers da cena fonte
(ReeloCity.unity) e o maior triângulo da malha (.asset em texto; FBX/GLB = 'não medido'). Uso: python pente_nevoa.py <guid.json> <idx.json>"""
import sys, os, re, json, math, collections
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from arestas import ler
g = json.load(open(sys.argv[1])); idx = json.load(open(sys.argv[2]))
SH = ['Agua/Shaders/AguaLago.shader', 'Agua/Shaders/PlantaAquatica.shader', 'Agua/Shaders/TerrenoMistura.shader', 'Fauna/Shaders/BoidsPassaro.shader',
      'Fauna/Shaders/BoidsPeixe.shader', 'Resources/Multidao/MultidaoVAT.shader', 'Shaders/CapimCartao.shader', 'Shaders/CapimCartao_GramaCurta.shader',
      'Shaders/CapimVento.shader', 'Shaders/ChaoNatural.shader', 'Shaders/ChaoTerraGrama.shader', 'Shaders/GotaChuva.shader', 'Shaders/GramaLamina.shader',
      'Shaders/PisoPraca.shader', 'Shaders/PocaChuva.shader', 'Shaders/SetorDistante.shader']
inv = {v: k for k, v in g.items()}
mats_por_shader = collections.defaultdict(list)
for guid, p in g.items():
    if not p.endswith('.mat') or '_Recovery' in p: continue
    try: t = open(p, encoding='utf-8', errors='ignore').read(3000)
    except Exception: continue
    m = re.search(r'm_Shader: \{fileID: \d+, guid: (\w+)', t)
    if m and g.get(m.group(1), '').replace('Assets/PipaVerse/', '') in SH: mats_por_shader[g[m.group(1)].replace('Assets/PipaVerse/', '')].append((guid, p))
cache = {}
def maior(mg):
    p = g.get(mg)
    if not p or not p.endswith('.asset'): return None
    if p not in cache:
        try:
            P, I = ler(p); L = 0
            for k in range(0, len(I) - 2, 3):
                a, b, c = P[I[k]], P[I[k + 1]], P[I[k + 2]]; L = max(L, math.dist(a, b), math.dist(b, c), math.dist(c, a))
            cache[p] = L
        except Exception: cache[p] = None
    return cache[p]
for sh in SH:
    ms = mats_por_shader.get(sh, [])
    print('\n##', sh, '| materiais:', ', '.join(os.path.basename(p) for _, p in ms) or '-')
    for guid, p in ms:
        rs = [r for r in idx if guid in r['mats']]
        tam = [maior(r['malha']) for r in rs]
        med = [x for x in tam if x is not None]
        print('   %-32s renderers na cena %4d | maior triângulo %s | não medidos %d' % (os.path.basename(p), len(rs), ('%.0f m' % max(med)) if med else '-', len(tam) - len(med)))
