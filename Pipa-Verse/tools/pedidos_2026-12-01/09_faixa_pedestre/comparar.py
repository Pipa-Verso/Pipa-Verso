# Item 9: compara a malha do jogo (R1_MalhaViaria_Sinalizacao_branca.asset, submalha 0) com as marcas brancas de um rodar_gerador.py
# Uso: python comparar.py <rotulo> [asset]   -> diferenças em m² e onde ficam (agrupadas em blocos de 20 m)
import sys, os, pickle, numpy as np, shapely
from shapely import wkb
from shapely.ops import unary_union
sys.path.insert(0, r"D:\Pipa Verse\Pipa-Verse\tools\pedidos_2026-11-26\t09_t10_rua")
import malha_unity as MU
AQUI = os.path.dirname(os.path.abspath(__file__))
ASSET = sys.argv[2] if len(sys.argv) > 2 else r"D:\Pipa Verse\Pipa-Verse\PipaVerse-Unity63\Assets\PipaVerse\Cenario\ReeloCity\MalhaViaria\LN_R1\R1_MalhaViaria_Sinalizacao_branca.asset"
m = MU.ler(ASSET)
def tris_sub(si):
    s = m["subs"][si]; ind = m["idx"][s["firstByte"] // (2 if m["fmt"] == 0 else 4):][:s["indexCount"]] + s["baseVertex"]
    return ind.reshape(-1, 3)
for si in range(len(m["subs"])):
    T = tris_sub(si); P = m["pos"][T]
    print("submalha", si, "tri", len(T), "y", P[:, :, 1].min(), P[:, :, 1].max())
P = m["pos"][tris_sub(0)]
pols = shapely.polygons(P[:, :, [0, 2]])
ok = shapely.area(pols) > 1e-9
jogo = unary_union(pols[ok]).buffer(0.002).buffer(-0.002)
g = pickle.load(open(os.path.join(AQUI, "saida", sys.argv[1], "geo.pkl"), "rb"))
gen = wkb.loads(g["marcas_b"])
a = gen.difference(jogo); b = jogo.difference(gen)
print("área jogo %.1f  gerador %.1f  | gerador-jogo %.2f m²  jogo-gerador %.2f m²" % (jogo.area, gen.area, a.area, b.area))
def blocos(geo, nome):
    out = {}
    for p in getattr(geo, "geoms", [geo]):
        if p.area < 0.01: continue
        c = p.centroid; k = (int(c.x // 50) * 50, int(c.y // 50) * 50); out[k] = out.get(k, 0) + p.area
    print(nome, "blocos 50 m com diferença >0,01 m²:", len(out), sorted(((round(v, 1), k) for k, v in out.items()), reverse=True)[:40])
blocos(a, "gerador-jogo"); blocos(b, "jogo-gerador")
pickle.dump({"a": wkb.dumps(a), "b": wkb.dumps(b), "jogo": wkb.dumps(jogo)}, open(os.path.join(AQUI, "saida", sys.argv[1], "comparacao.pkl"), "wb"))
