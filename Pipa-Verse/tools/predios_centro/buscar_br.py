# [19/10/2026] Eduardo: "não pode ser prédio que não seja parecido com prédios brasileiros".
# Busca no Sketchfab (API pública) só com termos brasileiros, grátis e baixáveis (CC-BY/CC0), e monta folhas de miniaturas
# para escolher a olho. Saída: br_candidatos.json, thumbs_br/, folha_br_N.jpg.
import json, os, time, urllib.request, urllib.parse
from PIL import Image, ImageDraw, ImageFont

D = os.path.dirname(os.path.abspath(__file__))
T = os.path.join(D, "thumbs_br"); os.makedirs(T, exist_ok=True)
Q = ["predio", "prédio", "edificio", "edifício", "predio residencial", "predio comercial", "edificio residencial",
     "edificio brasil", "predio brasil", "brazil building", "brazilian building", "brasil building", "sao paulo building",
     "são paulo", "sao paulo", "rio de janeiro building", "copacabana building", "favela", "centro sp", "rua sp",
     "predio antigo", "predio velho", "condominio", "condomínio", "apartamento", "loja predio", "sobrado",
     "brazil apartment", "latin america building", "south america building", "edificio copan", "pichação",
     "pixo", "brazil street", "brazil city", "bairro", "predio de esquina", "edificio comercial", "galeria sp",
     "minhocao", "bogota building", "buenos aires building", "montevideo building", "lima building", "mexico city building",
     "edificio departamentos", "edificio antiguo", "edificio de viviendas"]
vistos = {}
for q in Q:
    url = "https://api.sketchfab.com/v3/search?" + urllib.parse.urlencode({"type": "models", "q": q, "downloadable": "true", "count": 24, "sort_by": "-likeCount"})
    for pag in range(4):
        try:
            with urllib.request.urlopen(urllib.request.Request(url, headers={"User-Agent": "Mozilla/5.0"}), timeout=30) as r: j = json.load(r)
        except Exception as e:
            print("erro", q, e); time.sleep(5); break
        for m in j.get("results", []):
            lic = (m.get("license") or {}).get("label", "") if isinstance(m.get("license"), dict) else str(m.get("license"))
            if m["uid"] in vistos: vistos[m["uid"]]["q"].append(q); continue
            ims = sorted((m.get("thumbnails") or {}).get("images", []), key=lambda i: abs(i.get("width", 0) - 256))
            vistos[m["uid"]] = {"uid": m["uid"], "nome": m["name"], "autor": m["user"]["username"], "lic": lic,
                                "faces": m.get("faceCount", 0), "likes": m.get("likeCount", 0),
                                "thumb": ims[0]["url"] if ims else "", "tags": [t["name"] for t in m.get("tags", [])], "q": [q]}
        url = j.get("next")
        if not url: break
        time.sleep(0.4)
    print(q, len(vistos), flush=True)
json.dump(list(vistos.values()), open(os.path.join(D, "br_candidatos.json"), "w", encoding="utf8"), ensure_ascii=False, indent=1)
