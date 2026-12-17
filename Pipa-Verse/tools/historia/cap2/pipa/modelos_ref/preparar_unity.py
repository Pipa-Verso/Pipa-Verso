# 28/10/2026: prepara as 49 pipas aprovadas para o Unity (Python comum). Grava em cenarios/pipa_realista/modelos_ref/unity:
#  tex/<nome>_cor.png (1024 no lado maior) e tex/<nome>_normal.png (normal do material ladrilhada no tamanho real da pipa:
#  seda = amassado do papel aprovado, plástico = vincos do plástico aprovado, nylon = trama ripstop 5 mm) e catalogo.json
#  (nome na loja, preço pela complexidade, material, medidas, cores da rabiola em voo).
# Preço (Reelo Coins) = base do material + cores + caudas/enfeites + detalhe da malha + tamanho + estampa desenhada; de 50 em 50.
import json, os, math, shutil, sys
import numpy as np
from PIL import Image

AQUI = os.path.dirname(os.path.abspath(__file__))
RAIZ = "D:/Pipa Verse/Pipa-Verse"
EXP = RAIZ + "/cenarios/pipa_realista/modelos_ref/export"
SAI = RAIZ + "/cenarios/pipa_realista/modelos_ref/unity"
os.makedirs(SAI + "/tex", exist_ok=True); os.makedirs(SAI + "/glb", exist_ok=True)
ORDEM = [l for l in open(AQUI + "/ordem.txt", encoding="utf-8").read().split("\n") if l.strip()]
sys.path.insert(0, AQUI)
src = open(AQUI + "/extrair.py", encoding="utf-8").read().split("# ------------------------------------------------------------------ utilidades")[0]
G = {"__file__": AQUI + "/extrair.py"}; exec(src, G); P = G["P"]
REL = json.load(open(EXP + "/relatorio.json", encoding="utf-8"))

NOMES = {
 "Leao": "Delta Leão", "Cachorro": "Delta Cachorro", "Tubarao": "Delta Tubarão", "Aguia": "Delta Águia", "Sorriso": "Delta Sorriso",
 "Sereia": "Delta Sereia", "Tigre": "Delta Tigre", "Cobra": "Delta Cobra", "Delta_verde": "Delta Prisma Verde", "Delta_azul": "Delta Prisma Azul",
 "Delta_vermelho": "Delta Prisma Vermelha", "Raia_estrela_laranja": "Quadrada Estrela Laranja", "Raia_raios_rosa": "Quadrada Raios Rosa",
 "Raia_faixas_azul": "Quadrada Faixas Azul", "Raia_chevron": "Quadrada Chevron", "Raia_cruz_azul": "Quadrada Cruz Azul", "Raia_estrela_roxa": "Quadrada Estrela Roxa",
 "Arco_arco_iris": "Arco Arco-íris", "Losango_chevron": "Losango Chevron", "Losango_quatro": "Losango Quatro Cores", "Cupula_roxa": "Cúpula Roxa",
 "Andorinha": "Andorinha", "Losango_cauda": "Losango de Fitas", "Borboleta": "Borboleta", "Peixe_delta": "Peixe Delta", "Losango_listrado": "Losango Listrado",
 "Losango_arco_iris": "Losango Arco-íris", "Passaro": "Pássaro", "Arco_xadrez": "Arco Xadrez", "Peixe_redondo": "Peixe Redondo", "Arco_verde": "Arco Verde",
 "Patang": "Patang Indiana", "Delta_arco_iris": "Delta Arco-íris com Biruta", "Andorinha_arco_iris": "Andorinha Arco-íris",
 "Borboleta_arco_iris": "Borboleta Arco-íris", "Delta_cauda_longa": "Delta Cauda Longa", "Losango_degrade": "Losango Degradê", "Libelula": "Libélula",
 "Delta_fitas": "Delta de Fitas", "Plastico_rosa_preto": "Plástico Rosa e Preta", "Plastico_azul": "Plástico Azul", "Plastico_amarelo_preto": "Plástico Amarela e Preta",
 "Plastico_verde_preto": "Plástico Verde e Preta", "Plastico_rosa": "Plástico Rosa", "Plastico_amarelo": "Plástico Amarela", "Plastico_laranja": "Plástico Laranja",
 "Plastico_preto_laranja": "Plástico Preta e Laranja", "Plastico_azul_escuro": "Plástico Azul Escura", "Plastico_azul_laranja": "Plástico Azul e Laranja",
}
DESC = {"seda": "Papel de seda e varetas de bambu, linha na borda e aba colada por trás. Não é impermeável.",
        "plastico": "Plástico liso com fita na borda, varetas de bambu e rabiola de sacola. Impermeável: dá para empinar na chuva.",
        "nylon": "Nylon ripstop com varetas de fibra e bainha costurada. Impermeável: dá para empinar na chuva."}
