# O12E — Materiais metálicos/espelhados (12/11/2026)

Pedido do Eduardo: "um monte de textura metálica, espelhada". Base: `auditoria_texturas_materiais_sombras.md` §2.1 e ganhos 5, 6 e 9.
Escopo: **só arquivos `.mat`** (nenhuma cena, malha, textura ou shader alterado). Sem build.

## RESULTADO (13/11, 12:25) — APLICADO e fotografado no Play (antes/depois)
Trava passada pelo coordenador às 11:58; solta às 12:25. Editor D3D11; Play pelos setores gerados. Cena `ReeloCity.unity` NÃO gravada.
Save: o do Eduardo copiado (md5 5e2f9d40…) → save de teste + `sem_gravar` nos dois Plays → devolvido; `cmp` igual, md5 5e2f9d401ff689a8586e90df1911060b
(e `jogador.json.bak` intacto, 62928e1b…). Sem build.

**O que mudou no disco** (`tools/agentes_2026-11-12/o12e_materiais/o12e_lista_aplicar.tsv`): **389 `.mat`** — 62 com valores físicos novos
(postes/ferragem/luminária/porcelana/trafo/cabos, `Material_23` das casas favela, telhados e fachadas de prédios do Centro etc.) e 327 URP/Lit
ásperos com Environment Reflections e Specular Highlights desligados (palavras-chave `_ENVIRONMENTREFLECTIONS_OFF`/`_SPECULARHIGHLIGHTS_OFF`).
Na cena atual eles somam **362 materiais em uso, 20.189 slots**. Cópia de cada `.mat`/`.meta` antes da edição:
`tools/agentes_2026-11-12/o12e_materiais_antes/` (389). Reimportados só esses 389 `.mat` (`o12e_reimportar.cs`, sem carregar textura em lote).
`o12e_aplicar.py conferir` = 389 ok; leitura no editor confere (ex. `EN_Aco_Galvanizado` metal 0,7 / rugosidade 0,65; `Pedra_bege` reflexo e brilho
desligados). Compilação: **errors 0**.

**NÃO apliquei 136 da lista** (`o12e_lista_pulados_outro_agente.tsv`): esses `.mat` já tinham sido **corrigidos por outra sessão hoje às 08:50**
(sem cópia em nenhuma pasta `*_antes`, autor não identificado), com valores parecidos com os meus. Exemplos: 203 `Metal_Painted_Bumpy_Blue`
metal 0 / lisura 0,5; favela `CF_Ferro_grade` metal 0 / 0,4 (mapa tirado); `Metal_preto*` metal 0; `Caixa_fibra_azul` 0,5; `Praca_Casa2` telhas 0 / 0,3.
Não sobrescrevi para não desfazer o trabalho de outra pessoa. Se o Eduardo quiser os meus valores (mais foscos), é só rodar
`o12e_aplicar.py aplicar o12e_lista_pulados_outro_agente.tsv` (faz cópia antes).

**Painel do 203 e casa da praça:** o prédio 203 original e as `Praca_Casa1` **não estão mais na cena** (0 slots de `Metal_Painted_Bumpy_Blue`,
`FrontColor` e `Wall_001` na `ReeloCity.unity`): foram trocados pelo low poly (`LP_203_genipabu_build_*`, tarefa o12g) e pelas casas novas (o12i).
Por isso não há foto do painel cinza fosco — o material está corrigido no disco (pela outra sessão), mas não aparece no jogo. Os materiais `LP_*`
são do o12g (não mexi). No lugar, fotografei a rua do Centro e a Praça do Vento.

**Fotos** (11h, câmera do jogo olhando para o sol para pegar reflexo rasante; menu "Bem-vindo de volta", diálogos e cartão "Clique para jogar"
escondidos; espera dos setores após teleporte). Antes em cima, depois embaixo:
`tools/agentes_2026-11-12/o12e_materiais/fotos/lado_a_lado_{postes_20m,postes_10m,postes_vila_18m,postes_vila_9m,favela_35m,favela_15m,centro_rua,praca_vento}.png`
(cópias em `production/qa/evidence/o12e_materiais_*.png`). Avulsas: `fotos/antes_*.png`, `fotos/depois_*.png`; pontos em `pontos.txt`; logs `prova_antes.txt`, `prova_depois.txt`.
O que se vê: a diferença é **sutil** de dia (postes e cabos menos prateados, calçadas/pedras sem o brilho de céu em ângulo rasante). O relógio do
HUD difere alguns minutos entre as duas fotos do mesmo ponto (a hora anda depois de fixada em 11h); a luz é praticamente a mesma.
Fotos da rodada 1 (alvos errados: LOD juntado do setor, telhado) ficaram em `fotos/rodada1_descartada/` — inválidas.

**Números (UnityStats no quadro da foto; dois Plays diferentes, então tomar como indicação, não medida fina):**

| ponto | batches antes → depois | setpass antes → depois | triângulos antes → depois |
|---|---|---|---|
| postes_20m | 1953 → 2016 | 237 → 176 | 2.241.281 → 2.390.713 |
| postes_10m | 1956 → 1837 | 264 → 166 | 2.396.862 → 2.337.462 |
| favela_35m | 4599 → 4602 | 296 → 261 | 4.744.527 → 4.647.180 |
| favela_15m | 3765 → 3765 | 355 → 295 | 5.058.698 → 4.853.278 |
| postes_vila_18m | 3121 → 3135 | 198 → 198 | 2.624.857 → 2.663.812 |
| postes_vila_9m | 3648 → 3667 | 196 → 200 | 2.338.312 → 2.355.217 |
| centro_rua | 2088 → 1985 | 263 → 179 | 1.693.339 → 1.490.657 |
| praca_vento | 1308 → 1403 | 132 → 146 | 1.127.025 → 1.248.683 |

Setpass caiu nos pontos do Centro e dos postes (237→176, 264→166, 263→179) e na favela (296→261, 355→295): coerente com menos variantes de
shader (reflexo/brilho desligados), mas precisa de medição repetida no `-pc-fraco` para virar número oficial. Batches e triângulos variam com o
streaming (±5%), não com material.

**Desfazer:** `python tools/agentes_2026-11-12/o12e_materiais/o12e_aplicar.py desfazer o12e_lista_aplicar.tsv` + `tools/ue/rs/o12e_reimportar.cs`.

**Scripts:** `tools/ue/rs/o12e_prova.cs` (fotos antes/depois por `modo.txt`), `o12e_reimportar.cs`, `o12e_ler.cs`, `o12e_postes.cs`, `o12e_achar.cs`.

## Histórico 12/11
Lista feita em 12/11; o Unity não ficou livre nesse dia (fila de travas e falta de memória na máquina).

## Como foi feito
- Leitura de todos os `.mat` do projeto (4.057; fora Genies/_Recovery) e das referências a eles em `ReeloCity.unity` (slots = nº de
  vezes que o GUID do material aparece nos renderers da cena) e nos `.prefab`. Escopo do cenário da cidade: `Cenario/ReeloCity`,
  `Cenario/Casa`, `Cenario/CasasFavelaLN`, `Cenario/RedeEletrica`, `Cenario/CasasNovas`, `Cenario/Hall`, `Cenario/Vila`,
  `Cenario/MapaBlender`, `Cenario/EscadasFerro`.
- Critério "brilha de verdade": sem mapa de metal/rugosidade com lisura > 0,6 ou metal > 0,3; ou glTF **com** mapa cujo efeito
  (fator × média do mapa, medida na imagem) passa disso **e** o mapa é praticamente constante (desvio G ≤ 0,05 e B ≤ 0,15) — nesse caso o
  mapa é trocado pela constante equivalente ao valor físico (perde-se zero detalhe: o mapa era uma cor lisa).
- Valores físicos (PBR) por tipo de superfície (metal / lisura): reboco, pintura de parede, concreto 0 / 0,25 · telha 0 / 0,25 ·
  madeira 0 / 0,30 · cerâmica/azulejo/placas 0 / 0,45 · mármore/granito polido 0 / 0,50 · porcelana vidrada 0 / 0,55 · plástico 0 / 0,40 ·
  tecido 0 / 0,10 · vegetação 0 / 0,20 · **metal pintado (grade, portão pintado, corrimão, carcaça de luminária, trafo) 0 / 0,35** ·
  **aço galvanizado fosco (poste, ferragem, portão de aço) 0,7 / 0,35** · cabo de alumínio envelhecido 0,6 / 0,30 · metal nu
  (alumínio, inox, telha metálica) 0,8 / 0,40 · vergalhão enferrujado 0,3 / 0,20 · lente da luminária 0 / 0,60. Vidro: só tira o
  metal (vidro não é metálico), lisura fica. Nunca aumenta metal nem lisura.
- glTF shader graph: só os fatores `metallicFactor` / `roughnessFactor` (roughness = 1 − lisura); shader não convertido.
- URP/Lit claramente ásperos (opaco, sem mapa de metal/especular, fluxo Metallic, metal ≤ 0,05 e lisura ≤ 0,3, depois da troca):
  `_EnvironmentReflections` = 0 e `_SpecularHighlights` = 0 com as palavras-chave `_ENVIRONMENTREFLECTIONS_OFF` /
  `_SPECULARHIGHLIGHTS_OFF`.

## NÃO mexidos (de propósito)
- `CasasNovas/Comprimido/Praca_Casa1/*` e `CasasNovas/Materiais/Praca_Casa1_v1..v5` (paredes/piso/telhado/gradil da casa da praça):
  **são da tarefa t18 "casas bugando com a distância"** (outra sessão, `tools/ue/rs/t18cd_mat_apl.cs`, mesmos valores físicos:
  reboco rugosidade 0,85, telha 0,7, gradil metal 0 / 0,55). Não toquei para não pisar no trabalho dela.
- Lojas e Barbearia (Environment/Shops: 60 materiais brilhantes), veículos, personagens, animais, pipas, objetos de mão, Cap2
  (lanche: copo/PET/líquido são brilhantes de verdade): aprovados ou fora do cenário — anotar para o Eduardo decidir.
- URP/Lit **com** mapa de metal: o mapa manda (ex. reboco da Reelo Bikes com metallic 1,0 mas mapa 0,0); não mudam o visual.
- glTF com mapa de detalhe real (desvio alto): ex. `Predio_Q*/Aluminio`, `Grade_ferro`, `Porta_aco` (lisura 0,61, limite) e
  `CF_Metal_pintado` / `lambert37` — anotados, não alterados.
- Espelhos, vidros, lâmpadas, ouro do Hall, água do lago, carros decorativos do prédio Sanzio (tabela "mantido" abaixo).
- `06___Default_003` das casas favela (lisura 1,0 citada no estudo): é **recorte com alfa 0** (`_ALPHATEST_ON`, cor a = 0, sem
  textura) — não aparece na tela; mantido.

## Duplicatas (ganho 9)
Unificar duplicatas exige trocar o material dos renderers **na cena** (proibido nesta tarefa). Nada unificado. Exemplos anotados:
`PrediosCentro/Reais|T31/*/Caixa_fibra_azul_compr.mat` ×44 (idênticos, agora com os mesmos valores novos), `*/Aluminio_compr.mat`,
`Grade_ferro_compr.mat`, `Porta_aco_compr.mat` ×~42 cada, `CasaFavela_A..D/*` (mesmos materiais por casa), `RE_*/EN_Aco_Galvanizado`
×4. Fazer numa tarefa de cena (apontar renderers para um material só), sem mudar a tela.

## LISTA — valores antes → depois (197 materiais alterados, 16.674 slots na cena; 34 mantidos)
| material | shader | categoria | metal antes → depois | lisura antes → depois | mapa | slots na cena | situação |

|---|---|---|---|---|---|---|---|

| `Cenario/RedeEletrica/Comprimido/RE_Postes/EN_Aco_Galvanizado_compr.mat` | glTF | galvanizado | 0.90 → 0.70 | 0.62 → 0.35 | — | 1714 | alterar |

| `Cenario/RedeEletrica/Comprimido/RE_Postes/EN_Ferragem_compr.mat` | glTF | galvanizado | 0.85 → 0.70 | 0.55 → 0.35 | — | 1714 | alterar |

| `Cenario/RedeEletrica/Comprimido/RE_Postes/EN_Luminaria_Corpo_compr.mat` | glTF | metal_pintado | 0.60 → 0.00 | 0.55 → 0.35 | — | 1714 | alterar |

| `Cenario/RedeEletrica/Comprimido/RE_Postes/EN_Luminaria_Lente_compr.mat` | glTF | lente | 0.00 → 0.00 | 0.85 → 0.60 | — | 1714 | alterar |

| `Cenario/RedeEletrica/Comprimido/RE_Postes/EN_Porcelana_compr.mat` | glTF | porcelana | 0.00 → 0.00 | 0.75 → 0.55 | — | 1714 | alterar |

| `Cenario/ReeloCity/PrediosCentro/Comprimido/203_genipabu_build/Metal_Painted_Bumpy_Blue_5cm_compr.mat` | glTF | metal_pintado | 1.00 → 0.00 | 0.84 → 0.35 | — | 623 | alterar |

| `Cenario/RedeEletrica/Comprimido/RE_Ramais/Cabo_MT_aluminio_compr.mat` | glTF | cabo | 0.70 → 0.60 | 0.55 → 0.30 | — | 621 | alterar |

