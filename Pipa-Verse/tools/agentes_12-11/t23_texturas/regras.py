# t23 — regras PBR (metálico/rugosidade) -> lista.txt (caminho \t tipo \t metálico \t rugosidade \t tirarMapaMR \t motivo)
# Fonte única dos valores: o t23_materiais.cs (aplicar/desfazer) e o t23_prova.cs leem lista.txt.
# Valores físicos: reboco/concreto 0,85-0,9; telha 0,7; madeira 0,6-0,75; cerâmica/azulejo 0,4; mármore/granito polido 0,3;
# ferro/aço PINTADO = dielétrico (metálico 0) 0,55-0,6; esquadria pintada 0,45; metal de verdade continua metálico, só menos liso (0,45).
# Campo vazio = não mexe naquele valor. tirarMapaMR=1: tira o metallicRoughnessTexture (o mapa tinha G~0,39 = liso 0,6 e B~1 = metálico;
# sem ele o shader do glTFast usa branco e os fatores valem direto).
import os, re, io
A = r"D:\Pipa Verse\Pipa-Verse\PipaVerse-Unity63\Assets"
C = "PipaVerse/Cenario/"
R = []  # (pasta relativa a Assets, regex do nome, met, rough, tirarMR, motivo)
def r(p, n, met, rough, tira, mot): R.append((C + p, n, met, rough, tira, mot))
# A) os do vídeo: prédios gerados do Centro (45 Predio_Q* "Reais" + 12 T31) — com grade, porta de enrolar, esquadria e ar-condicionado
for p in ("ReeloCity/PrediosCentro/Reais/Comprimido", "ReeloCity/PrediosCentro/T31/Comprimido"):
    r(p, r"Grade_ferro_compr", 0, 0.60, 1, "grade de ferro pintada (era metálico 0,7 liso 0,6 = cromada)")
    r(p, r"Porta_aco_compr", 0, 0.55, 1, "porta de enrolar de aço pintada (era metálico 0,8 liso 0,6)")
    r(p, r"Aluminio_compr", 0, 0.45, 1, "esquadria pintada (era metálico 0,8 liso 0,6)")
    r(p, r"Caixa_fibra_azul_compr", 0, 0.50, 0, "caixa de água de fibra ao sol (liso 0,65)")
r("ReeloCity/PrediosCentro/T31/Comprimido", r"Faixa_T31_(7|11)_compr", 0, 0.80, 1, "faixa/platibanda pintada (metálico 0,3 vindo do mapa metal_pintado)")
# B) os iguais: casas de favela da Laje Nova (CasaFavela_A..D)
for x in "ABCD":
    p = "CasasFavelaLN/Comprimido/CasaFavela_" + x
    r(p, r"CF_Ferro_grade_compr", 0, 0.60, 1, "grade de ferro pintada (era metálico 0,8 liso 0,96 = espelho)")
    r(p, r"CF_Aco_porta_compr", 0, 0.55, 1, "porta de aço pintada (era metálico 0,7)")
    r(p, r"CF_Metal_pintado_compr", 0, 0.60, 1, "metal pintado (era metálico 0,6)")
    r(p, r"CF_Vergalhao_compr", 0, 0.80, 1, "vergalhão enferrujado (era metálico 0,7 liso 0,96)")
    r(p, r"steel_001_compr", None, 0.45, 0, "caixilho branco pintado (liso 0,85)")
    r(p, r"metal_blanco_compr", 0, 0.45, 0, "metal branco pintado (liso 0,8)")
    r(p, r"Material_36_003_compr", None, 0.50, 0, "peça branca lisa demais (liso 0,85)")
    r(p, r"04___Default_003_compr", None, 0.50, 0, "peça escura lisa demais (liso 0,77)")
