# Item 13 (02/12): postes de luz do Bairro_Arena e do entorno x postes de energia RE (leitura da cena do disco, sem Unity)
import pickle, re, json, numpy as np
from scipy.spatial import cKDTree
from base02 import *
SR = pickle.load(open("D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-11-23/p05_postes_fios/setores_rede.pkl", "rb"))
SAIU = {"Poste_RE_0815","Poste_RE_0428","Poste_RE_0493","Poste_RE_0419","Poste_RE_0423"}
RE = [(o["nome"], o["W"][0,3], o["W"][2,3]) for o in SR if o["cena"].startswith("Perto") and re.match(r"^Poste_RE_\d{4}$", o["nome"]) and o["nome"] not in SAIU]
print("RE", len(RE))
kd = cKDTree(np.array([[a[1], a[2]] for a in RE]))
L = []
ok = re.compile(r"^(Poste|OF_poste|Praca_redonda_poste)")
fora = re.compile(r"_colisor$|_Liso$|^Postes_ornamentais$|^PosteRE_|^Poste_RE_|^PosteEnergia")
for ti in list(trs):
    n = nome_go(ti)
    if not ok.match(n) or fora.search(n): continue
    c = caminho(ti)
    if "Barbearia" in c or "Interiores" in c or not ativo(ti): continue
    W = mundo(ti); d, i = kd.query([W[0,3], W[2,3]])
    L.append(dict(nome=n, caminho=c, x=round(W[0,3],2), z=round(W[2,3],2), y=round(W[1,3],2), re=RE[i][0], d=round(float(d),2)))
import collections
print(collections.Counter(re.sub(r"/[^/]*$","",l["caminho"]) for l in L))
for lim in (3,5,6,8,10,12,15): print(lim, collections.Counter(re.sub(r"/[^/]*$","",l["caminho"]) for l in L if l["d"]<lim))
json.dump(L, open("postes_luz.json","w",encoding="utf-8"), ensure_ascii=False, indent=0)
for l in sorted([l for l in L if "Arena" in l["caminho"]], key=lambda l:l["d"]): print(l["nome"], l["x"], l["z"], l["re"], l["d"])