| `Cenario/RedeEletrica/Comprimido/RE_Fiacao/Cabo_MT_aluminio_compr.mat` | glTF | cabo | 0.70 → 0.60 | 0.55 → 0.30 | — | 515 | alterar |

| `Cenario/ReeloCity/PrediosCentro/Comprimido/203_genipabu_build/FrontColor_compr.mat` | glTF | reboco | 0.11 → 0.00 | 0.86 → 0.25 | — | 399 | alterar |

| `Cenario/ReeloCity/PrediosCentro/Comprimido/203_genipabu_build/CoolGray4_compr.mat` | glTF | vidro | 0.61 → 0.00 | 0.93 → 0.93 | — | 344 | alterar |

| `Cenario/ReeloCity/PrediosCentro/Comprimido/203_genipabu_build/Color_000_6_compr.mat` | glTF | reboco | 0.24 → 0.00 | 0.61 → 0.25 | — | 324 | alterar |

| `Cenario/CasasFavelaLN/Comprimido/CasaFavela_B/04___Default_003_compr.mat` | glTF | reboco | 0.00 → 0.00 | 0.77 → 0.25 | — | 276 | alterar |

| `Cenario/CasasFavelaLN/Comprimido/CasaFavela_B/CF_Aco_porta_compr.mat` | glTF | galvanizado | 0.70 → 0.70 | 0.59 → 0.35 | tirado (constante) | 276 | alterar |

| `Cenario/CasasFavelaLN/Comprimido/CasaFavela_B/Material_23_compr.mat` | glTF | reboco | 0.01 → 0.00 | 0.70 → 0.25 | tirado (constante) | 276 | alterar |

| `Cenario/CasasFavelaLN/Comprimido/CasaFavela_B/Material_36_003_compr.mat` | glTF | reboco | 0.00 → 0.00 | 0.85 → 0.25 | — | 276 | alterar |

| `Cenario/CasasFavelaLN/Comprimido/CasaFavela_B/metal_blanco_compr.mat` | glTF | metal_pintado | 0.17 → 0.00 | 0.80 → 0.35 | — | 276 | alterar |

| `Cenario/CasasFavelaLN/Comprimido/CasaFavela_B/steel_001_compr.mat` | glTF | metal_pintado | 0.00 → 0.00 | 0.85 → 0.35 | — | 276 | alterar |

| `Cenario/CasasFavelaLN/Comprimido/CasaFavela_D/Material_23_compr.mat` | glTF | reboco | 0.01 → 0.00 | 0.70 → 0.25 | tirado (constante) | 272 | alterar |

| `Cenario/CasasFavelaLN/Comprimido/CasaFavela_D/metal_blanco_compr.mat` | glTF | metal_pintado | 0.17 → 0.00 | 0.80 → 0.35 | — | 272 | alterar |

| `Cenario/ReeloCity/Materiais/Metal_preto.001.mat` | URP/Lit | metal_pintado | 0.60 → 0.00 | 0.30 → 0.30 | — | 259 | alterar |

| `Cenario/RedeEletrica/Comprimido/RE_Postes/EN_Trafo_compr.mat` | glTF | metal_pintado | 0.60 → 0.00 | 0.45 → 0.35 | — | 200 | alterar |

| `Cenario/ReeloCity/PrediosCentro/Comprimido/203_genipabu_build/Roofing_Tile_Spanish_compr.mat` | glTF | telha | 0.51 → 0.00 | 0.70 → 0.25 | — | 144 | alterar |

| `Cenario/CasasFavelaLN/Comprimido/CasaFavela_B/CF_Ferro_grade_compr.mat` | glTF | metal_pintado | 0.80 → 0.00 | 0.96 → 0.35 | tirado (constante) | 138 | alterar |

| `Cenario/CasasFavelaLN/Comprimido/CasaFavela_B/CF_Vergalhao_compr.mat` | glTF | ferrugem | 0.70 → 0.30 | 0.96 → 0.20 | tirado (constante) | 138 | alterar |

| `Cenario/CasasFavelaLN/Comprimido/CasaFavela_D/CF_Ferro_grade_compr.mat` | glTF | metal_pintado | 0.80 → 0.00 | 0.96 → 0.35 | tirado (constante) | 136 | alterar |

| `Cenario/ReeloCity/Materiais/Metal_preto.mat` | URP/Lit | metal_pintado | 0.50 → 0.00 | 0.30 → 0.30 | — | 110 | alterar |

| `Cenario/ReeloCity/Materiais/tri_metal_pintado_2a2d31_1_1_n.mat` | URP/Lit | metal_pintado | 0.60 → 0.00 | 0.30 → 0.30 | — | 105 | alterar |

| `Cenario/CasasFavelaLN/Comprimido/CasaFavela_A/04___Default_003_compr.mat` | glTF | reboco | 0.00 → 0.00 | 0.77 → 0.25 | — | 104 | alterar |

| `Cenario/CasasFavelaLN/Comprimido/CasaFavela_A/CF_Aco_porta_compr.mat` | glTF | galvanizado | 0.70 → 0.70 | 0.59 → 0.35 | tirado (constante) | 104 | alterar |

| `Cenario/CasasFavelaLN/Comprimido/CasaFavela_A/Material_23_compr.mat` | glTF | reboco | 0.01 → 0.00 | 0.70 → 0.25 | tirado (constante) | 104 | alterar |

| `Cenario/CasasFavelaLN/Comprimido/CasaFavela_A/Material_36_003_compr.mat` | glTF | reboco | 0.00 → 0.00 | 0.85 → 0.25 | — | 104 | alterar |

| `Cenario/CasasFavelaLN/Comprimido/CasaFavela_A/metal_blanco_compr.mat` | glTF | metal_pintado | 0.17 → 0.00 | 0.80 → 0.35 | — | 104 | alterar |

| `Cenario/CasasFavelaLN/Comprimido/CasaFavela_A/steel_001_compr.mat` | glTF | metal_pintado | 0.00 → 0.00 | 0.85 → 0.35 | — | 104 | alterar |

| `Cenario/ReeloCity/PrediosCentro/Comprimido/203_genipabu_build/Wood__Floor_1_compr.mat` | glTF | madeira | 0.17 → 0.00 | 0.72 → 0.30 | — | 92 | alterar |

| `Cenario/ReeloCity/Materiais/ferro.mat` | URP/Lit | metal_pintado | 0.60 → 0.00 | 0.30 → 0.30 | — | 80 | alterar |

| `Cenario/ReeloCity/PrediosCentro/Comprimido/203_genipabu_build/Metal_Corrogated_Shiny_3_compr.mat` | glTF | metal_nu | 1.00 → 0.80 | 0.93 → 0.40 | — | 54 | alterar |

| `Cenario/CasasFavelaLN/Comprimido/CasaFavela_A/CF_Ferro_grade_compr.mat` | glTF | metal_pintado | 0.80 → 0.00 | 0.96 → 0.35 | tirado (constante) | 52 | alterar |

| `Cenario/ReeloCity/PrediosCentro/Comprimido/B58_apartamento_residencial/arbusto_compr.mat` | glTF | vegetacao | 1.00 → 0.00 | 0.40 → 0.20 | — | 33 | alterar |

| `Cenario/ReeloCity/PrediosCentro/Comprimido/167_a_bim_solution_residential_building_mode/slab_1_compr.mat` | glTF | reboco | 0.71 → 0.00 | 0.84 → 0.25 | — | 32 | alterar |

| `Cenario/Casa/Comprimido/Casa_G129/Garagem_Portao_compr.mat` | glTF | galvanizado | 0.85 → 0.70 | 0.62 → 0.35 | — | 30 | alterar |

| `Cenario/ReeloCity/PrediosCentro/Comprimido/203_genipabu_build/Metal_Corrogated_Shiny_2_1_compr.mat` | glTF | metal_nu | 0.93 → 0.80 | 0.93 → 0.40 | — | 27 | alterar |

| `Cenario/ReeloCity/PrediosCentro/Comprimido/203_genipabu_build/metal_compr.mat` | glTF | metal_nu | 1.00 → 0.80 | 0.90 → 0.40 | — | 26 | alterar |

| `Cenario/Hall/Comprimido/Hall_Exposicao/Spot_Metal_compr.mat` | glTF | metal_nu | 1.00 → 0.80 | 0.65 → 0.40 | — | 23 | alterar |

| `Cenario/ReeloCity/Materiais/Metal_grade.mat` | URP/Lit | metal_pintado | 0.60 → 0.00 | 0.30 → 0.30 | — | 23 | alterar |

| `Cenario/CasasFavelaLN/Comprimido/CasaFavela_C/04___Default_003_compr.mat` | glTF | reboco | 0.00 → 0.00 | 0.77 → 0.25 | — | 20 | alterar |

| `Cenario/CasasFavelaLN/Comprimido/CasaFavela_C/Material_23_compr.mat` | glTF | reboco | 0.01 → 0.00 | 0.70 → 0.25 | tirado (constante) | 20 | alterar |

| `Cenario/CasasFavelaLN/Comprimido/CasaFavela_C/Material_36_003_compr.mat` | glTF | reboco | 0.00 → 0.00 | 0.85 → 0.25 | — | 20 | alterar |

| `Cenario/CasasFavelaLN/Comprimido/CasaFavela_C/metal_blanco_compr.mat` | glTF | metal_pintado | 0.17 → 0.00 | 0.80 → 0.35 | — | 20 | alterar |

| `Cenario/CasasFavelaLN/Comprimido/CasaFavela_C/steel_001_compr.mat` | glTF | metal_pintado | 0.00 → 0.00 | 0.85 → 0.35 | — | 20 | alterar |

| `Cenario/ReeloCity/PrediosCentro/Comprimido/117_kelowna_3d_residential_tower_demo_okn3d/ChairWhite_compr.mat` | glTF | plastico | 0.00 → 0.00 | 0.85 → 0.40 | — | 20 | alterar |

| `Cenario/ReeloCity/PrediosCentro/Comprimido/203_genipabu_build/material_64_compr.mat` | glTF | reboco | 0.14 → 0.00 | 0.75 → 0.25 | — | 20 | alterar |

| `Cenario/RedeEletrica/Comprimido/RE_Ramais/EN_Aco_Galvanizado_compr.mat` | glTF | galvanizado | 0.90 → 0.70 | 0.62 → 0.35 | — | 19 | alterar |

| `Cenario/ReeloCity/PrediosCentro/Comprimido/203_genipabu_build/Mat_3_compr.mat` | glTF | metal_nu | 1.00 → 0.80 | 0.90 → 0.40 | — | 18 | alterar |

| `Cenario/ReeloCity/PrediosCentro/Comprimido/203_genipabu_build/placas_brancas_compr.mat` | glTF | ceramica | 0.23 → 0.00 | 0.86 → 0.45 | — | 18 | alterar |

| `Cenario/ReeloCity/PrediosCentro/Comprimido/203_genipabu_build/placas_vermelhas_compr.mat` | glTF | ceramica | 0.24 → 0.00 | 0.93 → 0.45 | — | 16 | alterar |

| `Cenario/Casa/Comprimido/Casa_G129/Espiral_compr.mat` | glTF | metal_pintado | 1.00 → 0.00 | 0.70 → 0.35 | — | 15 | alterar |

| `Cenario/ReeloCity/PrediosCentro/Comprimido/117_kelowna_3d_residential_tower_demo_okn3d/Plastic_compr.mat` | glTF | plastico | 1.00 → 0.00 | 0.69 → 0.40 | — | 15 | alterar |

| `Cenario/ReeloCity/PrediosCentro/Comprimido/203_genipabu_build/Metal_Aluminum_Anodized_4_compr.mat` | glTF | metal_nu | 0.85 → 0.80 | 0.93 → 0.40 | — | 15 | alterar |

| `Cenario/Casa/Comprimido/Fachada_G131/Material_36_003_compr.mat` | glTF | reboco | 0.00 → 0.00 | 0.85 → 0.25 | — | 12 | alterar |

| `Cenario/ReeloCity/Materiais/Metal_cinza.mat` | URP/Lit | metal_pintado | 0.50 → 0.00 | 0.30 → 0.30 | — | 12 | alterar |

| `Cenario/ReeloCity/PrediosCentro/Comprimido/117_kelowna_3d_residential_tower_demo_okn3d/Frame_compr.mat` | glTF | metal_nu | 1.00 → 0.80 | 0.65 → 0.40 | — | 12 | alterar |

| `Cenario/ReeloCity/PrediosCentro/Comprimido/203_genipabu_build/ceramica_branca_grande_compr.mat` | glTF | ceramica | 0.41 → 0.00 | 0.93 → 0.45 | — | 12 | alterar |

| `Cenario/Vila/Comprimido/Varal_Vento/Material115051_compr.mat` | glTF | tecido | 1.00 → 0.00 | 0.40 → 0.10 | — | 12 | alterar |

| `Cenario/Casa/Comprimido/Casa_G129/Garagem_Prateleira_compr.mat` | glTF | galvanizado | 0.60 → 0.60 | 0.55 → 0.35 | — | 11 | alterar |

| `Cenario/CasasFavelaLN/Comprimido/CasaFavela_C/CF_Ferro_grade_compr.mat` | glTF | metal_pintado | 0.80 → 0.00 | 0.96 → 0.35 | tirado (constante) | 10 | alterar |