# fachada da mecânica e garagem (mesmo defeito: portão de aço cromado)
p = "Casa/Comprimido/Fachada_G131"
r(p, r"Portao_Aco_compr", 0, 0.55, 0, "portão de aço pintado (era metálico 0,8 liso 0,65)")
r(p, r"Portao_Trilho_compr", 0, 0.55, 0, "trilho pintado (era metálico 0,6)")
r(p, r"Aluminio_toldo_compr", None, 0.50, 0, "toldo de alumínio (metal de verdade): só menos liso (0,65 -> 0,5)")
r(p, r"steel_001_compr", None, 0.45, 0, "caixilho branco pintado (liso 0,85)")
r(p, r"Material_36_003_compr", None, 0.50, 0, "peça branca lisa demais (liso 0,85)")
r(p, r"04___Default_003_compr", None, 0.50, 0, "peça escura lisa demais (liso 0,77)")
r("Casa/Comprimido/Casa_G129", r"Garagem_Portao_compr", 0, 0.55, 0, "portão da garagem de aço pintado (era metálico 0,85 liso 0,62)")
# casas novas
r("CasasNovas/Comprimido/Praca_Casa2", r"Material_0(0[7-9]|1[0-3])_compr", 0, 0.70, 1, "TELHADO de telha (era metálico 0,89 liso 0,94 = telhado cromado)")
r("CasasNovas/Comprimido/Galpao", r"plywood_compr", None, 0.75, 1, "compensado (liso 0,93)")
r("CasasNovas/Comprimido/Galpao", r"roof_compr", None, 0.85, 1, "telhado do galpão (liso 0,91)")
r("CasasNovas/Comprimido/Galpao", r"graffitiwall_compr", None, 0.85, 1, "muro grafitado (liso 0,63)")
for p in ("CasasNovas/Comprimido/Predio1", "ReeloCity/PrediosCentro/Comprimido/libertad_-_edificio_c"):
    r(p, r"Estuco___Blanco_Rugoso_compr", None, 0.90, 1, "estuque RUGOSO (estava liso 0,82)")
    r(p, r"Pintura__Gris_Oscuro_compr", None, 0.85, 1, "pintura de parede (liso 0,82)")
    r(p, r"Cubierta___Hoja_Corrugada_gris_oscuro_compr", 0, 0.50, 0, "telha ondulada pintada (liso 0,68)")
