# Varre as calçadas/pisos do mapa: buracos no topo (com parede em volta) e degraus de 0,25 m na borda. Só leitura.
import os, sys, glob, re, numpy as np
AQUI = os.path.dirname(os.path.abspath(__file__))
I07 = os.path.abspath(os.path.join(AQUI, "..", "..", "..", "..", "pedidos_2026-11-29", "i07_calcada")); sys.path.insert(0, I07)
from malha_unity import ler
from analisar import tris_sub
from shapely.geometry import Polygon
from shapely.ops import unary_union
A = r"D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63/Assets/PipaVerse/"
alvos = [A + "Cenario/ReeloCity/MalhaViaria/Calcada_externa_T1.asset"] + sorted(glob.glob(A + "Cenario/ReeloCity/Recortes/*Calcada*.asset")) \
      + sorted(glob.glob(A + "Cenario/ReeloCity/MalhaViaria/LN_R1/*Calcada*.asset")) + sorted(glob.glob(A + "Cenario/ReeloCity/MalhaViaria/R2/*Calcada*.asset")) \
      + [A + "Cenario/ReeloCity/MalhaViaria/Calcada_encosto_T1.asset"]
for arq in alvos:
    try: m = ler(arq)
    except Exception as e: print("ERRO", os.path.basename(arq), e); continue
    W = m["pos"].astype(np.float64); tops = []; nwal = 0
    for k in range(len(m["subs"])):
        T = tris_sub(m, k)
        if not len(T): continue
        p = W[T]; n = np.cross(p[:,1]-p[:,0], p[:,2]-p[:,0]); L = np.linalg.norm(n,axis=1)+1e-15
        tops += [Polygon(q[:,[0,2]]) for q in p[(abs(n[:,1]/L)>0.9)&(L>1e-9)]]; nwal += int((abs(n[:,1]/L)<0.2).sum())
    if not tops: print("%-60s vazio" % os.path.basename(arq)); continue
    F = unary_union([t.buffer(0) for t in tops])
    G = list(getattr(F, "geoms", [F])); G = [g for g in G if g.geom_type == "Polygon"]
    hol = [Polygon(h) for g in G for h in g.interiors]; hol = [h for h in hol if 1e-4 < h.area < 5.0]
    deg = 0
    for g in G:
        c = np.array(g.exterior.coords); d = np.diff(c, axis=0); Ls = np.linalg.norm(d, axis=1)
        ax = ((abs(d[:,0])<1e-4)|(abs(d[:,1])<1e-4)) & (Ls < 2.6) & (np.isclose(np.round(Ls/0.25)*0.25, Ls, atol=2e-3))
        # degrau = aresta axial múltipla de 0,25 entre duas arestas axiais perpendiculares (escada)
        deg += int(ax.sum())
    print("%-60s área %9.1f  buracos(1cm²–5m²) %3d (%.2f m²)  arestas-escada(0,25) %4d  paredes %d" % (os.path.basename(arq)[:60], F.area, len(hol), sum(h.area for h in hol), deg, nwal))