| `Cenario/ReeloCity/PrediosCentro/Comprimido/203_genipabu_build/Wood__Floor_compr.mat` | glTF | madeira | 0.30 → 0.00 | 0.93 → 0.30 | — | 10 | alterar |

| `Cenario/ReeloCity/PrediosCentro/Comprimido/83_residential_complex_modern_apartment_bui/auto_10_compr.mat` | glTF | reboco | 0.39 → 0.00 | 0.40 → 0.25 | — | 10 | alterar |

| `Cenario/ReeloCity/PrediosCentro/Comprimido/residencial_a_beira-mar/Material3_compr.mat` | glTF | metal_nu | 1.00 → 0.80 | 0.72 → 0.40 | — | 10 | alterar |

| `Cenario/ReeloCity/PrediosCentro/Comprimido/117_kelowna_3d_residential_tower_demo_okn3d/Table_compr.mat` | glTF | plastico | 1.00 → 0.00 | 0.77 → 0.40 | — | 9 | alterar |

| `Cenario/Casa/Comprimido/Fachada_G131/Portao_Trilho_compr.mat` | glTF | galvanizado | 0.60 → 0.60 | 0.55 → 0.35 | — | 8 | alterar |

| `Cenario/CasasNovas/Comprimido/Praca_Casa2/Material_007_compr.mat` | glTF | telha | 0.89 → 0.00 | 0.94 → 0.25 | tirado (constante) | 8 | alterar |

| `Cenario/CasasNovas/Comprimido/Praca_Casa2/Material_008_compr.mat` | glTF | telha | 0.89 → 0.00 | 0.94 → 0.25 | tirado (constante) | 8 | alterar |

| `Cenario/CasasNovas/Comprimido/Praca_Casa2/Material_009_compr.mat` | glTF | telha | 0.89 → 0.00 | 0.94 → 0.25 | tirado (constante) | 8 | alterar |

| `Cenario/CasasNovas/Comprimido/Praca_Casa2/Material_010_compr.mat` | glTF | telha | 0.89 → 0.00 | 0.94 → 0.25 | tirado (constante) | 8 | alterar |

| `Cenario/CasasNovas/Comprimido/Praca_Casa2/Material_011_compr.mat` | glTF | telha | 0.89 → 0.00 | 0.94 → 0.25 | tirado (constante) | 8 | alterar |

| `Cenario/CasasNovas/Comprimido/Praca_Casa2/Material_012_compr.mat` | glTF | telha | 0.89 → 0.00 | 0.94 → 0.25 | tirado (constante) | 8 | alterar |

| `Cenario/CasasNovas/Comprimido/Praca_Casa2/Material_013_compr.mat` | glTF | telha | 0.89 → 0.00 | 0.94 → 0.25 | tirado (constante) | 8 | alterar |

| `Cenario/CasasNovas/Comprimido/Praca_Casa2/Material_032_compr.mat` | glTF | pedra_polida | 0.00 → 0.00 | 0.93 → 0.50 | tirado (constante) | 8 | alterar |

| `Cenario/CasasNovas/Comprimido/Praca_Casa2/Material_033_compr.mat` | glTF | pedra_polida | 0.00 → 0.00 | 0.93 → 0.50 | tirado (constante) | 8 | alterar |

| `Cenario/CasasNovas/Comprimido/Praca_Casa2/Material_034_compr.mat` | glTF | pedra_polida | 0.00 → 0.00 | 0.93 → 0.50 | tirado (constante) | 8 | alterar |

| `Cenario/CasasNovas/Comprimido/Praca_Casa2/Material_035_compr.mat` | glTF | pedra_polida | 0.00 → 0.00 | 0.93 → 0.50 | tirado (constante) | 8 | alterar |

| `Cenario/ReeloCity/PrediosCentro/Comprimido/93_mega_moduler_apartment_building/MI_Seychelles_Beige_Marble_wfrqcjkv_2K_compr.mat` | glTF | pedra_polida | 0.00 → 0.00 | 0.79 → 0.50 | tirado (constante) | 8 | alterar |

| `Cenario/Vila/Comprimido/Sacola_Fio/Sacola_Plastica_compr.mat` | glTF | plastico | 0.00 → 0.00 | 0.75 → 0.40 | — | 8 | alterar |

| `Cenario/Casa/Comprimido/Fachada_G131/04___Default_003_compr.mat` | glTF | reboco | 0.00 → 0.00 | 0.77 → 0.25 | — | 6 | alterar |

| `Cenario/ReeloCity/PrediosCentro/Comprimido/70_commercial_building/Material_25_compr.mat` | glTF | reboco | 0.42 → 0.00 | 0.74 → 0.25 | — | 6 | alterar |

| `Cenario/ReeloCity/PrediosCentro/Comprimido/B75_one_facade_building/Metal_compr.mat` | glTF | metal_nu | 1.00 → 0.80 | 0.98 → 0.40 | — | 6 | alterar |

| `Cenario/ReeloCity/PrediosCentro/Comprimido/libertad_-_edificio_c/Pintura__Gris_Oscuro_compr.mat` | glTF | reboco | 0.00 → 0.00 | 0.82 → 0.25 | tirado (constante) | 6 | alterar |

| `Cenario/Casa/Comprimido/Casa_G129/Material_23_compr.mat` | glTF | reboco | 0.01 → 0.00 | 0.70 → 0.25 | tirado (constante) | 5 | alterar |

| `Cenario/Casa/Comprimido/Oficina_Quintal_G125/exteriorM_compr.mat` | glTF | reboco | 0.00 → 0.00 | 0.81 → 0.25 | tirado (constante) | 5 | alterar |

| `Cenario/RedeEletrica/Comprimido/RE_Linha_Transmissao/EN_Aco_Galvanizado_compr.mat` | glTF | galvanizado | 0.90 → 0.70 | 0.62 → 0.35 | — | 5 | alterar |

| `Cenario/RedeEletrica/Comprimido/RE_Subestacao/EN_Aco_Galvanizado_compr.mat` | glTF | galvanizado | 0.90 → 0.70 | 0.62 → 0.35 | — | 5 | alterar |

| `Cenario/ReeloCity/PrediosCentro/Comprimido/203_genipabu_build/Color_006_compr.mat` | glTF | metal_nu | 1.00 → 0.80 | 0.90 → 0.40 | — | 5 | alterar |

| `Cenario/ReeloCity/PrediosCentro/Comprimido/B58_apartamento_residencial/Material__27_compr.mat` | glTF | vidro | 0.47 → 0.00 | 0.40 → 0.40 | — | 5 | alterar |

| `Cenario/EscadasFerro/ferro_escada.mat` | URP/Lit | metal_pintado | 0.80 → 0.00 | 0.30 → 0.30 | — | 4 | alterar |

| `Cenario/ReeloCity/PrediosCentro/Comprimido/190_building/Material_007_compr.mat` | glTF | reboco | 0.00 → 0.00 | 1.00 → 0.25 | — | 4 | alterar |

| `Cenario/ReeloCity/PrediosCentro/Comprimido/203_genipabu_build/Carrera_Marble_1_compr.mat` | glTF | pedra_polida | 0.45 → 0.00 | 0.79 → 0.50 | — | 4 | alterar |

| `Cenario/ReeloCity/PrediosCentro/Comprimido/70_commercial_building/Material_26_compr.mat` | glTF | vidro | 1.00 → 0.00 | 0.92 → 0.92 | — | 4 | alterar |

| `Cenario/ReeloCity/PrediosCentro/Comprimido/B58_apartamento_residencial/Material__25_compr.mat` | glTF | vidro | 1.00 → 0.00 | 0.40 → 0.40 | — | 4 | alterar |

| `Cenario/ReeloCity/PrediosCentro/Comprimido/B75_one_facade_building/Aluminio_estriado_2_compr.mat` | glTF | metal_nu | 1.00 → 0.80 | 0.60 → 0.40 | — | 4 | alterar |

| `Cenario/ReeloCity/PrediosCentro/Comprimido/residencial_a_beira-mar/Material11_compr.mat` | glTF | vidro | 0.89 → 0.00 | 0.36 → 0.36 | — | 4 | alterar |

| `Cenario/Casa/Comprimido/Oficina_Quintal_G125/handle_compr.mat` | glTF | plastico | 0.00 → 0.00 | 0.70 → 0.40 | — | 3 | alterar |

| `Cenario/Casa/Comprimido/Oficina_Quintal_G125/metal_compr.mat` | glTF | metal_nu | 1.00 → 0.80 | 0.82 → 0.40 | — | 3 | alterar |

| `Cenario/ReeloCity/Estatuas/_2k.mat` | glTF | reboco | 0.47 → 0.00 | 0.06 → 0.06 | tirado (constante) | 3 | alterar |

| `Cenario/ReeloCity/PrediosCentro/Comprimido/137_pr_dio_para_sketchfab/Mat_2_compr.mat` | glTF | reboco | 0.14 → 0.00 | 0.74 → 0.25 | tirado (constante) | 3 | alterar |

| `Cenario/Casa/Comprimido/Oficina_Quintal_G125/lambert1_compr.mat` | glTF | reboco | 0.11 → 0.00 | 1.00 → 0.25 | tirado (constante) | 2 | alterar |

| `Cenario/CasasNovas/Comprimido/Galpao/graffitiwall_compr.mat` | glTF | reboco | 0.00 → 0.00 | 0.63 → 0.25 | tirado (constante) | 2 | alterar |

| `Cenario/CasasNovas/Comprimido/Galpao/plywood_compr.mat` | glTF | madeira | 0.00 → 0.00 | 0.93 → 0.30 | tirado (constante) | 2 | alterar |

| `Cenario/CasasNovas/Comprimido/Galpao/roof_compr.mat` | glTF | telha | 0.00 → 0.00 | 0.91 → 0.25 | tirado (constante) | 2 | alterar |

| `Cenario/CasasNovas/Comprimido/Predio1/Cubierta___Hoja_Corrugada_gris_oscuro_compr.mat` | glTF | metal_pintado | 0.12 → 0.00 | 0.68 → 0.35 | — | 2 | alterar |

| `Cenario/CasasNovas/Comprimido/Predio1/Estuco___Blanco_Rugoso_compr.mat` | glTF | reboco | 0.00 → 0.00 | 0.82 → 0.25 | tirado (constante) | 2 | alterar |

| `Cenario/CasasNovas/Comprimido/Predio1/Pintura__Gris_Oscuro_compr.mat` | glTF | reboco | 0.00 → 0.00 | 0.82 → 0.25 | tirado (constante) | 2 | alterar |

| `Cenario/RedeEletrica/Comprimido/RE_Subestacao/SE_Porcelana_Marrom_compr.mat` | glTF | porcelana | 0.00 → 0.00 | 0.80 → 0.55 | — | 2 | alterar |

| `Cenario/ReeloCity/PrediosCentro/Comprimido/117_kelowna_3d_residential_tower_demo_okn3d/Material_002_compr.mat` | glTF | reboco | 0.63 → 0.00 | 0.50 → 0.25 | — | 2 | alterar |

| `Cenario/ReeloCity/PrediosCentro/Comprimido/190_building/Material_023_compr.mat` | glTF | reboco | 0.50 → 0.00 | 0.50 → 0.25 | — | 2 | alterar |

| `Cenario/ReeloCity/PrediosCentro/Comprimido/203_genipabu_build/material_48_compr.mat` | glTF | reboco | 0.22 → 0.00 | 0.93 → 0.25 | — | 2 | alterar |

| `Cenario/ReeloCity/PrediosCentro/Comprimido/203_genipabu_build/material_65_compr.mat` | glTF | reboco | 0.21 → 0.00 | 0.93 → 0.25 | — | 2 | alterar |

| `Cenario/ReeloCity/PrediosCentro/Comprimido/203_genipabu_build/PISO_PISCINA_compr.mat` | glTF | ceramica | 0.22 → 0.00 | 0.63 → 0.45 | — | 2 | alterar |

| `Cenario/ReeloCity/PrediosCentro/Comprimido/203_genipabu_build/SAO_GABRIEL_compr.mat` | glTF | pedra_polida | 0.27 → 0.00 | 0.76 → 0.50 | — | 2 | alterar |

| `Cenario/ReeloCity/PrediosCentro/Comprimido/203_genipabu_build/Tile_Ceramic_Natural_compr.mat` | glTF | ceramica | 0.25 → 0.00 | 0.91 → 0.45 | — | 2 | alterar |

| `Cenario/ReeloCity/PrediosCentro/Comprimido/203_genipabu_build/Tile_Navy_compr.mat` | glTF | ceramica | 0.81 → 0.00 | 0.93 → 0.45 | — | 2 | alterar |

| `Cenario/ReeloCity/PrediosCentro/Comprimido/70_commercial_building/MainColumn_compr.mat` | glTF | reboco | 0.60 → 0.00 | 0.85 → 0.25 | — | 2 | alterar |

| `Cenario/ReeloCity/PrediosCentro/Comprimido/72_high_rise_office_building/Material_004_compr.mat` | glTF | reboco | 0.00 → 0.00 | 0.82 → 0.25 | — | 2 | alterar |

