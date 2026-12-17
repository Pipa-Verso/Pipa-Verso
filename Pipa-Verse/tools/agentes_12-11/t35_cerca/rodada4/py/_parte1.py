# t35 rodada 4 (13/11) — FORA do Unity: desenha a base que falta sob a balaustrada da laje da Laje Nova.
# Lê do disco as malhas R1_Bairro_LajeNova_Laje_Principal_Base e _Guarda_corpos (.asset, YAML) — transform do Bairro_LajeNova =
# translação (−10; 0,25; 323), conferida pela caixa que a prova mede no Play (−109,5…−50,2 / 369,9…395,3).
# Base nova = (pegada da base da cerca, 8 cm de folga) que está FORA do topo da laje, ligada ao muro (fecho convexo de cada pedaço com o
# trecho de laje vizinho) e RECORTADA exatamente no contorno da laje (não entra na laje: zero volume em comum, só encosta na parede dela).
# Saída: base4.txt (vértices xz do topo, triângulos do topo, arestas de fora a extrudar) para o t35_base4_*.cs e o relatório da simulação.
import sys, math, numpy as np, shapely
from shapely.geometry import Polygon, Point, MultiPolygon, box, LineString
from shapely.ops import unary_union
sys.path.insert(0, "D:/Pipa Verse/Pipa-Verse/tools/agentes_12-11/t20_sombra_chao/py")
import malhas
A = "D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63/Assets/PipaVerse/Cenario/ReeloCity/MalhaViaria/LN_R1/R1_Bairro_LajeNova_"
OUT = "D:/Pipa Verse/Pipa-Verse/tools/agentes_12-11/t35_cerca/rodada4/"
OFF = np.array([-10.0, 0.25, 323.0])
def malha(n):
    (nome, pos, tris), = malhas.ler(A + n + ".asset").values()
    return np.array(pos) + OFF, np.array([t for s in tris for t in s])
P, T = malha("Laje_Principal_Base"); G, TG = malha("Guarda_corpos")
TOPO = 15.25
# topo da laje = união dos triângulos de cima
tops = [Polygon(P[t][:, [0, 2]]) for t in T if abs(P[t][:, 1] - TOPO).max() < 0.01]
L = unary_union([t.buffer(0) for t in tops]).buffer(0)
print("topo da laje: área %.1f m², vértices %d, caixa %s" % (L.area, len(L.exterior.coords) - 1, np.round(L.bounds, 2)))
m = (G[:, 0] > -111) & (G[:, 0] < -48.5) & (G[:, 2] > 366.5) & (G[:, 2] < 397) & (G[:, 1] > 14.9)
F = G[m]
# pontos de base exatamente como a prova (menor y por célula de 0,25 m e mínimo local ±2 células)
cel = {}
for p in F:
    k = (math.floor(p[0] / .25), math.floor(p[2] / .25))
    if k not in cel or p[1] < cel[k][1]: cel[k] = p
base = [p for k, p in cel.items() if p[1] <= min(cel[(k[0]+a, k[1]+c)][1] for a in range(-2, 3) for c in range(-2, 3) if (k[0]+a, k[1]+c) in cel) + 0.01]
sem = [p for p in base if not L.covers(Point(p[0], p[2]))]
print("prova (ANTES): base %d pontos, sem apoio %d" % (len(base), len(sem)))
# pegada da base da cerca (vértices até 10 cm acima do pé), fora da laje
pe = F[F[:, 1] < F[:, 1].min() + 0.10]
fora = [Point(p[0], p[2]) for p in pe if not L.covers(Point(p[0], p[2]))]
peg = unary_union([q.buffer(0.08, quad_segs=2) for q in fora]).difference(L)
pedacos = list(peg.geoms) if isinstance(peg, MultiPolygon) else [peg]
# pedaços da cerca SEM PÉ (a mureta de baixo foi cortada pelo recorte de 12/11): ponto de base acima de 15,30 → o vão de 25 cm embaixo
# deles é fechado com uma MURETA de 15,25 até o fundo da peça (mesma altura do resto da base da balaustrada)
alto = [p for p in base if p[1] > 15.30]
MUR = None; topoMur = None
if alto:
    perto = np.zeros(len(F), bool)
    for p in alto: perto |= (np.abs(F[:, 0] - p[0]) < 0.6) & (np.abs(F[:, 2] - p[2]) < 0.6)
    yb = min(p[1] for p in alto); sel = F[perto & (F[:, 1] < yb + 0.05)]
    topoMur = float(yb)
    mp = unary_union([Point(x, z).buffer(0.06, quad_segs=2) for x, y, z in sel])
    mps = list(mp.geoms) if isinstance(mp, MultiPolygon) else [mp]
    junto = mp.buffer(0.35, quad_segs=2).buffer(-0.35, quad_segs=2)          # liga os balaústres do mesmo trecho (mureta contínua)
    grupos = list(junto.geoms) if isinstance(junto, MultiPolygon) else [junto]
    MUR = unary_union([g.convex_hull for g in grupos]).buffer(0)
    mps = list(MUR.geoms) if isinstance(MUR, MultiPolygon) else [MUR]
    print("mureta sob as peças sem pé: %d pedaço(s), área %.2f m², de %.2f até %.3f m" % (len(mps), MUR.area, TOPO, topoMur))
    pedacos += [g for g in (MUR.difference(L).geoms if isinstance(MUR.difference(L), MultiPolygon) else [MUR.difference(L)]) if g.area > 1e-5]
partes = []
for c in pedacos:
    if c.area < 1e-4: continue
    viz = c.buffer(1.6).intersection(L)            # laje logo ao lado
    partes.append(unary_union([c, viz]).convex_hull.difference(L))
B = unary_union(partes).buffer(0).simplify(0.01).difference(L).buffer(0)
partes = [g for g in (B.geoms if isinstance(B, MultiPolygon) else [B]) if g.area > 1e-3]
B = MultiPolygon(partes)
print("base nova: %d pedaço(s), área %.2f m², avanço máx para fora do muro %.2f m, volume em comum com a laje %.6f m²" % (
    len(partes), B.area, max(L.exterior.distance(Point(x, z)) for g in partes for x, z in g.exterior.coords), B.intersection(L).area))
