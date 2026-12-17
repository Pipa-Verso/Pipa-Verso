# Leitura da Calcada_externa_T1 (Arena) em coordenadas de mundo; classifica faces (topo / parede / fundo)
import os, sys, numpy as np, re
AQUI = os.path.dirname(os.path.abspath(__file__))
I07 = os.path.abspath(os.path.join(AQUI, "..", "..", "..", "..", "pedidos_2026-11-29", "i07_calcada")); sys.path.insert(0, I07)
from malha_unity import ler
from analisar import tris_sub
from mundo import GO, TR, MF, MR, mundo, caminho
ARQ = r"D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63/Assets/PipaVerse/Cenario/ReeloCity/MalhaViaria/Calcada_externa_T1.asset"
go = [k for k, t in TR.items() if not t["stripped"] and caminho(k).endswith("Bairro_Arena/Calcada_externa.001")]
print("tr:", go, [mundo(g) for g in go])
m = ler(ARQ); print("nv", m["nv"], "subs", [(s["indexCount"]//3) for s in m["subs"]], "stride", m["stride"])
P, R, S = mundo(go[0]); W = m["pos"].astype(np.float64) * np.array(S) + np.array(P)
for k in range(len(m["subs"])):
    T = tris_sub(m, k); p = W[T]; n = np.cross(p[:,1]-p[:,0], p[:,2]-p[:,0]); L = np.linalg.norm(n,axis=1)+1e-15; ny = n[:,1]/L
    print("sub", k, "tris", len(T), "topo(ny>0.9)", (ny>0.9).sum(), "fundo(ny<-0.9)", (ny<-0.9).sum(), "parede", (abs(ny)<0.2).sum(), "y", p[:,:,1].min(), p[:,:,1].max())
np.savez(os.path.join(AQUI, "arena.npz"), W=W, **{"T%d"%k: tris_sub(m,k) for k in range(len(m["subs"]))})
