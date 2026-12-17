# 16/10/2026 — Cap. 2: fichas Genies (catálogo próprio) da Bia, do Bruninho e de Os da Vila, para o Eduardo aprovar por foto.
# Gera Resources/GeniesNpcs/<slug>.json (peças) + <slug>_visual.json (tintas/altura), no mesmo formato das outras crianças.
import json, os
R = r"D:\Pipa Verse\Pipa-Verse\PipaVerse-Unity63\Assets\PipaVerse\Resources\GeniesNpcs"
F_BASE, M_BASE, OLHOS = "AvatarBase/recmDqoKYpEG1TQV", "AvatarBase/recmdZ4c4ENEO817", "AvatarEyes/recmDYzqDfy87Fwx"
W = lambda i: "WardrobeGear/" + i
CAB = {"rabo_cavalo": "recHpimZPxjVwoRU8", "cacheado_curto": "recGnAfgAlMA0Lauc", "baguncado": "recS0N9gaRJuaoppQ", "ondulado": "recJ2Vr9oz9iqN05L",
       "coque_cachos": "recleNewMyBiv9vux", "raspado": "recAYdVfFO04gdDyR", "degrade": "recHJo3PH1VQPxmk1"}
ROUPA = {"xadrez": "4cd0ce42c15098c7", "jeans": "d506d6266ee70d95", "tenis_lona_preto": "330cc0fb7c7c5752",
         "camiseta": "9e0747efefb53aac", "bermuda_chill": "rechNVVg1AlcDHHcX", "botinha_verm": "757f184bf1601ab4",
         "bermuda_jeans": "d53ee32e98169d58", "botinha_azul": "9677fa88aa645dfc", "bermuda_cargo": "14e98fd6ddf3e80b",
         "tenis_listra": "c3a89bc45f9a9ad9", "jogger": "recTFNZjO1P9kq278", "chinelo": "reclI93yVNY1Giqf3",
         "bermuda_listrada": "rec69xgdAewpezcPl", "botinha_pb": "76f55c01a236f7ec",
         "agasalho": "reciCL9gnBg7fACgu", "camisa_vibe": "rechwMnxZQqcvXKNz", "camiseta_kawaii": "reclJ1R02WwjYOz42",
         "jeans_rasgado": "reciE0p6CkF0igCdh", "tenis_vibe": "recUs2xpMS5y5s3u2", "regata": "recmiXuAmDrgBZeKv", "cargo": "recTBNc1f5GCqzswv", "camisa_aberta": "b7a46051fd012ecf"}
def cor(h, a=1.0):
    h = h.lstrip("#"); return {"r": int(h[0:2], 16) / 255, "g": int(h[2:4], 16) / 255, "b": int(h[4:6], 16) / 255, "a": a}
def ficha(slug, menino, pele, cabelo, cor_cab, roupas, tintas, altura, rosto=None):
    ids = [F_BASE, OLHOS] + ([M_BASE] if menino else []) + [W(CAB[cabelo])] + [W(ROUPA[r]) for r in roupas]
    c = cor_cab; s = "#" + "".join(f"{max(0, int(c.lstrip('#')[i:i+2], 16) - 10):02x}" for i in (0, 2, 4))
    cores = {"unified-skin": cor(pele), "gear-hairBase": cor(c), "gear-hairR": cor(c), "gear-hairG": cor(c), "gear-hairB": cor(s),
             "gear-eyebrowsBase": cor(c), "gear-eyebrowsR": cor(s, .85), "gear-eyebrowsG": cor(s, .85), "gear-eyebrowsB": cor(s, .85)}
    x = EXTRA[slug]
    if "mecha" in x:   # luzes/descoloração nos canais R/G do cabelo
        cores["gear-hairR"] = cor(x["mecha"]); cores["gear-hairG"] = cor(x["mecha"])
    iris, centro = x["olho"]
    for lado in ("left", "right"):
        cores[f"unified-{lado}EyeIrisMain"] = cor(iris); cores[f"unified-{lado}EyeIrisCenter"] = cor(centro)
        cores[f"unified-{lado}EyePupil"] = {"r": 0, "g": 0, "b": 0, "a": 0}; cores[f"unified-{lado}EyeRing"] = cor("#0A0806")
        cores[f"unified-{lado}EyeSclera"] = {"r": 1, "g": 1, "b": 1, "a": 0}
    attrs = dict(ROSTOS.get(slug, {})); attrs.update(x.get("corpo", {}))
    json.dump({"JsonVersion": "2-0-0", "equippedAssetIds": ids, "colors": cores, "bodyAttributes": attrs, "equippedTattooIds": {},
               "pipaverse": {"genero": "Male" if menino else "Female", "tamanho": x["tamanho"]}},
              open(os.path.join(R, slug + ".json"), "w", encoding="utf-8"))
    json.dump({"tintas": tintas, "aderecos": [], "altura": altura, "escala": 1.0},
              open(os.path.join(R, slug + "_visual.json"), "w", encoding="utf-8"), indent=4)
    print(slug, len(ids), "peças")
