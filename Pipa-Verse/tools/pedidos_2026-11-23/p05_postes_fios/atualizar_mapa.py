# P05: refaz o mapa guid -> arquivo depois da geração (as cópias em Gerado mudam de nome)
import pickle, glob
mp = pickle.load(open("guid_map.pkl", "rb"))
U = "D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63/Assets/PipaVerse/"
for d in ["Gerado/MalhasSetor", "Gerado/PisosCelula", "Gerado/ColisorSo", "Gerado/PlantasCelula", "Cenario/LowPoly_Predios/Fios", "Cenario/RedeEletrica/P05"]:
    for m in glob.glob(U + d + "/*.asset.meta"):
        with open(m) as f:
            for ln in f:
                if ln.startswith("guid:"): mp[ln.split()[1]] = m[:-5]; break
pickle.dump(mp, open("guid_map.pkl", "wb")); print(len(mp))