| `Cenario/ReeloCity/PrediosCentro/Comprimido/B75_one_facade_building/Metal_2_compr.mat` | glTF | metal_nu | 1.00 → 0.80 | 0.98 → 0.40 | — | 2 | alterar |

| `Cenario/ReeloCity/PrediosCentro/Comprimido/libertad_-_edificio_c/Cubierta___Hoja_Corrugada_gris_oscuro_compr.mat` | glTF | metal_pintado | 0.12 → 0.00 | 0.68 → 0.35 | — | 2 | alterar |

| `Cenario/ReeloCity/PrediosCentro/Comprimido/libertad_-_edificio_c/Estuco___Blanco_Rugoso_compr.mat` | glTF | reboco | 0.00 → 0.00 | 0.82 → 0.25 | tirado (constante) | 2 | alterar |

| `Cenario/ReeloCity/PrediosCentro/Reais/Comprimido/Predio_Q10_103/Caixa_fibra_azul_compr.mat` | glTF | plastico | 0.00 → 0.00 | 0.65 → 0.40 | — | 2 | alterar |

| `Cenario/ReeloCity/PrediosCentro/Reais/Comprimido/Predio_Q11_021/Caixa_fibra_azul_compr.mat` | glTF | plastico | 0.00 → 0.00 | 0.65 → 0.40 | — | 2 | alterar |

| `Cenario/ReeloCity/PrediosCentro/Reais/Comprimido/Predio_Q11_098/Caixa_fibra_azul_compr.mat` | glTF | plastico | 0.00 → 0.00 | 0.65 → 0.40 | — | 2 | alterar |

| `Cenario/ReeloCity/PrediosCentro/Reais/Comprimido/Predio_Q12_028/Caixa_fibra_azul_compr.mat` | glTF | plastico | 0.00 → 0.00 | 0.65 → 0.40 | — | 2 | alterar |

| `Cenario/ReeloCity/PrediosCentro/Reais/Comprimido/Predio_Q12_081/Caixa_fibra_azul_compr.mat` | glTF | plastico | 0.00 → 0.00 | 0.65 → 0.40 | — | 2 | alterar |

| `Cenario/ReeloCity/PrediosCentro/Reais/Comprimido/Predio_Q13_076/Caixa_fibra_azul_compr.mat` | glTF | plastico | 0.00 → 0.00 | 0.65 → 0.40 | — | 2 | alterar |

| `Cenario/ReeloCity/PrediosCentro/Reais/Comprimido/Predio_Q14_116/Caixa_fibra_azul_compr.mat` | glTF | plastico | 0.00 → 0.00 | 0.65 → 0.40 | — | 2 | alterar |

| `Cenario/ReeloCity/PrediosCentro/Reais/Comprimido/Predio_Q14_118/Caixa_fibra_azul_compr.mat` | glTF | plastico | 0.00 → 0.00 | 0.65 → 0.40 | — | 2 | alterar |

| `Cenario/ReeloCity/PrediosCentro/Reais/Comprimido/Predio_Q15_102/Caixa_fibra_azul_compr.mat` | glTF | plastico | 0.00 → 0.00 | 0.65 → 0.40 | — | 2 | alterar |

| `Cenario/ReeloCity/PrediosCentro/Reais/Comprimido/Predio_Q17_077/Caixa_fibra_azul_compr.mat` | glTF | plastico | 0.00 → 0.00 | 0.65 → 0.40 | — | 2 | alterar |

| `Cenario/ReeloCity/PrediosCentro/Reais/Comprimido/Predio_Q18_026/Caixa_fibra_azul_compr.mat` | glTF | plastico | 0.00 → 0.00 | 0.65 → 0.40 | — | 2 | alterar |

| `Cenario/ReeloCity/PrediosCentro/Reais/Comprimido/Predio_Q18_092/Caixa_fibra_azul_compr.mat` | glTF | plastico | 0.00 → 0.00 | 0.65 → 0.40 | — | 2 | alterar |

| `Cenario/ReeloCity/PrediosCentro/Reais/Comprimido/Predio_Q20_029/Caixa_fibra_azul_compr.mat` | glTF | plastico | 0.00 → 0.00 | 0.65 → 0.40 | — | 2 | alterar |

| `Cenario/ReeloCity/PrediosCentro/Reais/Comprimido/Predio_Q20_113/Caixa_fibra_azul_compr.mat` | glTF | plastico | 0.00 → 0.00 | 0.65 → 0.40 | — | 2 | alterar |

| `Cenario/ReeloCity/PrediosCentro/Reais/Comprimido/Predio_Q21_023/Caixa_fibra_azul_compr.mat` | glTF | plastico | 0.00 → 0.00 | 0.65 → 0.40 | — | 2 | alterar |

| `Cenario/ReeloCity/PrediosCentro/Reais/Comprimido/Predio_Q21_046/Caixa_fibra_azul_compr.mat` | glTF | plastico | 0.00 → 0.00 | 0.65 → 0.40 | — | 2 | alterar |

| `Cenario/ReeloCity/PrediosCentro/Reais/Comprimido/Predio_Q21_047/Caixa_fibra_azul_compr.mat` | glTF | plastico | 0.00 → 0.00 | 0.65 → 0.40 | — | 2 | alterar |

| `Cenario/ReeloCity/PrediosCentro/Reais/Comprimido/Predio_Q21_048/Caixa_fibra_azul_compr.mat` | glTF | plastico | 0.00 → 0.00 | 0.65 → 0.40 | — | 2 | alterar |

| `Cenario/ReeloCity/PrediosCentro/Reais/Comprimido/Predio_Q21_050/Caixa_fibra_azul_compr.mat` | glTF | plastico | 0.00 → 0.00 | 0.65 → 0.40 | — | 2 | alterar |

| `Cenario/ReeloCity/PrediosCentro/Reais/Comprimido/Predio_Q21_055/Caixa_fibra_azul_compr.mat` | glTF | plastico | 0.00 → 0.00 | 0.65 → 0.40 | — | 2 | alterar |

| `Cenario/ReeloCity/PrediosCentro/Reais/Comprimido/Predio_Q21_065/Caixa_fibra_azul_compr.mat` | glTF | plastico | 0.00 → 0.00 | 0.65 → 0.40 | — | 2 | alterar |

| `Cenario/ReeloCity/PrediosCentro/Reais/Comprimido/Predio_Q22_067/Caixa_fibra_azul_compr.mat` | glTF | plastico | 0.00 → 0.00 | 0.65 → 0.40 | — | 2 | alterar |

| `Cenario/ReeloCity/PrediosCentro/Reais/Comprimido/Predio_Q22_073/Caixa_fibra_azul_compr.mat` | glTF | plastico | 0.00 → 0.00 | 0.65 → 0.40 | — | 2 | alterar |

| `Cenario/ReeloCity/PrediosCentro/Reais/Comprimido/Predio_Q22_093/Caixa_fibra_azul_compr.mat` | glTF | plastico | 0.00 → 0.00 | 0.65 → 0.40 | — | 2 | alterar |

| `Cenario/ReeloCity/PrediosCentro/Reais/Comprimido/Predio_Q23_120/Caixa_fibra_azul_compr.mat` | glTF | plastico | 0.00 → 0.00 | 0.65 → 0.40 | — | 2 | alterar |

| `Cenario/ReeloCity/PrediosCentro/Reais/Comprimido/Predio_Q25_052/Caixa_fibra_azul_compr.mat` | glTF | plastico | 0.00 → 0.00 | 0.65 → 0.40 | — | 2 | alterar |

| `Cenario/ReeloCity/PrediosCentro/Reais/Comprimido/Predio_Q25_100/Caixa_fibra_azul_compr.mat` | glTF | plastico | 0.00 → 0.00 | 0.65 → 0.40 | — | 2 | alterar |

| `Cenario/ReeloCity/PrediosCentro/Reais/Comprimido/Predio_Q25_101/Caixa_fibra_azul_compr.mat` | glTF | plastico | 0.00 → 0.00 | 0.65 → 0.40 | — | 2 | alterar |

| `Cenario/ReeloCity/PrediosCentro/Reais/Comprimido/Predio_Q26_082/Caixa_fibra_azul_compr.mat` | glTF | plastico | 0.00 → 0.00 | 0.65 → 0.40 | — | 2 | alterar |

| `Cenario/ReeloCity/PrediosCentro/Reais/Comprimido/Predio_Q26_083/Caixa_fibra_azul_compr.mat` | glTF | plastico | 0.00 → 0.00 | 0.65 → 0.40 | — | 2 | alterar |

| `Cenario/ReeloCity/PrediosCentro/Reais/Comprimido/Predio_Q3_030/Caixa_fibra_azul_compr.mat` | glTF | plastico | 0.00 → 0.00 | 0.65 → 0.40 | — | 2 | alterar |

| `Cenario/ReeloCity/PrediosCentro/Reais/Comprimido/Predio_Q3_032/Caixa_fibra_azul_compr.mat` | glTF | plastico | 0.00 → 0.00 | 0.65 → 0.40 | — | 2 | alterar |

| `Cenario/ReeloCity/PrediosCentro/Reais/Comprimido/Predio_Q3_034/Caixa_fibra_azul_compr.mat` | glTF | plastico | 0.00 → 0.00 | 0.65 → 0.40 | — | 2 | alterar |

| `Cenario/ReeloCity/PrediosCentro/Reais/Comprimido/Predio_Q3_106/Caixa_fibra_azul_compr.mat` | glTF | plastico | 0.00 → 0.00 | 0.65 → 0.40 | — | 2 | alterar |

| `Cenario/ReeloCity/PrediosCentro/Reais/Comprimido/Predio_Q3_108/Caixa_fibra_azul_compr.mat` | glTF | plastico | 0.00 → 0.00 | 0.65 → 0.40 | — | 2 | alterar |

| `Cenario/ReeloCity/PrediosCentro/Reais/Comprimido/Predio_Q4_036/Caixa_fibra_azul_compr.mat` | glTF | plastico | 0.00 → 0.00 | 0.65 → 0.40 | — | 2 | alterar |

| `Cenario/ReeloCity/PrediosCentro/Reais/Comprimido/Predio_Q4_038/Caixa_fibra_azul_compr.mat` | glTF | plastico | 0.00 → 0.00 | 0.65 → 0.40 | — | 2 | alterar |

| `Cenario/ReeloCity/PrediosCentro/Reais/Comprimido/Predio_Q4_040/Caixa_fibra_azul_compr.mat` | glTF | plastico | 0.00 → 0.00 | 0.65 → 0.40 | — | 2 | alterar |

| `Cenario/ReeloCity/PrediosCentro/Reais/Comprimido/Predio_Q4_041/Caixa_fibra_azul_compr.mat` | glTF | plastico | 0.00 → 0.00 | 0.65 → 0.40 | — | 2 | alterar |

| `Cenario/ReeloCity/PrediosCentro/Reais/Comprimido/Predio_Q6_110/Caixa_fibra_azul_compr.mat` | glTF | plastico | 0.00 → 0.00 | 0.65 → 0.40 | — | 2 | alterar |

| `Cenario/ReeloCity/PrediosCentro/Reais/Comprimido/Predio_Q6_111/Caixa_fibra_azul_compr.mat` | glTF | plastico | 0.00 → 0.00 | 0.65 → 0.40 | — | 2 | alterar |

| `Cenario/ReeloCity/PrediosCentro/Reais/Comprimido/Predio_Q7_025/Caixa_fibra_azul_compr.mat` | glTF | plastico | 0.00 → 0.00 | 0.65 → 0.40 | — | 2 | alterar |

| `Cenario/ReeloCity/PrediosCentro/Reais/Comprimido/Predio_Q7_086/Caixa_fibra_azul_compr.mat` | glTF | plastico | 0.00 → 0.00 | 0.65 → 0.40 | — | 2 | alterar |

| `Cenario/ReeloCity/PrediosCentro/Reais/Comprimido/Predio_Q7_096/Caixa_fibra_azul_compr.mat` | glTF | plastico | 0.00 → 0.00 | 0.65 → 0.40 | — | 2 | alterar |

| `Cenario/ReeloCity/PrediosCentro/Reais/Comprimido/Predio_Q9_014/Caixa_fibra_azul_compr.mat` | glTF | plastico | 0.00 → 0.00 | 0.65 → 0.40 | — | 2 | alterar |

| `Cenario/ReeloCity/PrediosCentro/T31/Comprimido/T31_131/Caixa_fibra_azul_compr.mat` | glTF | plastico | 0.00 → 0.00 | 0.65 → 0.40 | — | 2 | alterar |

| `Cenario/ReeloCity/PrediosCentro/T31/Comprimido/T31_257/Caixa_fibra_azul_compr.mat` | glTF | plastico | 0.00 → 0.00 | 0.65 → 0.40 | — | 2 | alterar |

| `Cenario/ReeloCity/PrediosCentro/T31/Comprimido/T31_53/Caixa_fibra_azul_compr.mat` | glTF | plastico | 0.00 → 0.00 | 0.65 → 0.40 | — | 2 | alterar |

| `Cenario/ReeloCity/PrediosCentro/T31/Comprimido/T31_B116/Caixa_fibra_azul_compr.mat` | glTF | plastico | 0.00 → 0.00 | 0.65 → 0.40 | — | 2 | alterar |