# feições próprias de cada um (Eduardo 16/10: "ta todo mundo com as mesmas feições"); atributos do catálogo, −1…+1
ROSTOS = {
  "hist_bia":      {"Eyes_Size": 0.35, "Eyes_Rotation": 0.25, "Nose_Width": -0.45, "Nose_Length": -0.2, "Nose_Tilt": 0.3, "Lips_Width": -0.3,
                    "Lips_Fullness": 0.2, "Jaw_Width": -0.4, "Jaw_Length": -0.2, "EyeBrows_Thickness": -0.4, "EyeBrows_VerticalPosition": 0.3},
  "hist_bruninho": {"Jaw_Width": 0.6, "Jaw_Length": 0.35, "Nose_Width": 0.55, "Nose_Projection": -0.3, "Lips_Fullness": 0.5, "Lips_Width": 0.3,
                    "Eyes_Size": -0.35, "Eyes_Rotation": -0.3, "EyeBrows_Thickness": 0.6, "EyeBrows_VerticalPosition": -0.5, "EyeBrows_Spacing": -0.3},
  "hist_vila_1":   {"Eyes_Spacing": 0.5, "Eyes_Size": 0.2, "Nose_Length": 0.5, "Nose_Projection": 0.4, "Nose_Width": -0.2, "Lips_Width": -0.4,
                    "Lips_VerticalPosition": -0.3, "Jaw_Length": 0.5, "Jaw_Width": -0.3, "EyeBrows_Length": 0.4},
  "hist_vila_2":   {"Eyes_Size": 0.6, "Eyes_Rotation": 0.4, "Eyes_VerticalPosition": -0.2, "Nose_Width": 0.2, "Nose_Length": -0.5, "Nose_Tilt": 0.5,
                    "Lips_Fullness": 0.7, "Lips_Width": 0.2, "Jaw_Width": 0.2, "Jaw_Length": -0.5, "EyeBrows_Thickness": 0.2},
  "hist_vila_3":   {"Eyes_Size": 0.5, "Eyes_Spacing": -0.3, "Nose_Width": 0.3, "Nose_Length": -0.6, "Nose_VerticalPosition": 0.3, "Lips_Width": -0.5,
                    "Lips_Fullness": -0.2, "Jaw_Width": 0.4, "Jaw_Length": -0.6, "EyeBrows_VerticalPosition": 0.5, "EyeBrows_Length": -0.3},
  "hist_vila_4":   {"Eyes_Size": -0.5, "Eyes_Rotation": -0.5, "Eyes_Spacing": -0.4, "Nose_Projection": 0.6, "Nose_Width": -0.4, "Nose_Tilt": -0.4,
                    "Lips_Fullness": -0.5, "Lips_Width": 0.4, "Jaw_Width": -0.1, "Jaw_Length": 0.3, "EyeBrows_Thickness": 0.4, "EyeBrows_Spacing": 0.4},
}
# rosto exagerado (×1,6, limitado a ±1)
ROSTOS = {k: {a: max(-1.0, min(1.0, v * 1.6)) for a, v in d.items()} for k, d in ROSTOS.items()}
EXTRA = {
  "hist_bia":      {"tamanho": "Skinny", "olho": ("#3F6E32", "#7FA65A"),
                    "corpo": {"Body_ShoulderBroadness": -0.4, "Body_NeckThickness": -0.3}},
  "hist_bruninho": {"tamanho": "Medium", "olho": ("#2A160C", "#4A2A16"), "mecha": "#D8B46A",
                    "corpo": {"Body_ShoulderBroadness": 0.9, "Body_ArmsThickness": 0.7, "Body_NeckThickness": 0.6, "Body_ChestBustline": 0.5}},
  "hist_vila_1":   {"tamanho": "Heavy", "olho": ("#2F5F9E", "#6E9ED0"),
                    "corpo": {"Body_BellyFullness": 1.0, "Body_WaistThickness": 0.8, "Body_ArmsThickness": 0.6, "Body_LegsThickness": 0.6, "Body_NeckThickness": 0.6}},
  "hist_vila_2":   {"tamanho": "Medium", "olho": ("#8A5A14", "#C89A3C"), "mecha": "#6E1A22",
                    "corpo": {"Body_HipSize": 0.4}},
  "hist_vila_3":   {"tamanho": "Skinny", "olho": ("#5A3216", "#8A5A2E"),
                    "corpo": {"Body_ArmsThickness": -1.0, "Body_LegsThickness": -0.9, "Body_ShoulderBroadness": -0.8, "Body_NeckThickness": -0.6, "Body_WaistThickness": -0.7}},
  "hist_vila_4":   {"tamanho": "Skinny", "olho": ("#5C6E5A", "#94A88E"), "mecha": "#E8DDBA",
                    "corpo": {"Body_ShoulderBroadness": -0.2, "Body_LegsThickness": -0.4}},
}
VERM = "top=#C0282D"    # Os da Vila: todos de camiseta vermelha (cor do time)
# Bia — artesã, filha de família de papel/madeira; prática: rabo de cavalo, camisa xadrez de trabalho, jeans, tênis de lona
ficha("hist_bia", False, "#C98E62", "rabo_cavalo", "#6B2E1A", ["xadrez", "jeans", "tenis_lona_preto"],
      ["top=#6B7A3A@lona", "baixo=#2C3E63@jeans", "pe=#232323!"], 1.44)
