# P05: fonte = setor nos cabos deformados pelo P05_VILA_ISOLADOR (mesma malha nas duas). Saída: medidas/iso_fonte_setor.txt
import pickle
from cena_setores import ler
F = "D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63/Assets/PipaVerse/Cenas/ReeloCity.unity"
nomes = {l.split("|")[1] for l in open("patch_ops_isolador.txt", encoding="utf-8") if l.startswith("DEF|")}
fonte = {o["nome"]: o["malha"] for o in ler(F) if o["nome"] in nomes and o["malha"]}
t = pickle.load(open("setores_rede.pkl", "rb"))
setor = {o["nome"]: o["malha"] for o in t if o["nome"] in nomes and o["malha"] and o["cena"].startswith("Perto")}
dif = [n for n in nomes if fonte.get(n) != setor.get(n)]
r = f"fonte = setor nos {len(nomes)} cabos: {len(nomes) - len(dif)} iguais, diferentes: {dif[:10]}"
open("medidas/iso_fonte_setor.txt", "w", encoding="utf-8").write(r + "\n"); print(r)