| `Cenario/ReeloCity/PrediosCentro/T31/Comprimido/T31_B143/Caixa_fibra_azul_compr.mat` | glTF | plastico | 0.00 → 0.00 | 0.65 → 0.40 | — | 2 | alterar |

| `Cenario/ReeloCity/PrediosCentro/T31/Comprimido/T31_B156/Caixa_fibra_azul_compr.mat` | glTF | plastico | 0.00 → 0.00 | 0.65 → 0.40 | — | 2 | alterar |

| `Cenario/ReeloCity/PrediosCentro/T31/Comprimido/T31_B261/Caixa_fibra_azul_compr.mat` | glTF | plastico | 0.00 → 0.00 | 0.65 → 0.40 | — | 2 | alterar |

| `Cenario/ReeloCity/PrediosCentro/T31/Comprimido/T31_B262/Caixa_fibra_azul_compr.mat` | glTF | plastico | 0.00 → 0.00 | 0.65 → 0.40 | — | 2 | alterar |

| `Cenario/ReeloCity/PrediosCentro/T31/Comprimido/T31_B263/Caixa_fibra_azul_compr.mat` | glTF | plastico | 0.00 → 0.00 | 0.65 → 0.40 | — | 2 | alterar |

| `Cenario/ReeloCity/PrediosCentro/T31/Comprimido/T31_B356/Caixa_fibra_azul_compr.mat` | glTF | plastico | 0.00 → 0.00 | 0.65 → 0.40 | — | 2 | alterar |

| `Cenario/ReeloCity/PrediosCentro/T31/Comprimido/T31_B49/Caixa_fibra_azul_compr.mat` | glTF | plastico | 0.00 → 0.00 | 0.65 → 0.40 | — | 2 | alterar |

| `Cenario/Casa/Comprimido/Casa_G129/steel_compr.mat` | glTF | metal_pintado | 0.00 → 0.00 | 0.85 → 0.35 | — | 1 | alterar |

| `Cenario/Casa/Comprimido/Fachada_G131/Aluminio_toldo_compr.mat` | glTF | metal_nu | 0.90 → 0.80 | 0.65 → 0.40 | — | 1 | alterar |

| `Cenario/Casa/Comprimido/Fachada_G131/Portao_Aco_compr.mat` | glTF | galvanizado | 0.80 → 0.70 | 0.65 → 0.35 | — | 1 | alterar |

| `Cenario/Casa/Comprimido/Fachada_G131/steel_001_compr.mat` | glTF | metal_pintado | 0.00 → 0.00 | 0.85 → 0.35 | — | 1 | alterar |

| `Cenario/Casa/Comprimido/Oficina_Quintal_G125/Crate_compr.mat` | glTF | reboco | 0.00 → 0.00 | 0.61 → 0.25 | tirado (constante) | 1 | alterar |

| `Cenario/Casa/Comprimido/Oficina_Quintal_G125/M_gluestick_graphic_compr.mat` | glTF | reboco | 0.00 → 0.00 | 0.74 → 0.25 | tirado (constante) | 1 | alterar |

| `Cenario/Casa/Comprimido/Oficina_Quintal_G125/M_gluestick_lidandbottom_compr.mat` | glTF | reboco | 0.01 → 0.00 | 0.78 → 0.25 | tirado (constante) | 1 | alterar |

| `Cenario/RedeEletrica/Comprimido/RE_Linha_Transmissao/LT_Cabo_CAA_compr.mat` | glTF | cabo | 0.85 → 0.60 | 0.65 → 0.30 | — | 1 | alterar |

| `Cenario/RedeEletrica/Comprimido/RE_Subestacao/EN_Luminaria_Corpo_compr.mat` | glTF | metal_pintado | 0.60 → 0.00 | 0.55 → 0.35 | — | 1 | alterar |

| `Cenario/RedeEletrica/Comprimido/RE_Subestacao/LT_Cabo_CAA_compr.mat` | glTF | cabo | 0.85 → 0.60 | 0.65 → 0.30 | — | 1 | alterar |

| `Cenario/RedeEletrica/Comprimido/RE_Subestacao/SE_Tanque_Cinza_compr.mat` | glTF | metal_pintado | 0.50 → 0.00 | 0.50 → 0.35 | — | 1 | alterar |

| `Cenario/ReeloCity/Materiais/grade_azul.mat` | URP/Lit | metal_pintado | 0.40 → 0.00 | 0.30 → 0.30 | — | 1 | alterar |

| `Cenario/ReeloCity/PrediosCentro/Comprimido/203_genipabu_build/ImageExternal_compr.mat` | glTF | reboco | 0.39 → 0.00 | 0.78 → 0.25 | — | 1 | alterar |

| `Cenario/ReeloCity/PrediosCentro/Comprimido/203_genipabu_build/Metal_Corrogated_Shiny_11_compr.mat` | glTF | metal_nu | 0.92 → 0.80 | 0.93 → 0.40 | — | 1 | alterar |

| `Cenario/ReeloCity/PrediosCentro/Comprimido/203_genipabu_build/rvs4_compr.mat` | glTF | metal_nu | 0.88 → 0.80 | 0.93 → 0.40 | — | 1 | alterar |

| `Cenario/ReeloCity/PrediosCentro/Comprimido/B75_one_facade_building/Metal_3_compr.mat` | glTF | metal_nu | 1.00 → 0.80 | 0.98 → 0.40 | — | 1 | alterar |

| `Cenario/CasasFavelaLN/Comprimido/CasaFavela_B/06___Default_003_compr.mat` | glTF | MANTER | 0.00 → 0.00 | 1.00 → 1.00 | — | 276 | mantido |

| `Cenario/ReeloCity/PrediosCentro/Comprimido/96_background_residential_building_03/steel_profil_compr.mat` | glTF | MANTER | 1.00 → 1.00 | 0.08 → 0.08 | — | 222 | mantido |

| `Cenario/CasasFavelaLN/Comprimido/CasaFavela_A/06___Default_003_compr.mat` | glTF | MANTER | 0.00 → 0.00 | 1.00 → 1.00 | — | 104 | mantido |

| `Cenario/ReeloCity/PrediosCentro/Comprimido/96_background_residential_building_03/steel_profil_001_compr.mat` | glTF | MANTER | 1.00 → 1.00 | 0.08 → 0.08 | — | 26 | mantido |

| `Cenario/ReeloCity/Materiais/glass.001.mat` | URP/Lit | MANTER | 0.00 → 0.00 | 0.75 → 0.75 | — | 24 | mantido |

| `Cenario/ReeloCity/Materiais/Vidro_janela.mat` | URP/Lit | MANTER | 0.00 → 0.00 | 0.75 → 0.75 | — | 24 | mantido |

| `Cenario/MapaBlender/Materiais/glass.001.mat` | URP/Lit | MANTER | 0.00 → 0.00 | 0.75 → 0.75 | — | 22 | mantido |

| `Cenario/CasasFavelaLN/Comprimido/CasaFavela_C/06___Default_003_compr.mat` | glTF | MANTER | 0.00 → 0.00 | 1.00 → 1.00 | — | 20 | mantido |

| `Cenario/ReeloCity/PrediosCentro/Comprimido/96_background_residential_building_03/steel_profil_1_compr.mat` | glTF | MANTER | 1.00 → 1.00 | 0.08 → 0.08 | — | 20 | mantido |

| `Cenario/ReeloCity/Materiais/Vidro_vitrine.mat` | URP/Lit | MANTER | 0.00 → 0.00 | 0.75 → 0.75 | — | 18 | mantido |

| `Cenario/ReeloCity/PrediosCentro/Comprimido/167_a_bim_solution_residential_building_mode/LANDSCAPE_compr.mat` | glTF | MANTER | 0.69 → 0.69 | 0.18 → 0.18 | — | 18 | mantido |

| `Cenario/MapaBlender/Materiais/Aluminio_toldo.mat` | URP/Lit | MANTER | 0.90 → 0.90 | 0.30 → 0.30 | — | 13 | mantido |

| `Cenario/ReeloCity/Materiais/aco.mat` | URP/Lit | MANTER | 0.50 → 0.50 | 0.30 → 0.30 | — | 11 | mantido |

| `Cenario/Hall/Comprimido/Hall_Exposicao/Ouro_compr.mat` | glTF | MANTER | 1.00 → 1.00 | 0.75 → 0.75 | — | 10 | mantido |

| `Cenario/Casa/Comprimido/Fachada_G131/06___Default_003_compr.mat` | glTF | MANTER | 0.00 → 0.00 | 1.00 → 1.00 | — | 8 | mantido |

| `Cenario/Hall/Comprimido/Hall_Exposicao/Spot_Luz_compr.mat` | glTF | MANTER | 0.00 → 0.00 | 0.80 → 0.80 | — | 8 | mantido |

| `Cenario/ReeloCity/Materiais/Vidro_vitrine_transp.mat` | URP/Lit | MANTER | 0.00 → 0.00 | 0.75 → 0.75 | — | 5 | mantido |

| `Cenario/ReeloCity/Materiais/Vidro.mat` | URP/Lit | MANTER | 0.00 → 0.00 | 0.64 → 0.64 | — | 4 | mantido |

| `Cenario/ReeloCity/PrediosCentro/Comprimido/sanzio_-_predio/car1_compr.mat` | glTF | MANTER | 1.00 → 1.00 | 0.45 → 0.45 | — | 4 | mantido |

| `Cenario/ReeloCity/Materiais/metal.002.mat` | URP/Lit | MANTER | 1.00 → 1.00 | 0.30 → 0.30 | — | 3 | mantido |

| `Cenario/ReeloCity/Materiais/provador_metal.mat` | URP/Lit | MANTER | 1.00 → 1.00 | 0.30 → 0.30 | — | 2 | mantido |

| `Cenario/ReeloCity/Materiais/Vidro_torre_escura.mat` | URP/Lit | MANTER | 0.00 → 0.00 | 0.75 → 0.75 | — | 2 | mantido |

| `Cenario/ReeloCity/PrediosCentro/Comprimido/117_kelowna_3d_residential_tower_demo_okn3d/M_MetalBraces_004_compr.mat` | glTF | MANTER | 1.00 → 1.00 | 0.40 → 0.40 | — | 2 | mantido |

| `Cenario/ReeloCity/PrediosCentro/Comprimido/190_building/Material_019_compr.mat` | glTF | MANTER | 1.00 → 1.00 | 0.00 → 0.00 | — | 2 | mantido |

| `Cenario/ReeloCity/PrediosCentro/Comprimido/190_building/Material_021_compr.mat` | glTF | MANTER | 1.00 → 1.00 | 0.00 → 0.00 | — | 2 | mantido |

| `Cenario/ReeloCity/PrediosCentro/Comprimido/72_high_rise_office_building/glass_panel_002_compr.mat` | glTF | MANTER | 0.00 → 0.00 | 0.68 → 0.68 | sim | 2 | mantido |

| `Cenario/ReeloCity/PrediosCentro/Comprimido/sanzio_-_predio/car6_compr.mat` | glTF | MANTER | 1.00 → 1.00 | 0.41 → 0.41 | — | 2 | mantido |

| `Cenario/ReeloCity/PrediosCentro/Comprimido/sanzio_-_predio/car7_compr.mat` | glTF | MANTER | 1.00 → 1.00 | 0.49 → 0.49 | — | 2 | mantido |

| `Cenario/ReeloCity/PrediosCentro/Comprimido/sanzio_-_predio/Material_1338_compr.mat` | glTF | MANTER | 0.00 → 0.00 | 1.00 → 1.00 | — | 2 | mantido |

| `Cenario/Casa/Comprimido/Casa_G129/Espelho_compr.mat` | glTF | MANTER | 1.00 → 1.00 | 0.98 → 0.98 | — | 1 | mantido |

| `Cenario/Casa/Comprimido/Casa_G129/Lampada_compr.mat` | glTF | MANTER | 0.00 → 0.00 | 0.80 → 0.80 | — | 1 | mantido |

| `Cenario/Casa/Comprimido/Fachada_G131/Medidor_Visor_compr.mat` | glTF | MANTER | 0.00 → 0.00 | 0.95 → 0.95 | — | 1 | mantido |

| `Cenario/ReeloCity/Materiais/Agua_lago_real.mat` | URP/Lit | MANTER | 0.00 → 0.00 | 0.78 → 0.78 | — | 1 | mantido |

| `Cenario/Vila/Comprimido/Varal_Vento/Material20586_compr.mat` | glTF | MANTER | 1.00 → 1.00 | 0.00 → 0.00 | — | 1 | mantido |


## LISTA — URP/Lit ásperos com reflexo de ambiente e brilho especular desligados (336 materiais, 10.070 slots)

| material (URP/Lit) | metal / lisura | slots na cena |

|---|---|---|

| `Cenario/ReeloCity/Materiais/Material_23.mat` | 0.00 / 0.12 | 2100 |

| `Cenario/ReeloCity/Materiais/Palm_Tree_by_00amza.003.mat` | 0.00 / 0.00 | 518 |

| `Cenario/ReeloCity/Materiais/Pedra_submersa.mat` | 0.00 / 0.04 | 310 |

| `Cenario/ReeloCity/Materiais/Metal_preto.001.mat` | 0.00 / 0.30 | 259 |