# cada um com roupa própria (Eduardo 16/10: "cada personagem precisa ser autêntico e original")
ficha("hist_bruninho", True, "#5A3420", "cacheado_curto", "#141010", ["agasalho", "jogger", "botinha_verm"],
      ["top=#B3202A!#F2F2F2", "baixo=#151518", "pe=#C0282D!"], 1.50)
ficha("hist_vila_1", True, "#EBC3A0", "baguncado", "#9A7440", ["camiseta", "bermuda_jeans", "botinha_azul"],
      ["top=#F2C81E", "baixo=#5F7FA8@jeans"], 1.40)
ficha("hist_vila_2", False, "#4A2A1A", "ondulado", "#1A1210", ["camisa_aberta", "jeans_rasgado", "tenis_vibe"],
      ["top=#9B7BD0!#F4F1EA", "baixo=#9DB4D2@jeans", "pe=#F2F2F2!"], 1.38)
ficha("hist_vila_3", True, "#B07850", "raspado", "#2A1A10", ["regata", "bermuda_listrada", "chinelo"],
      ["top=#7ED23A", "baixo=#2A3E8A", "pe=#1E1E1E"], 1.28)
ficha("hist_vila_4", True, "#9A6440", "degrade", "#1A1210", ["camiseta", "cargo", "botinha_pb"],
      ["top=#1F4FB8", "baixo=#B39A6A@lona"], 1.52)
