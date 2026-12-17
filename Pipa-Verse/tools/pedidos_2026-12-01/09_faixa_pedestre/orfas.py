# Item 9 — SÓ LEITURA. Para as cópias por célula (Gerado/PisosCelula) das malhas de sinalização e das faixas velhas Bairro_*,
# diz quais são usadas por alguma cena (setores, ReeloCity, cópia gerada) e quais são órfãs. Saída: orfas.json / orfas.txt
import os, re, json, glob
A = r"D:\Pipa Verse\Pipa-Verse\PipaVerse-Unity63\Assets"
PC = os.path.join(A, "PipaVerse", "Gerado", "PisosCelula")
CHAVES = ("R1_MalhaViaria_Sinalizacao_branca", "R1_MalhaViaria_Sinalizacao_amarela", "Bairro_Arena_Mobiliario_Faixas_pedestre",
          "Bairro_Parque_Faixas_pedestres", "Bairro_Praca_Sinalizacao_horizontal", "Bairro_Centro_Faixas_pedestre_001")
arqs = {}
for f in os.listdir(PC):
    if not f.endswith(".asset") or not any(k in f for k in CHAVES): continue
    meta = open(os.path.join(PC, f + ".meta"), encoding="utf-8").read()
    arqs[re.search(r"guid: ([0-9a-f]{32})", meta).group(1)] = f
print("cópias por célula dessas malhas:", len(arqs))
cenas = glob.glob(os.path.join(A, "**", "*.unity"), recursive=True)
usado = {}
rx = re.compile(rb"guid: ([0-9a-f]{32})")
for c in cenas:
    try: dados = open(c, "rb").read()
    except OSError: continue
    for gq in set(rx.findall(dados)):
        g_ = gq.decode()
        if g_ in arqs: usado.setdefault(g_, []).append(os.path.relpath(c, A))
grupos = {}
for g_, f in arqs.items():
    k = next(k for k in CHAVES if k in f); suf = re.search(r"_(\d+)(_col)?\.asset$", f)
    chave = "%s #%s%s" % (k, suf.group(1), suf.group(2) or "")
    d = grupos.setdefault(chave, {"usadas": 0, "orfas": 0, "cenas": set()})
    if g_ in usado: d["usadas"] += 1; d["cenas"].update(usado[g_])
    else: d["orfas"] += 1
linhas = ["%-60s usadas %4d  órfãs %4d  (cenas: %d)" % (k, v["usadas"], v["orfas"], len(v["cenas"])) for k, v in sorted(grupos.items())]
print("\n".join(linhas))
open(os.path.join(os.path.dirname(__file__), "orfas.txt"), "w", encoding="utf-8").write("\n".join(linhas) + "\n")
json.dump({"arquivos": {g_: {"arq": f, "cenas": usado.get(g_, [])} for g_, f in arqs.items()}}, open(os.path.join(os.path.dirname(__file__), "orfas.json"), "w", encoding="utf-8"), indent=0, ensure_ascii=False)