| `Cenario/ReeloCity/Materiais/MAT_FolhasArvoreVerde_001.001.mat` | 0.00 / 0.00 | 211 |

| `Cenario/ReeloCity/Materiais/MAT_TroncoArvoreVerde_001.001.mat` | 0.00 / 0.12 | 211 |

| `Cenario/ReeloCity/Materiais/MAT_FolhasArvoreVerde.002.mat` | 0.00 / 0.00 | 191 |

| `Cenario/ReeloCity/Materiais/MAT_TroncoArvoreVerde.002.mat` | 0.00 / 0.12 | 191 |

| `Cenario/ReeloCity/Materiais/Pedra_bege.mat` | 0.00 / 0.12 | 183 |

| `Cenario/ReeloCity/Materiais/MAT_TroncoArvoreVerde_001.mat` | 0.00 / 0.12 | 173 |

| `Cenario/ReeloCity/Materiais/Pilar_cerca.mat` | 0.00 / 0.12 | 173 |

| `Cenario/ReeloCity/Materiais/Palm_Tree_by_00amza.002.mat` | 0.00 / 0.00 | 170 |

| `Cenario/MapaBlender/Materiais/lambert37.mat` | 0.00 / 0.12 | 169 |

| `Cenario/MapaBlender/Materiais/Cabo_BT_preto.mat` | 0.00 / 0.12 | 166 |

| `Cenario/ReeloCity/Materiais/wood.001.mat` | 0.00 / 0.12 | 136 |

| `Cenario/ReeloCity/Materiais/MAT_TroncoArvoreVerde.001.mat` | 0.00 / 0.12 | 134 |

| `Cenario/ReeloCity/Materiais/Poste.003.mat` | 0.00 / 0.30 | 134 |

| `Cenario/MapaBlender/Materiais/wood.001.mat` | 0.00 / 0.12 | 129 |

| `Cenario/ReeloCity/Materiais/concreto.mat` | 0.00 / 0.12 | 115 |

| `Cenario/MapaBlender/Materiais/Caixa_D_�gua.mat` | 0.00 / 0.12 | 114 |

| `Cenario/ReeloCity/Materiais/mural_azul.mat` | 0.00 / 0.12 | 112 |

| `Cenario/ReeloCity/Materiais/mural_laranja.mat` | 0.00 / 0.12 | 112 |

| `Cenario/ReeloCity/Materiais/mural_amarelo.mat` | 0.00 / 0.12 | 111 |

| `Cenario/ReeloCity/Materiais/Metal_preto.mat` | 0.00 / 0.30 | 110 |

| `Cenario/ReeloCity/Materiais/mural_verde.mat` | 0.00 / 0.12 | 110 |

| `Cenario/ReeloCity/Materiais/mural_claro.mat` | 0.00 / 0.12 | 109 |

| `Cenario/ReeloCity/Materiais/Meio_fio.002.mat` | 0.00 / 0.12 | 108 |

| `Cenario/ReeloCity/Materiais/tri_metal_pintado_2a2d31_1_1_n.mat` | 0.00 / 0.30 | 105 |

| `Cenario/ReeloCity/Materiais/MAT_FolhasArvoreVerde_001.003.mat` | 0.00 / 0.00 | 98 |

| `Cenario/ReeloCity/Materiais/MAT_TroncoArvoreVerde_001.003.mat` | 0.00 / 0.12 | 98 |

| `Cenario/ReeloCity/Materiais/MAT_FolhasArvoreVerde_001.mat` | 0.00 / 0.00 | 95 |

| `Cenario/ReeloCity/Materiais/Faixa_amarela.mat` | 0.00 / 0.12 | 92 |

| `Cenario/ReeloCity/Materiais/wood.003.mat` | 0.00 / 0.12 | 88 |

| `Cenario/ReeloCity/Materiais/Copa_verde_escuro.mat` | 0.00 / 0.08 | 84 |

| `Cenario/ReeloCity/Materiais/ferro.mat` | 0.00 / 0.30 | 80 |

| `Cenario/ReeloCity/Materiais/Copa_verde_claro.mat` | 0.00 / 0.08 | 79 |

| `Cenario/ReeloCity/Materiais/Poste.005.mat` | 0.00 / 0.30 | 72 |

| `Cenario/ReeloCity/Materiais/steel.001.mat` | 0.00 / 0.30 | 68 |

| `Cenario/ReeloCity/Materiais/Pavilhao_laje.mat` | 0.00 / 0.12 | 67 |

| `Cenario/MapaBlender/Materiais/steel.001.mat` | 0.00 / 0.30 | 64 |

| `Cenario/MapaBlender/Materiais/Cabo_telecom_preto.mat` | 0.00 / 0.12 | 60 |

| `Cenario/ReeloCity/Materiais/Poste.001.mat` | 0.00 / 0.30 | 58 |

| `Cenario/ReeloCity/Materiais/Lampada.001.mat` | 0.00 / 0.16 | 57 |

| `Cenario/ReeloCity/Materiais/concreto_escuro.mat` | 0.00 / 0.12 | 55 |

| `Cenario/ReeloCity/Materiais/Madeira_clara.001.mat` | 0.00 / 0.12 | 52 |

| `Cenario/ReeloCity/Materiais/Grama_canteiro.mat` | 0.00 / 0.12 | 49 |

| `Cenario/ReeloCity/Materiais/MAT_FolhasArvoreVerde.001.mat` | 0.00 / 0.00 | 49 |

| `Cenario/ReeloCity/Materiais/terra.mat` | 0.00 / 0.12 | 49 |

| `Cenario/ReeloCity/Materiais/EN_Concreto.mat` | 0.00 / 0.12 | 46 |

| `Cenario/ReeloCity/Materiais/EN_Cruzeta.mat` | 0.00 / 0.12 | 46 |

| `Cenario/ReeloCity/Materiais/EN_Porcelana.mat` | 0.00 / 0.12 | 46 |

| `Cenario/ReeloCity/Materiais/Cabo_BT_preto.mat` | 0.00 / 0.12 | 44 |

| `Cenario/ReeloCity/Materiais/Cabo_MT_aluminio.mat` | 0.00 / 0.30 | 44 |

| `Cenario/ReeloCity/Materiais/Cabo_telecom_preto.mat` | 0.00 / 0.12 | 44 |

| `Cenario/ReeloCity/Materiais/steel.003.mat` | 0.00 / 0.30 | 44 |

| `Cenario/ReeloCity/Materiais/Esquadria.mat` | 0.00 / 0.12 | 42 |

| `Cenario/ReeloCity/Materiais/Lampada.mat` | 0.00 / 0.16 | 40 |

| `Cenario/ReeloCity/Materiais/Esquadria_escura.mat` | 0.00 / 0.12 | 35 |

| `Cenario/ReeloCity/Materiais/Madeira_deck.mat` | 0.00 / 0.12 | 34 |

| `Cenario/ReeloCity/Materiais/Poste.002.mat` | 0.00 / 0.30 | 33 |

| `Cenario/ReeloCity/Materiais/Laje_cobertura.mat` | 0.00 / 0.12 | 32 |

| `Cenario/ReeloCity/Materiais/Faixa_branca.002.mat` | 0.00 / 0.12 | 30 |

| `Cenario/ReeloCity/Materiais/SimplygonCastMaterial.005.mat` | 0.00 / 0.12 | 28 |

| `Cenario/ReeloCity/Materiais/faixa_branca.mat` | 0.00 / 0.12 | 27 |

| `Cenario/ReeloCity/Materiais/LN_ferro.mat` | 0.00 / 0.16 | 26 |

| `Cenario/ReeloCity/Materiais/LN_muro_claro.mat` | 0.00 / 0.12 | 25 |

| `Cenario/ReeloCity/Materiais/Piso_pedra_creme.mat` | 0.00 / 0.12 | 25 |

| `Cenario/ReeloCity/Materiais/metal-gonds.mat` | 0.00 / 0.14 | 24 |

| `Cenario/ReeloCity/Materiais/metal-handle.mat` | 0.00 / 0.14 | 24 |

| `Cenario/ReeloCity/Materiais/white-door.mat` | 0.00 / 0.00 | 24 |

| `Cenario/ReeloCity/Materiais/white-frame.mat` | 0.00 / 0.00 | 24 |

| `Cenario/ReeloCity/Materiais/Metal_grade.mat` | 0.00 / 0.30 | 23 |

| `Cenario/ReeloCity/Materiais/Porta_madeira.001.mat` | 0.00 / 0.12 | 23 |

| `Cenario/ReeloCity/Materiais/tri_metal_pintado_2a2d31_1_1_n.001.mat` | 0.00 / 0.12 | 23 |

| `Cenario/MapaBlender/Materiais/metal-gonds.mat` | 0.00 / 0.17 | 22 |

| `Cenario/MapaBlender/Materiais/metal-handle.mat` | 0.00 / 0.17 | 22 |

| `Cenario/MapaBlender/Materiais/white-door.mat` | 0.00 / 0.00 | 22 |

| `Cenario/MapaBlender/Materiais/white-frame.mat` | 0.00 / 0.00 | 22 |

| `Cenario/ReeloCity/Materiais/Caixa_D_�gua.001.mat` | 0.00 / 0.12 | 22 |

| `Cenario/MapaBlender/Materiais/Material_23.mat` | 0.00 / 0.12 | 20 |

| `Cenario/ReeloCity/Materiais/Parede_torre_cinza.mat` | 0.00 / 0.12 | 20 |

| `Cenario/ReeloCity/Materiais/SimplygonCastMaterial.007.mat` | 0.00 / 0.12 | 20 |

| `Cenario/ReeloCity/Materiais/SimplygonCastMaterial.003.mat` | 0.00 / 0.12 | 19 |

| `Cenario/ReeloCity/Materiais/Concreto_claro.002.mat` | 0.00 / 0.12 | 17 |

| `Cenario/ReeloCity/Materiais/Parede_torre_bege.mat` | 0.00 / 0.12 | 17 |

| `Cenario/ReeloCity/Materiais/Lixeira_azul.mat` | 0.00 / 0.12 | 16 |

| `Cenario/ReeloCity/Materiais/material_0.002.mat` | 0.00 / 0.12 | 16 |

| `Cenario/ReeloCity/Materiais/default.mat` | 0.00 / 0.12 | 15 |

| `Cenario/ReeloCity/Materiais/Concreto_claro.001.mat` | 0.00 / 0.12 | 14 |

| `Cenario/ReeloCity/Materiais/Piso_borda_terracota.mat` | 0.00 / 0.30 | 14 |

| `Cenario/MapaBlender/Materiais/Material_36.003.mat` | 0.00 / 0.12 | 12 |

| `Cenario/ReeloCity/Materiais/Material_36.003.mat` | 0.00 / 0.12 | 12 |

| `Cenario/ReeloCity/Materiais/Metal_cinza.mat` | 0.00 / 0.30 | 12 |

| `Cenario/ReeloCity/Materiais/LN_muro.mat` | 0.00 / 0.12 | 11 |

| `Cenario/ReeloCity/Materiais/LN_pilar.mat` | 0.00 / 0.12 | 11 |

| `Cenario/ReeloCity/Materiais/SimplygonCastMaterial.001.mat` | 0.00 / 0.12 | 11 |

| `Cenario/ReeloCity/Materiais/Stool_legs.mat` | 0.00 / 0.12 | 11 |

| `Cenario/ReeloCity/Materiais/Stool_supports.mat` | 0.00 / 0.12 | 11 |

| `Cenario/ReeloCity/Materiais/Stool_top.mat` | 0.00 / 0.12 | 11 |

| `Cenario/ReeloCity/Materiais/lambert37.002.mat` | 0.00 / 0.12 | 11 |

| `Cenario/ReeloCity/Materiais/madeira.mat` | 0.00 / 0.12 | 11 |

| `Cenario/ReeloCity/Materiais/Grama_canteiro.001.mat` | 0.00 / 0.12 | 10 |

| `Cenario/ReeloCity/Materiais/LN_Caixa_azul.mat` | 0.00 / 0.12 | 10 |

| `Cenario/ReeloCity/Materiais/LN_Lona_amarela.mat` | 0.00 / 0.12 | 10 |

| `Cenario/ReeloCity/Materiais/LN_Lona_azul.mat` | 0.00 / 0.12 | 10 |

| `Cenario/ReeloCity/Materiais/LN_Lona_laranja.mat` | 0.00 / 0.12 | 10 |

| `Cenario/ReeloCity/Materiais/LN_Lona_verde.mat` | 0.00 / 0.12 | 10 |

| `Cenario/ReeloCity/Materiais/LN_Lona_vermelha.mat` | 0.00 / 0.12 | 10 |

| `Cenario/ReeloCity/Materiais/LN_Madeira.mat` | 0.00 / 0.12 | 10 |

| `Cenario/ReeloCity/Materiais/LN_degrau.mat` | 0.00 / 0.12 | 10 |

| `Cenario/ReeloCity/Materiais/Parede_8.mat` | 0.00 / 0.12 | 10 |

| `Cenario/ReeloCity/Materiais/Predio_d98a7a.mat` | 0.00 / 0.12 | 10 |

| `Cenario/ReeloCity/Materiais/TubosM.001.mat` | 0.00 / 0.12 | 10 |

| `Cenario/ReeloCity/Materiais/exteriorM.001.mat` | 0.00 / 0.12 | 10 |