MATERIAL = {"seda": "Papel", "plastico": "Plastico", "nylon": "Tecido"}
ESTAMPADAS = {"Leao", "Cachorro", "Tubarao", "Aguia", "Sorriso", "Sereia", "Tigre", "Cobra"}

def normal_lad(tile, larg_m, alt_m, tile_m, W, H):
    """Normal do material ladrilhada no tamanho real (tile_m = metros que um ladrilho cobre)."""
    t = np.asarray(Image.open(tile).convert("RGB")).astype(np.float32) / 255
    th, tw = t.shape[:2]
    u = (np.arange(W) + 0.5) / W * larg_m / tile_m[0]; v = (np.arange(H) + 0.5) / H * alt_m / tile_m[1]
    xi = ((u % 1) * tw).astype(int) % tw; yi = ((v % 1) * th).astype(int) % th
    return t[yi[:, None], xi[None, :]]

TILES = {"seda": (RAIZ + "/cenarios/pipa_realista/tex_APROVADO_2026-10-17/papel_normal.png", (0.54, 0.64)),
         "plastico": (RAIZ + "/cenarios/pipa_realista/tex_impermeavel_APROVADO_2026-10-18/plastico_normal_classica.png", (0.54, 0.64)),
         "nylon": (RAIZ + "/cenarios/pipa_realista/modelos_ref/tex/nylon_normal.png", (0.05, 0.05))}
HEX = lambda c: "#%02X%02X%02X" % tuple(int(max(0, min(1, v)) * 255) for v in c)

cat = []
for nome in ORDEM:
    d = json.load(open(AQUI + f"/forma/{nome}.json", encoding="utf-8")); p = P[nome]; mat = d["material"]
    # textura de cor: 1024 no lado maior (densidade ~600–2000 px/m)
    im = Image.open(d["tex"]).convert("RGB"); w, h = im.size; s = 1024 / max(w, h)
    im = im.resize((max(4, int(w * s)), max(4, int(h * s))), Image.LANCZOS); im.save(f"{SAI}/tex/{nome}_cor.png")
    uv = d["uv"]; W, H = im.size
    if mat == "nylon": W2, H2 = W, H
    else: W2, H2 = W, H
    nrm = normal_lad(TILES[mat][0], uv["sx"], uv["sz"], TILES[mat][1], W2, H2)
    Image.fromarray((nrm * 255 + 0.5).astype(np.uint8)).save(f"{SAI}/tex/{nome}_normal.png")
    # complexidade → preço
    caudas = d["caudas"]; n_fitas = sum(len(c["cores"]) if c["tipo"] == "fitas" else 1 for c in caudas)
    n_lacos = sum(len(c.get("lacos", [])) for c in caudas) + len(d.get("lacos", [])) + len(d.get("bolas", []))
    tris = REL[nome]["tris"]["LOD0"]
    preco = {"plastico": 500, "seda": 800, "nylon": 1200}[mat]
    preco += 70 * p["k"] + 110 * n_fitas + 45 * n_lacos + tris / 1000 * 6 + 900 * max(0, d["largura"] - 0.6)
    if nome in ESTAMPADAS: preco += 900
    if p["arm"] == "delta_prisma": preco += 600
    preco = int(round(min(6000, max(600, preco)) / 50) * 50)
    # 18/11/2026 (T5, Eduardo: "a pipa, 3 mil e pouco ... eu começo com esse valor [450 RC]"): preço de loja = 25% da complexidade
    preco = int(round(preco * 0.25 / 10) * 10)
    # rabiola em voo (física): as cores da cauda do modelo; sem cauda = sem rabiola
    cores_c = [d["cores"][c] for ca in caudas for c in ca["cores"]][:2]
    if len(cores_c) == 1: cores_c = cores_c * 2
    cat.append(dict(id="pipa_modelo_" + nome.lower(), modelo=nome, nome=NOMES[nome], preco=preco, material=MATERIAL[mat], tipoVela=mat,
                    descricao=DESC[mat], largura=d["largura"], altura=round(d["altura"], 4), cauda=bool(caudas),
                    corA=HEX(cores_c[0]) if cores_c else "#FFFFFF", corB=HEX(cores_c[1]) if cores_c else "#FFFFFF",
                    referencia=d["ref"]))
    for k in range(3): shutil.copy(f"{EXP}/{nome}_LOD{k}.glb", f"{SAI}/glb/{nome}_LOD{k}.glb")
for f in os.listdir(EXP + "/tex"): shutil.copy(f"{EXP}/tex/{f}", f"{SAI}/tex/{f}")
shutil.copy(EXP + "/materiais.json", SAI + "/materiais.json")
json.dump({"pipas": cat}, open(SAI + "/catalogo.json", "w", encoding="utf-8"), ensure_ascii=False, indent=1)
for c in sorted(cat, key=lambda c: c["preco"]): print(f'{c["preco"]:5d}  {c["nome"]}')
print(len(cat), "pipas; preço de", min(c["preco"] for c in cat), "a", max(c["preco"] for c in cat))
