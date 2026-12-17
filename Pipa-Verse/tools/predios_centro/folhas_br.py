# [19/10/2026] Filtra br_candidatos.json (só CC-BY/CC0, cara de prédio) e monta folhas de miniaturas numeradas para escolher
# a olho os que parecem prédios brasileiros. Saída: br_filtrados.json, thumbs_br/, folha_br_N.jpg (48 por folha).
import json, os, re, urllib.request
from concurrent.futures import ThreadPoolExecutor
from PIL import Image, ImageDraw, ImageFont

D = os.path.dirname(os.path.abspath(__file__)); T = os.path.join(D, "thumbs_br"); os.makedirs(T, exist_ok=True)
ja = {x["uid"] for x in json.load(open(os.path.join(D, "escolhidos.json"), encoding="utf8"))}
c = json.load(open(os.path.join(D, "br_candidatos.json"), encoding="utf8"))
SIM = re.compile(r"predio|prédio|edif|building|apartment|apartamento|condo|tower|torre|residen|block|bloco|sobrado|favela|commercial|comercial|hotel|office|loja|store|shop|street|rua|house|casa|facade|fachada|city|bairro|cortiço|cortico|vivienda|departamento", re.I)
NAO = re.compile(r"interior|room|quarto|sala|kitchen|furniture|chair|car\b|truck|character|girl|boy|man\b|woman|anim|rig|weapon|gun|sword|robot|plane|ship|tank|lowpoly|low poly|low-poly|stylized|cartoon|toon|voxel|minecraft|roblox|game ready low|pixel|lego|church|igreja|castle|temple|mosque|ruin|medieval|fantasy|sci-?fi|japan|chinese|korean|soviet|khrushchev|panel|russian|ukrain|gothic|victorian|tudor|haussmann|paris|london|new york|nyc|brick", re.I)
f = []
for x in c:
    if x["lic"] not in ("CC Attribution", "CC0 Public Domain") or x["uid"] in ja: continue
    txt = x["nome"] + " " + " ".join(x["tags"])
    if not SIM.search(txt) or NAO.search(txt): continue
    if not (4000 <= x["faces"] <= 2500000) or not x["thumb"]: continue
    f.append(x)
f.sort(key=lambda x: -x["likes"])
for i, x in enumerate(f): x["n"] = i
json.dump(f, open(os.path.join(D, "br_filtrados.json"), "w", encoding="utf8"), ensure_ascii=False, indent=1)
def baixa(x):
    p = os.path.join(T, x["uid"] + ".jpg")
    if not os.path.exists(p):
        try: urllib.request.urlretrieve(x["thumb"], p)
        except Exception: pass
with ThreadPoolExecutor(8) as ex: list(ex.map(baixa, f))
W, H, CO = 240, 135, 8; fonte = ImageFont.truetype("arial.ttf", 14)
for k in range(0, len(f), 48):
    lote = f[k:k + 48]; lin = (len(lote) + CO - 1) // CO
    img = Image.new("RGB", (CO * (W + 4), lin * (H + 22)), "white"); dr = ImageDraw.Draw(img)
    for i, x in enumerate(lote):
        X, Y = (i % CO) * (W + 4), (i // CO) * (H + 22)
        try: t = Image.open(os.path.join(T, x["uid"] + ".jpg")).convert("RGB"); t.thumbnail((W, H)); img.paste(t, (X + (W - t.width) // 2, Y))
        except Exception: pass
        dr.text((X + 2, Y + H + 2), f"{x['n']} {x['nome'][:22]} {x['faces'] // 1000}k", fill="black", font=fonte)
    img.save(os.path.join(D, f"folha_br_{k // 48}.jpg"), quality=85)
print(len(f), "filtrados;", (len(f) + 47) // 48, "folhas")