| `Cenario/ReeloCity/Materiais/lambert1.002.mat` | 0.00 / 0.12 | 10 |

| `Cenario/MapaBlender/Materiais/Poste.001.mat` | 0.00 / 0.30 | 9 |

| `Cenario/ReeloCity/Materiais/LN_Laje_telhado.mat` | 0.00 / 0.12 | 9 |

| `Cenario/ReeloCity/Materiais/LN_Solar.mat` | 0.00 / 0.12 | 9 |

| `Cenario/ReeloCity/Materiais/LN_Telha.mat` | 0.00 / 0.12 | 9 |

| `Cenario/ReeloCity/Materiais/LN_Terracota.mat` | 0.00 / 0.16 | 9 |

| `Cenario/ReeloCity/Materiais/Degrau_concreto.mat` | 0.00 / 0.12 | 8 |

| `Cenario/ReeloCity/Materiais/Parede_4.mat` | 0.00 / 0.12 | 8 |

| `Cenario/ReeloCity/Materiais/Predio_f3e7d3.mat` | 0.00 / 0.12 | 8 |

| `Cenario/ReeloCity/Materiais/Terra_canteiro.001.mat` | 0.00 / 0.12 | 8 |

| `Cenario/ReeloCity/Materiais/folha.mat` | 0.00 / 0.12 | 7 |

| `Cenario/ReeloCity/Materiais/folha_clara.mat` | 0.00 / 0.12 | 7 |

| `Cenario/ReeloCity/Materiais/lambert37.mat` | 0.00 / 0.12 | 7 |

| `Cenario/ReeloCity/Materiais/piso_bege.mat` | 0.00 / 0.12 | 7 |

| `Cenario/MapaBlender/Materiais/04_-_Default.003.mat` | 0.00 / 0.12 | 6 |

| `Cenario/ReeloCity/Materiais/04_-_Default.003.mat` | 0.00 / 0.12 | 6 |

| `Cenario/ReeloCity/Materiais/Concreto_skate.mat` | 0.00 / 0.12 | 6 |

| `Cenario/ReeloCity/Materiais/Lona_branca.mat` | 0.00 / 0.12 | 6 |

| `Cenario/ReeloCity/Materiais/Predio_e9a3a0.mat` | 0.00 / 0.12 | 6 |

| `Cenario/ReeloCity/Materiais/caixa.mat` | 0.00 / 0.12 | 6 |

| `Cenario/ReeloCity/Materiais/tri_pedra_ffffff_1_1_n.mat` | 0.00 / 0.12 | 6 |

| `Cenario/ReeloCity/Materiais/Crate.mat` | 0.00 / 0.12 | 5 |

| `Cenario/ReeloCity/Materiais/Numbers.001.mat` | 0.00 / 0.12 | 5 |

| `Cenario/ReeloCity/Materiais/Predio_9cc9e6.mat` | 0.00 / 0.12 | 5 |

| `Cenario/ReeloCity/Materiais/Predio_b8d08d.mat` | 0.00 / 0.12 | 5 |

| `Cenario/ReeloCity/Materiais/Predio_bfd9ea.mat` | 0.00 / 0.12 | 5 |

| `Cenario/ReeloCity/Materiais/Predio_e8836b.mat` | 0.00 / 0.12 | 5 |

| `Cenario/ReeloCity/Materiais/Predio_f2c14e.mat` | 0.00 / 0.12 | 5 |

| `Cenario/ReeloCity/Materiais/T_Ventilador_Teto.001.mat` | 0.00 / 0.12 | 5 |

| `Cenario/ReeloCity/Materiais/bambu.mat` | 0.00 / 0.12 | 5 |

| `Cenario/ReeloCity/Materiais/bambu_no.mat` | 0.00 / 0.12 | 5 |

| `Cenario/ReeloCity/Materiais/barbante.mat` | 0.00 / 0.08 | 5 |

| `Cenario/ReeloCity/Materiais/clock_metal.001.mat` | 0.00 / 0.30 | 5 |

| `Cenario/ReeloCity/Materiais/crate_1.mat` | 0.00 / 0.12 | 5 |

| `Cenario/ReeloCity/Materiais/crate_2.mat` | 0.00 / 0.12 | 5 |

| `Cenario/ReeloCity/Materiais/dial.001.mat` | 0.00 / 0.12 | 5 |

| `Cenario/ReeloCity/Materiais/hands_plastic.001.mat` | 0.00 / 0.12 | 5 |

| `Cenario/ReeloCity/Materiais/material_0.005.mat` | 0.00 / 0.12 | 5 |

| `Cenario/EscadasFerro/ferro_escada.mat` | 0.00 / 0.30 | 4 |

| `Cenario/MapaBlender/Materiais/SimplygonCastMaterial.005.mat` | 0.00 / 0.12 | 4 |

| `Cenario/ReeloCity/Materiais/Material.001.mat` | 0.00 / 0.12 | 4 |

| `Cenario/ReeloCity/Materiais/Parede_1.mat` | 0.00 / 0.12 | 4 |

| `Cenario/ReeloCity/Materiais/Parede_9.mat` | 0.00 / 0.12 | 4 |

| `Cenario/ReeloCity/Materiais/Passeio_concreto.mat` | 0.00 / 0.12 | 4 |

| `Cenario/ReeloCity/Materiais/Predio_f0a35a.mat` | 0.00 / 0.12 | 4 |

| `Cenario/ReeloCity/Materiais/Predio_f6d5a3.mat` | 0.00 / 0.12 | 4 |

| `Cenario/ReeloCity/Materiais/Scene_-_Root.mat` | 0.00 / 0.12 | 4 |

| `Cenario/ReeloCity/Materiais/SimplygonCastMaterial.006.mat` | 0.00 / 0.12 | 4 |

| `Cenario/ReeloCity/Materiais/parede_amarela.mat` | 0.00 / 0.12 | 4 |

| `Cenario/ReeloCity/Materiais/piso_laranja.mat` | 0.00 / 0.12 | 4 |

| `Cenario/MapaBlender/Materiais/Lona_azul.mat` | 0.00 / 0.12 | 3 |

| `Cenario/MapaBlender/Materiais/Lona_cinza.mat` | 0.00 / 0.12 | 3 |

| `Cenario/MapaBlender/Materiais/Lona_vermelho.mat` | 0.00 / 0.12 | 3 |

| `Cenario/ReeloCity/Materiais/Caixa_D_�gua.mat` | 0.00 / 0.12 | 3 |

| `Cenario/ReeloCity/Materiais/Folhas01.mat` | 0.00 / 0.12 | 3 |

| `Cenario/ReeloCity/Materiais/LN_Caixa_vermelha.mat` | 0.00 / 0.12 | 3 |

| `Cenario/ReeloCity/Materiais/LN_Placa_d9733a.mat` | 0.00 / 0.12 | 3 |

| `Cenario/ReeloCity/Materiais/Lona_amarela.mat` | 0.00 / 0.12 | 3 |

| `Cenario/ReeloCity/Materiais/Lona_branca.001.mat` | 0.00 / 0.12 | 3 |

| `Cenario/ReeloCity/Materiais/Lona_vermelha.mat` | 0.00 / 0.12 | 3 |

| `Cenario/ReeloCity/Materiais/Material.002.mat` | 0.00 / 0.12 | 3 |

| `Cenario/ReeloCity/Materiais/Material.003.mat` | 0.00 / 0.12 | 3 |

| `Cenario/ReeloCity/Materiais/Material.004.mat` | 0.00 / 0.00 | 3 |

| `Cenario/ReeloCity/Materiais/Material.005.mat` | 0.00 / 0.12 | 3 |

| `Cenario/ReeloCity/Materiais/Material.008.mat` | 0.00 / 0.11 | 3 |

| `Cenario/ReeloCity/Materiais/Material.010.mat` | 0.00 / 0.00 | 3 |

| `Cenario/ReeloCity/Materiais/Meio_fio.001.mat` | 0.00 / 0.12 | 3 |

| `Cenario/ReeloCity/Materiais/Piso_intertravado.mat` | 0.00 / 0.12 | 3 |

| `Cenario/ReeloCity/Materiais/Piso_madeira.mat` | 0.00 / 0.12 | 3 |

| `Cenario/ReeloCity/Materiais/Tronco.001.mat` | 0.00 / 0.12 | 3 |

| `Cenario/ReeloCity/Materiais/calcada.mat` | 0.00 / 0.12 | 3 |

| `Cenario/ReeloCity/Materiais/cone_papelao.mat` | 0.00 / 0.12 | 3 |

| `Cenario/ReeloCity/Materiais/handle.001.mat` | 0.00 / 0.12 | 3 |

| `Cenario/ReeloCity/Materiais/linha_amarelo.mat` | 0.00 / 0.12 | 3 |

| `Cenario/ReeloCity/Materiais/linha_azul.mat` | 0.00 / 0.12 | 3 |

| `Cenario/ReeloCity/Materiais/linha_branco.mat` | 0.00 / 0.12 | 3 |

| `Cenario/ReeloCity/Materiais/linha_coral.mat` | 0.00 / 0.12 | 3 |

| `Cenario/ReeloCity/Materiais/linha_preto.mat` | 0.00 / 0.12 | 3 |

| `Cenario/ReeloCity/Materiais/linha_verde_folha.mat` | 0.00 / 0.12 | 3 |

| `Cenario/ReeloCity/Materiais/madeira.001.mat` | 0.00 / 0.12 | 3 |

| `Cenario/ReeloCity/Materiais/material.mat` | 0.00 / 0.12 | 3 |

| `Cenario/ReeloCity/Materiais/material_0.001.mat` | 0.00 / 0.12 | 3 |

| `Cenario/ReeloCity/Materiais/rubber.001.mat` | 0.00 / 0.12 | 3 |

| `Cenario/ReeloCity/Materiais/supa_matro.009.mat` | 0.00 / 0.12 | 3 |

| `Cenario/ReeloCity/Materiais/telha_laranja.mat` | 0.00 / 0.12 | 3 |

| `Cenario/MapaBlender/Materiais/Lona_amarelo.mat` | 0.00 / 0.12 | 2 |

| `Cenario/MapaBlender/Materiais/Lona_verde.mat` | 0.00 / 0.12 | 2 |

| `Cenario/MapaBlender/Materiais/SimplygonCastMaterial.001.mat` | 0.00 / 0.12 | 2 |

| `Cenario/MapaBlender/Materiais/SimplygonCastMaterial.003.mat` | 0.00 / 0.12 | 2 |

| `Cenario/ReeloCity/Materiais/Busto_madeira.mat` | 0.00 / 0.12 | 2 |

| `Cenario/ReeloCity/Materiais/Busto_metal.mat` | 0.00 / 0.30 | 2 |

| `Cenario/ReeloCity/Materiais/Busto_tecido.mat` | 0.00 / 0.08 | 2 |

| `Cenario/ReeloCity/Materiais/Clothes_Black_Export.mat` | 0.00 / 0.10 | 2 |

| `Cenario/ReeloCity/Materiais/Clothes_Denim_Export.mat` | 0.00 / 0.10 | 2 |

| `Cenario/ReeloCity/Materiais/Clothes_Grey_Export.mat` | 0.00 / 0.10 | 2 |

| `Cenario/ReeloCity/Materiais/Clothes_Navy_Export.mat` | 0.00 / 0.10 | 2 |

| `Cenario/ReeloCity/Materiais/Clothes_Olive_Export.mat` | 0.00 / 0.10 | 2 |

| `Cenario/ReeloCity/Materiais/Clothes_Tan_Export.mat` | 0.00 / 0.10 | 2 |

| `Cenario/ReeloCity/Materiais/Clothes_White_Export.mat` | 0.00 / 0.10 | 2 |

| `Cenario/ReeloCity/Materiais/Faixa_branca.001.mat` | 0.00 / 0.12 | 2 |

| `Cenario/ReeloCity/Materiais/LN_Lona_e2b23a.mat` | 0.00 / 0.12 | 2 |

| `Cenario/ReeloCity/Materiais/LN_Parede_e8b443.mat` | 0.00 / 0.08 | 2 |

| `Cenario/ReeloCity/Materiais/LN_Parede_f0c040.mat` | 0.00 / 0.08 | 2 |

| `Cenario/ReeloCity/Materiais/LN_Placa_2f8a4a.mat` | 0.00 / 0.12 | 2 |

| `Cenario/ReeloCity/Materiais/LN_Placa_e2b23a.mat` | 0.00 / 0.12 | 2 |

| `Cenario/ReeloCity/Materiais/Lona_amarela.001.mat` | 0.00 / 0.12 | 2 |

| `Cenario/ReeloCity/Materiais/Lona_azul.mat` | 0.00 / 0.12 | 2 |

| `Cenario/ReeloCity/Materiais/Lona_laranja.mat` | 0.00 / 0.12 | 2 |

| `Cenario/ReeloCity/Materiais/Lona_turquesa.mat` | 0.00 / 0.12 | 2 |

| `Cenario/ReeloCity/Materiais/Material.006.mat` | 0.00 / 0.12 | 2 |

| `Cenario/ReeloCity/Materiais/Material.009.mat` | 0.00 / 0.12 | 2 |

| `Cenario/ReeloCity/Materiais/Material__24.mat` | 0.00 / 0.12 | 2 |

