# Item 9 — monta a lista do que o aplicador apaga (lei: substituído = apagado). Lê orfas.json (orfas.py).
#  1) cópias por célula SEM uso (só cenas _Recovery, lixo de queda do editor): branca #39/#40, amarela #40/#41, Parque #21
#  2) cópias por célula das faixas velhas Bairro_* (os objetos de origem saem da ReeloCity; os setores largam ao regerar)
#  3) as 4 malhas Recortes/Bairro_* — só se nenhuma cena/prefab fora de Gerado/_Recovery usar o guid (além da ReeloCity)
import os, re, json, glob
AQUI = os.path.dirname(os.path.abspath(__file__))
A = r"D:\Pipa Verse\Pipa-Verse\PipaVerse-Unity63\Assets"
d = json.load(open(os.path.join(AQUI, "orfas.json"), encoding="utf-8"))["arquivos"]
sai = []; motivo = {}
for g_, v in d.items():
    f = v["arq"]; cenas = [c for c in v["cenas"] if not c.startswith("_Recovery")]
    velha = any(k in f for k in ("Bairro_Arena_Mobiliario_Faixas_pedestre", "Bairro_Parque_Faixas_pedestres", "Bairro_Praca_Sinalizacao_horizontal", "Bairro_Centro_Faixas_pedestre_001"))
    if velha or not cenas:
        sai.append("Assets/PipaVerse/Gerado/PisosCelula/" + f); motivo[f] = "faixa velha Bairro_*" if velha else "órfã"
REC = {"87643a2d1080fe2418aee2023e77fc63": "Bairro_Arena_Mobiliario_Faixas_pedestre", "0f284d5ac7b42824db2a29ea6876b9ea": "Bairro_Centro_Faixas_pedestre_001",
       "80eb85c2ee6dbe94c902200308f9181c": "Bairro_Parque_Faixas_pedestres", "4fea52974e221d54892a75eee5141fab": "Bairro_Praca_Sinalizacao_horizontal"}
uso = {k: [] for k in REC}
rx = re.compile(rb"guid: ([0-9a-f]{32})")
for c in glob.glob(os.path.join(A, "**", "*.unity"), recursive=True) + glob.glob(os.path.join(A, "**", "*.prefab"), recursive=True) + glob.glob(os.path.join(A, "**", "*.asset"), recursive=True):
    rel = os.path.relpath(c, A)
    if rel.startswith("_Recovery") or "PisosCelula" in rel or os.path.getsize(c) > 400_000_000: continue
    try: dados = open(c, "rb").read()
    except OSError: continue
    if b"guid:" not in dados: continue
    for gq in set(rx.findall(dados)):
        if gq.decode() in uso: uso[gq.decode()].append(rel)
rel_txt = []
for k, nome in REC.items():
    fora = [u for u in uso[k] if not (u.startswith(os.path.join("PipaVerse", "Gerado")) or u == os.path.join("PipaVerse", "Cenas", "ReeloCity.unity"))]
    rel_txt.append("%s: usado em %s | fora da ReeloCity/Gerado: %s" % (nome, uso[k], fora))
    if not fora: sai.append("Assets/PipaVerse/Cenario/ReeloCity/Recortes/%s.asset" % nome)
print("\n".join(rel_txt))
from collections import Counter
print("apagar:", len(sai), Counter(motivo.values()))
open(os.path.join(AQUI, "lista_apagar.txt"), "w", encoding="utf-8").write("\n".join(sai) + "\n")
open(os.path.join(AQUI, "lista_apagar_uso.txt"), "w", encoding="utf-8").write("\n".join(rel_txt) + "\n")
