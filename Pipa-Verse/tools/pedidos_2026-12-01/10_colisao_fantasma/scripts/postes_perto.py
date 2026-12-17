import pickle, sys, numpy as np
D = pickle.load(open(r"D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-11-23/p05_postes_fios/setores_rede.pkl", "rb"))
print(type(D), (list(D.keys())[:10] if isinstance(D, dict) else len(D)))