| `Cenario/ReeloCity/Materiais/Material__30.mat` | 0.00 / 0.12 | 2 |

| `Cenario/ReeloCity/Materiais/Material__31.mat` | 0.00 / 0.12 | 2 |

| `Cenario/ReeloCity/Materiais/Material__33.mat` | 0.00 / 0.12 | 2 |

| `Cenario/ReeloCity/Materiais/Material__34.mat` | 0.00 / 0.12 | 2 |

| `Cenario/ReeloCity/Materiais/Pavilhao_parede.mat` | 0.00 / 0.12 | 2 |

| `Cenario/ReeloCity/Materiais/Piso_interno.mat` | 0.00 / 0.12 | 2 |

| `Cenario/ReeloCity/Materiais/Piso_pedra_cinza.mat` | 0.00 / 0.12 | 2 |

| `Cenario/ReeloCity/Materiais/Piso_pedra_laranja.mat` | 0.00 / 0.12 | 2 |

| `Cenario/ReeloCity/Materiais/Piso_xadrez.mat` | 0.00 / 0.12 | 2 |

| `Cenario/ReeloCity/Materiais/Porta_cinza.mat` | 0.00 / 0.12 | 2 |

| `Cenario/ReeloCity/Materiais/Telha_ceramica.mat` | 0.00 / 0.12 | 2 |

| `Cenario/ReeloCity/Materiais/Telha_metalica.mat` | 0.00 / 0.16 | 2 |

| `Cenario/ReeloCity/Materiais/Terra_canteiro.mat` | 0.00 / 0.12 | 2 |

| `Cenario/ReeloCity/Materiais/Toldo_5.mat` | 0.00 / 0.12 | 2 |

| `Cenario/ReeloCity/Materiais/assento_amarelo.mat` | 0.00 / 0.12 | 2 |

| `Cenario/ReeloCity/Materiais/assento_azul.mat` | 0.00 / 0.12 | 2 |

| `Cenario/ReeloCity/Materiais/assento_laranja.mat` | 0.00 / 0.12 | 2 |

| `Cenario/ReeloCity/Materiais/cortina.mat` | 0.00 / 0.08 | 2 |

| `Cenario/ReeloCity/Materiais/mata_casca.mat` | 0.00 / 0.12 | 2 |

| `Cenario/ReeloCity/Materiais/mata_folha_B.mat` | 0.00 / 0.12 | 2 |

| `Cenario/ReeloCity/Materiais/piso_claro.mat` | 0.00 / 0.12 | 2 |

| `Cenario/ReeloCity/Materiais/wickerBasketHigh_pole.001.mat` | 0.00 / 0.07 | 2 |

| `Cenario/ReeloCity/Materiais/wickerBasketHigh_railingPole.001.mat` | 0.00 / 0.12 | 2 |

| `Cenario/ReeloCity/Materiais/wickerBasketHigh_weave.001.mat` | 0.00 / 0.12 | 2 |

| `Cenario/ReeloCity/Materiais/wickerBasketHigh_weave02.001.mat` | 0.00 / 0.12 | 2 |

| `Cenario/MapaBlender/Materiais/material_0.001.mat` | 0.00 / 0.12 | 1 |

| `Cenario/MapaBlender/Materiais/material_0.002.mat` | 0.00 / 0.12 | 1 |

| `Cenario/ReeloCity/Materiais/1001_Clay.mat` | 0.00 / 0.12 | 1 |

| `Cenario/ReeloCity/Materiais/Asfalto.002.mat` | 0.00 / 0.12 | 1 |

| `Cenario/ReeloCity/Materiais/Caixa_dagua_azul.mat` | 0.00 / 0.16 | 1 |

| `Cenario/ReeloCity/Materiais/Calcada_mosaico.mat` | 0.00 / 0.12 | 1 |

| `Cenario/ReeloCity/Materiais/Calcada_rua.mat` | 0.00 / 0.12 | 1 |

| `Cenario/ReeloCity/Materiais/Clothing_storage_rack_TierSet.002.mat` | 0.00 / 0.12 | 1 |

| `Cenario/ReeloCity/Materiais/Clothing_storage_rack_bars.002.mat` | 0.00 / 0.12 | 1 |

| `Cenario/ReeloCity/Materiais/Coat_hanger_for_female_1.002.mat` | 0.00 / 0.12 | 1 |

| `Cenario/ReeloCity/Materiais/Coat_hanger_for_female_2.002.mat` | 0.00 / 0.12 | 1 |

| `Cenario/ReeloCity/Materiais/Coat_hanger_for_female_3.002.mat` | 0.00 / 0.12 | 1 |

| `Cenario/ReeloCity/Materiais/Coat_hanger_for_male_1.002.mat` | 0.00 / 0.12 | 1 |

| `Cenario/ReeloCity/Materiais/Coat_hanger_for_male_2.002.mat` | 0.00 / 0.12 | 1 |

| `Cenario/ReeloCity/Materiais/Coat_hanger_for_male_3.002.mat` | 0.00 / 0.12 | 1 |

| `Cenario/ReeloCity/Materiais/Cupula_laranja.mat` | 0.00 / 0.12 | 1 |

| `Cenario/ReeloCity/Materiais/Faixa_verde_torre.mat` | 0.00 / 0.12 | 1 |

| `Cenario/ReeloCity/Materiais/Grama_campo.mat` | 0.00 / 0.12 | 1 |

| `Cenario/ReeloCity/Materiais/Guia_amarela.mat` | 0.00 / 0.12 | 1 |

| `Cenario/ReeloCity/Materiais/Guia_grafite.mat` | 0.00 / 0.12 | 1 |

| `Cenario/ReeloCity/Materiais/LN_Lona_d9733a.mat` | 0.00 / 0.12 | 1 |

| `Cenario/ReeloCity/Materiais/LN_Luminaria.mat` | 0.00 / 0.12 | 1 |

| `Cenario/ReeloCity/Materiais/LN_Parede_3d6fd1.mat` | 0.00 / 0.08 | 1 |

| `Cenario/ReeloCity/Materiais/LN_Parede_6fa8c8.mat` | 0.00 / 0.08 | 1 |

| `Cenario/ReeloCity/Materiais/LN_Parede_8fc06a.mat` | 0.00 / 0.08 | 1 |

| `Cenario/ReeloCity/Materiais/LN_Parede_b9d8c2.mat` | 0.00 / 0.08 | 1 |

| `Cenario/ReeloCity/Materiais/LN_Parede_e9853a.mat` | 0.00 / 0.08 | 1 |

| `Cenario/ReeloCity/Materiais/LN_Placa_3a6fc8.mat` | 0.00 / 0.12 | 1 |

| `Cenario/ReeloCity/Materiais/LN_Placa_c8402f.mat` | 0.00 / 0.12 | 1 |

| `Cenario/ReeloCity/Materiais/LN_laje_piso.mat` | 0.00 / 0.12 | 1 |

| `Cenario/ReeloCity/Materiais/LN_terra.mat` | 0.00 / 0.12 | 1 |

| `Cenario/ReeloCity/Materiais/Lona_ciano.mat` | 0.00 / 0.12 | 1 |

| `Cenario/ReeloCity/Materiais/M_small_plank_hooks.001.mat` | 0.00 / 0.12 | 1 |

| `Cenario/ReeloCity/Materiais/Mural_chaveamento.mat` | 0.00 / 0.12 | 1 |

| `Cenario/ReeloCity/Materiais/Parede_0.mat` | 0.00 / 0.12 | 1 |

| `Cenario/ReeloCity/Materiais/Parede_3.mat` | 0.00 / 0.12 | 1 |

| `Cenario/ReeloCity/Materiais/Parede_5.mat` | 0.00 / 0.12 | 1 |

| `Cenario/ReeloCity/Materiais/Parede_6.mat` | 0.00 / 0.12 | 1 |

| `Cenario/ReeloCity/Materiais/Parede_7.mat` | 0.00 / 0.12 | 1 |

| `Cenario/ReeloCity/Materiais/Pedra_rocha.mat` | 0.00 / 0.04 | 1 |

| `Cenario/ReeloCity/Materiais/Piso_cimento.mat` | 0.00 / 0.12 | 1 |

| `Cenario/ReeloCity/Materiais/Piso_porcelanato.mat` | 0.00 / 0.12 | 1 |

| `Cenario/ReeloCity/Materiais/Quadra_azul.mat` | 0.00 / 0.12 | 1 |

| `Cenario/ReeloCity/Materiais/Quadra_borda_verde.mat` | 0.00 / 0.12 | 1 |

| `Cenario/ReeloCity/Materiais/Quadra_vermelho.mat` | 0.00 / 0.12 | 1 |

| `Cenario/ReeloCity/Materiais/Steel_-_Satin.mat` | 0.00 / 0.30 | 1 |

| `Cenario/ReeloCity/Materiais/Tabela_branca.mat` | 0.00 / 0.12 | 1 |

| `Cenario/ReeloCity/Materiais/Tatame.mat` | 0.00 / 0.12 | 1 |

| `Cenario/ReeloCity/Materiais/Toldo_0.mat` | 0.00 / 0.12 | 1 |

| `Cenario/ReeloCity/Materiais/Toldo_1.mat` | 0.00 / 0.12 | 1 |

| `Cenario/ReeloCity/Materiais/Toldo_3.mat` | 0.00 / 0.12 | 1 |

| `Cenario/ReeloCity/Materiais/Toldo_4.mat` | 0.00 / 0.12 | 1 |

| `Cenario/ReeloCity/Materiais/edge_color000255.mat` | 0.00 / 0.12 | 1 |

| `Cenario/ReeloCity/Materiais/grade_azul.mat` | 0.00 / 0.30 | 1 |

| `Cenario/ReeloCity/Materiais/grama.mat` | 0.00 / 0.12 | 1 |

| `Cenario/ReeloCity/Materiais/lambert1.001.mat` | 0.00 / 0.12 | 1 |

| `Cenario/ReeloCity/Materiais/painel_madeira.mat` | 0.00 / 0.12 | 1 |

| `Cenario/ReeloCity/Materiais/parede_laranja.mat` | 0.00 / 0.12 | 1 |

| `Cenario/ReeloCity/Materiais/placa.mat` | 0.00 / 0.12 | 1 |

| `Cenario/ReeloCity/Materiais/seda_amarelo.mat` | 0.00 / 0.12 | 1 |

| `Cenario/ReeloCity/Materiais/seda_azul.mat` | 0.00 / 0.12 | 1 |

| `Cenario/ReeloCity/Materiais/seda_coral.mat` | 0.00 / 0.12 | 1 |

| `Cenario/ReeloCity/Materiais/seda_laranja.mat` | 0.00 / 0.12 | 1 |

| `Cenario/ReeloCity/Materiais/seda_rosa.mat` | 0.00 / 0.12 | 1 |

| `Cenario/ReeloCity/Materiais/seda_turquesa.mat` | 0.00 / 0.12 | 1 |

| `Cenario/ReeloCity/Materiais/seda_verde_folha.mat` | 0.00 / 0.12 | 1 |

| `Cenario/ReeloCity/Materiais/sola_amarelo.mat` | 0.00 / 0.12 | 1 |

| `Cenario/ReeloCity/Materiais/sola_azul.mat` | 0.00 / 0.12 | 1 |

| `Cenario/ReeloCity/Materiais/sola_branco.mat` | 0.00 / 0.12 | 1 |

| `Cenario/ReeloCity/Materiais/sola_coral.mat` | 0.00 / 0.12 | 1 |

| `Cenario/ReeloCity/Materiais/sola_laranja.mat` | 0.00 / 0.12 | 1 |

| `Cenario/ReeloCity/Materiais/sola_rosa.mat` | 0.00 / 0.12 | 1 |

| `Cenario/ReeloCity/Materiais/sola_roxo.mat` | 0.00 / 0.12 | 1 |

| `Cenario/ReeloCity/Materiais/sola_turquesa.mat` | 0.00 / 0.12 | 1 |

| `Cenario/ReeloCity/Materiais/sola_verde_folha.mat` | 0.00 / 0.12 | 1 |

| `Cenario/ReeloCity/Materiais/standardSurface2SG.mat` | 0.00 / 0.12 | 1 |

| `Cenario/ReeloCity/Materiais/tira_amarelo.mat` | 0.00 / 0.12 | 1 |

| `Cenario/ReeloCity/Materiais/tira_azul.mat` | 0.00 / 0.12 | 1 |

| `Cenario/ReeloCity/Materiais/tira_branco.mat` | 0.00 / 0.12 | 1 |

| `Cenario/ReeloCity/Materiais/tira_coral.mat` | 0.00 / 0.12 | 1 |

| `Cenario/ReeloCity/Materiais/tira_laranja.mat` | 0.00 / 0.12 | 1 |

| `Cenario/ReeloCity/Materiais/tira_rosa.mat` | 0.00 / 0.12 | 1 |

| `Cenario/ReeloCity/Materiais/tira_roxo.mat` | 0.00 / 0.12 | 1 |

| `Cenario/ReeloCity/Materiais/tira_turquesa.mat` | 0.00 / 0.12 | 1 |

| `Cenario/ReeloCity/Materiais/tira_verde_folha.mat` | 0.00 / 0.12 | 1 |