# prédios do Sketchfab do Centro
p = "ReeloCity/PrediosCentro/Comprimido/167_a_bim_solution_residential_building_mode"
r(p, r"slab_1_compr", 0, 0.85, 0, "laje de concreto (era metálico 0,71 liso 0,84)")
r(p, r"LANDSCAPE_compr", 0, 0.90, 0, "jardim (era metálico 0,69)")
p = "ReeloCity/PrediosCentro/Comprimido/70_commercial_building"
r(p, r"MainColumn_compr", 0, 0.60, 0, "pilar pintado (era metálico 0,6 liso 0,85)")
r(p, r"Material_25_compr", 0, 0.60, 0, "acabamento branco (era metálico 0,42 liso 0,74)")
# (coordenador: sem vitrine/vidro/interior) r(p, r"Material_26_compr", 0, None, 0, "vidro azul: vidro não é metal (era metálico 1); lisura de vidro mantida")
p = "ReeloCity/PrediosCentro/Comprimido/117_kelowna_3d_residential_tower_demo_okn3d"
# (coordenador: sem vitrine/vidro/interior) r(p, r"Plastic_compr", 0, 0.50, 0, "plástico (era metálico 1)")
# (coordenador: sem vitrine/vidro/interior) r(p, r"Table_compr", 0, 0.50, 0, "mesa (era metálico 1 liso 0,77)")
r(p, r"Material_002_compr", 0, 0.60, 0, "peça cinza pintada (era metálico 0,63)")
# (coordenador: sem vitrine/vidro/interior) r(p, r"ChairWhite_compr", None, 0.50, 0, "cadeira branca (liso 0,85)")
r(p, r"Frame_compr", None, 0.50, 0, "caixilho de alumínio (metal de verdade): só menos liso (0,65 -> 0,5)")
p = "ReeloCity/PrediosCentro/Comprimido/203_genipabu_build"
r(p, r"Roofing_Tile_Spanish_compr", 0, 0.70, 0, "telha colonial (era metálico 0,51 liso 0,7)")
r(p, r"Metal_Painted_Bumpy_Blue_5cm_compr", 0, 0.50, 0, "chapa PINTADA azul (era metálico 1 liso 0,84)")
# (coordenador: sem vitrine/vidro/interior) r(p, r"CoolGray4_compr", 0, None, 0, "vidro: não é metal (era metálico 0,61); lisura de vidro mantida")
r(p, r"(FrontColor|Color_000_6|Color_006|Mat_3|material_48|material_64)_compr", 0, 0.60, 0, "superfície pintada (era metálica/lisa)")
r(p, r"(metal|rvs4|Metal_Aluminum_Anodized_4|Metal_Corrogated_Shiny_11|Metal_Corrogated_Shiny_2_1|Metal_Corrogated_Shiny_3)_compr", None, 0.45, 0, "metal de verdade: só menos liso (0,9 -> 0,55)")
r(p, r"Tile_Navy_compr", 0, 0.30, 0, "pastilha de vidro (era metálico 0,81)")
# (coordenador: sem vitrine/vidro/interior) r(p, r"(Tile_Ceramic_Natural|ceramica_branca_grande|placas_brancas|placas_vermelhas)_compr", 0, 0.40, 0, "cerâmica esmaltada (liso 0,85-0,93)")
# (coordenador: sem vitrine/vidro/interior) r(p, r"PISO_PISCINA_compr", 0, 0.50, 0, "piso da piscina")
# (coordenador: sem vitrine/vidro/interior) r(p, r"(Wood__Floor|Wood__Floor_1|material_65)_compr", 0, 0.60, 0, "madeira (liso 0,72-0,93)")
# (coordenador: sem vitrine/vidro/interior) r(p, r"(Carrera_Marble_1|SAO_GABRIEL)_compr", 0, 0.30, 0, "mármore/granito polido (era metálico 0,3-0,45)")
p = "ReeloCity/PrediosCentro/Comprimido/B75_one_facade_building"
r(p, r"(Metal|Metal_2|Metal_3)_compr", None, 0.45, 0, "metal de verdade: só menos liso (0,98 = espelho -> 0,55)")
r(p, r"Aluminio_estriado_2_compr", None, 0.50, 0, "alumínio estriado: só menos liso")
p = "ReeloCity/PrediosCentro/Comprimido/B58_apartamento_residencial"
r(p, r"(arbusto|Material__25|Material__27)_compr", 0, 0.80, 0, "vegetação (era METÁLICA 0,5-1)")
p = "ReeloCity/PrediosCentro/Comprimido/residencial_a_beira-mar"
r(p, r"Material3_compr", 0, 0.50, 0, "painel azul pintado (era metálico 1 liso 0,72)")
# (coordenador: sem vitrine/vidro/interior) r(p, r"Material11_compr", 0, None, 0, "vidro: não é metal (era metálico 0,89)")
# URP: ferro pintado não é metal
for f in ("ReeloCity/Materiais/ferro", "ReeloCity/Materiais/Metal_preto", "ReeloCity/Materiais/Metal_preto.001",
          "ReeloCity/Materiais/tri_metal_pintado_2a2d31_1_1_n", "ReeloCity/Materiais/Metal_grade", "ReeloCity/Materiais/grade_azul",
          "EscadasFerro/ferro_escada"):
    d, n = f.rsplit("/", 1); r(d, re.escape(n), 0, None, 0, "ferro pintado = dielétrico (era metálico 0,4-0,8); lisura 0,3 mantida")

linhas = []; vistos = set()
for pasta, rx, met, rough, tira, mot in R:
    base = os.path.join(A, pasta.replace("/", os.sep)); achou = 0
    for d, _, fs in os.walk(base):
        for f in sorted(fs):
            if f.endswith(".mat") and re.fullmatch(rx, f[:-4]):
                rel = "Assets/" + os.path.relpath(os.path.join(d, f), A).replace(os.sep, "/")
                if rel in vistos: continue
                vistos.add(rel); achou += 1
                t = io.open(os.path.join(d, f), encoding="utf-8").read()
                tipo = "gltf" if "metallicFactor" in t else "urp"
                linhas.append("\t".join([rel, tipo, "" if met is None else str(met), "" if rough is None else str(rough), str(tira), mot]))
    if not achou: print("NENHUM:", pasta, rx)
io.open(os.path.join(os.path.dirname(os.path.abspath(__file__)), "lista.txt"), "w", encoding="utf-8", newline="\n").write("\n".join(linhas) + "\n")
print(len(linhas), "materiais")
