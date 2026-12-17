# Ruas e avenidas de Reelo City — o que liga a cidade

> Cérebro do mapa de Reelo City · arquivo 07. Descreve o que EXISTE HOJE na cena do Unity (`ReeloCity.unity`, extraída em 03/12/2026).
> Coordenadas do Unity: x = leste, z = norte, em metros. O jogador nasce em (4, 56,5), na Vila.

## Resumo

Reelo City é ligada por uma **malha viária única de 105 eixos** (`ReeloCityBairros/MalhaViaria`), aprovada pelo Eduardo em 07/10/2026 ("ta perfeito, pode implementar") e
feita no padrão brasileiro de trânsito (CONTRAN / Manual Brasileiro de Sinalização, NBR 9050). Um **anel de avenida (Avenida Perimetral, 3,2 km)** abraça a cidade inteira;
dentro dele uma **cruz de avenidas** (Avenida Central Reelo de oeste a leste em z = 188; Avenida Oeste em x = 180; Avenida Leste em x = 562) separa os seis bairros
em duas fileiras × três colunas, com **rotatórias** nos cruzamentos de avenida e **semáforos** onde as ruas dos bairros encontram as avenidas. Dentro dos bairros há anéis
próprios (Arena, Praça do Vento, Parque Solto, Centro) e as ruas em degraus da Laje Nova. Entre os bairros ficam as **quadras residenciais** (1.517 casas novas).
Para o jogo, as ruas servem para: trânsito (até 200 carros de dia, ~24 à noite), GPS com rota de verdade (`RotaRuas.cs`), bike/skate, perseguições e missões.

Números da malha (todos lidos dos arquivos do jogo):

- **105 eixos**, 18.5 km de eixo no total: avenida 13 eixos / 7.1 km; coletora larga 2 eixos / 0.3 km; coletora 3 eixos / 2.1 km; rua local 81 eixos / 8.8 km; mão única 6 eixos / 0.3 km.
- **Rede do trânsito** (`Resources/Trafego/rede_trafego.json`): 620 faixas de rolamento, 134 nós (cruzamentos), 1.372 conexões de curva; **39 cruzamentos com semáforo** e **9 rotatórias**; 201 postes de semáforo (126 na esquina + 75 no canteiro central).
- **Placas** (`_sinais` de `tools/malha/unity/malha_viaria.json`): 416 peças — 129 grupos focais de semáforo, 113 R-1 "Parada obrigatória", 33 R-2 "Dê a preferência" (toda entrada de rotatória), 141 R-19 "Velocidade máxima" (107 de 30 km/h, 9 de 40, 3 de 50, 22 de 60).
- **Limites de velocidade** (CTB art. 61, `padrao_viario.py`): avenida 60 km/h · coletora larga 50 · coletora 40 · rua local e mão única 30.
- **Nomes das ruas**: cada faixa do trânsito tem nome em `Resources/Trafego/nomes_ruas.json` (gerado por `tools/gta4/nomes_ruas/gerar_nomes_ruas.py` em 16/10). Cinco nomes vêm da malha aprovada (Avenida Perimetral, Avenida Central Reelo, Avenida Oeste, Avenida Leste e a rua da Vila, que no jogo se chama "Rua da Vila (prolongada)"); os outros são do tema do jogo (pipa, vento, passarinhos, árvores frutíferas, samba). Rua curta (< 60 m) vira Travessa/Beco. Nenhum nome de pessoa; nada que lembre cerol. Neste arquivo, "nome no jogo" = nome que o GPS/trânsito usa; "nome técnico" = nome do eixo na malha.

## Como chegar / como a cidade se liga

- **Da Vila (início do jogo)**: a rua da frente da Vila é a **Rua da Vila (prolongada)** no GPS (`Vila_Avenida`, z ≈ 65, coletora larga 2+2). Para oeste ela vira **Avenida Horizonte** e cai na rotatória/semáforo de (−125, 65), onde começa o **anel da Vila (Avenida do Carretel, `Av_Anel_Vila`)** e, mais a oeste, a Perimetral. Para leste continua com o mesmo nome (`Ligacao_Vila_0`) até a **Avenida Oeste** (x = 180), perto da rotatória (180, 70).
- **Da Vila para a Laje Nova**: subir para o norte pelas ruas locais `Rua_local_10/11/12` (Rua das Mangueiras / Rua dos Coqueiros / Rua do Flamboyant) até a Avenida Central Reelo (z = 188); a Laje Nova fica logo ao norte.
- **Para o Centro e a Arena**: Avenida Oeste (x = 180) a leste da Vila; a Arena fica entre a Av. Oeste e a Av. Leste ao sul da Central; o Centro, ao norte da Central.
- **Para a Praça do Vento e o Parque Solto**: Avenida Central Reelo para leste até depois da Av. Leste (x = 562); a Praça do Vento fica ao sul da Central, o Parque Solto ao norte.
- **Em volta de tudo**: Avenida Perimetral (x de −205 a 999, z de −130 a 559, cantos curvos), com mata densa do lado de fora.

## Como são as ruas (pisos, faixas, calçadas, meio-fio)

Medidas do padrão único (`tools/malha/padrao_viario.py`, 07/10/2026):

| Classe | Seção | Vel. máx. |
|---|---|---|
| avenida | 2+2 faixas de 3,5 m, canteiro central de 4 m com árvores, calçada de 5 m | 60 km/h |
| coletora larga | 2+2 faixas (14 m), sem canteiro, calçada de 3 m | 50 km/h |
| coletora | 1+1 faixa (7 m), calçada de 3 m | 40 km/h |
| rua local | 1+1 faixa (7 m), calçada de 3 m | 30 km/h |
| mão única | 1 faixa de 3,5 m, calçada de 2,5 m | 30 km/h |

- **Asfalto** (`MalhaViaria/Asfalto` + asfaltos próprios da Laje Nova): textura ambientCG 2K por bairro (aplicada em 19/10, `tools/ue/rs/ruas_texturas_aplicar.cs`): Vila **Asphalt016**, Centro **Asphalt026B**, Laje Nova **Asphalt011**, resto da cidade **Road014B**. Brilho baixo (suavidade ≤ 0,12). Na chuva, `ChuvaChao.cs` molha esses materiais pelo nome.
- **Calçadas** (`MalhaViaria/Calcadas`, 433 mil vértices): Vila **Concrete044C**, Laje Nova **Concrete025**, Centro **Concrete014**, Arena **Concrete018**, resto **Concrete026**. Faixa livre mínima de 1,20 m (NBR 9050). Nenhuma calçada dentro de cruzamento (pedido do Eduardo).
- **Meio-fio (guia)**: 15 cm de altura, raio de 6 m nas esquinas; na Vila há o conjunto `R2_Meiofio_Vila` (159 peças). Os cantos do asfalto são arredondados (R 6 m).
- **Faixas pintadas** (`Sinalizacao_branca` / `Sinalizacao_amarela`): linhas de 12 cm. **Amarela** divide sentidos opostos — tracejada (2 m pintado / 4 m vazio) no trecho e dupla contínua nos 15 m antes do cruzamento; zebrado amarelo no nariz dos canteiros. **Branca** divide faixas do mesmo sentido (tracejada, contínua perto do cruzamento), linha de bordo junto à guia, linha de retenção de 40 cm a 1,60 m da faixa de pedestre. **Faixa de pedestre zebrada** (4 m, listras de 40 cm com vão de 60 cm) em TODA perna de cruzamento; desde 19/10 nenhuma linha longitudinal passa por cima dela.
- **Canteiros centrais** (`Canteiros_centrais`): grama de canteiro nas avenidas, abertos em cada ligação; árvores nos canteiros (355 posições em `_arvores` da malha) e postes de semáforo de canteiro. Os 9 objetos `Arvores_canteiros` (Arvore_canteiro_0…8, entre (332, −75) e (410, −56)) são as árvores dos canteiros da praça de entrada da Arena.
- **Ilhas de rotatória** (`Ilhas_rotatorias`): miolo de grama de canteiro, raio de giro 22–26 m.
- **Praças novas** (`Pracas_novas`): sobras de terreno entre ruas viraram pracinhas de piso de calçada (regra de 07/10: sobra < 3.000 m² vira praça; maior vira parque com gramado). Há também tampas de esquina `Esquina_praca_T1`, `Esquina_praca2_T1`, `Esquina_praca_tampa_T1`, `Calcada_encosto_T1` e `Preenchimento_frestas` (fecha frestas entre calçadas). Sem descrição detalhada de cada praça nas fontes.
- **Lotes**: `Quadras_novas_lotes` (piso dos lotes das quadras novas) e `Lotes_predios_removidos` (6 prédios do Centro tirados de cima da rua em 07/10: Q20_063, Q22_056, Q22_074, Q25_053, Q7_080 e Terraço 06). Outros 15 foram recuados. Regra do Eduardo (15/11): nenhuma construção em cima da rua — mover ou encolher, nunca cortar a rua.
- **Rampas da Laje Nova** (`Rampas_LajeNova`: `Rampa_LN_Sul_Asfalto`, `Rampa_LN_Leste_Asfalto`) e `Rampa_muros` (muros de arrimo das rampas). As ruas internas da Laje Nova são do gerador único R1 (`LN_R1_Ruas`, 20/10).
- **Vila**: o miolo da Vila é de pedra e degraus (patamares de 0, 3, 6, 9 e 13 m); o trânsito de carros só passa na Rua da Vila (frente, asfalto) e nas ruas em volta.

## Cruzamentos com semáforo (39) e rotatórias (9)

Lidos dos nós de `rede_trafego.json` (campo `semaforo` / `rot`). Os semáforos (`Semaforos.cs`, prefab `Resources/Trafego/Semaforo.prefab`) alternam duas direções: 12 s verde, 3 s amarelo, 1,5 s todos vermelhos; o motorista para antes da faixa.

| # | Posição (x, z) | Tipo | Ruas que se cruzam (nome no jogo — nome técnico) |
|---|---|---|---|
| 1 | (-205, 264) | semáforo | Avenida Perimetral — `Avenida Perimetral` × Rua da Vareta — `Ligacao_Laje Nova_2` |
| 2 | (622, -130) | semáforo | Avenida Perimetral — `Avenida Perimetral` × Rua da Linha — `Ligacao_Praça do Vento_3` |
| 3 | (764, -130) | semáforo | Avenida Perimetral — `Avenida Perimetral` × Rua do Samba — `Ligacao_Praça do Vento_4` |
| 4 | (999, 58) | semáforo | Avenida Perimetral — `Avenida Perimetral` × Rua do Arco-Íris — `Ligacao_Praça do Vento_9` |
| 5 | (999, 128) | semáforo | Avenida Perimetral — `Avenida Perimetral` × Rua da Rabiola — `Ligacao_Praça do Vento_10` |
| 6 | (999, 314) | semáforo | Avenida Perimetral — `Avenida Perimetral` × Rua do Cajueiro — `Ligacao_Parque Solto_19` |
| 7 | (999, 404) | semáforo | Avenida Perimetral — `Avenida Perimetral` × Rua do Skate — `Ligacao_Parque Solto_20` |
| 8 | (668, 559) | semáforo | Avenida Perimetral — `Avenida Perimetral` × Rua da Laje — `Ligacao_Parque Solto_21` |
| 9 | (808, 559) | semáforo | Avenida Perimetral — `Avenida Perimetral` × Rua da Caixa d'Água — `Ligacao_Parque Solto_22` |
| 10 | (878, 559) | semáforo | Avenida Perimetral — `Avenida Perimetral` × Rua do Mormaço — `Ligacao_Parque Solto_23` |
| 11 | (370, -130) | semáforo | Avenida Perimetral — `Avenida Perimetral` × Travessa da Garoa — `Ligacao_Arena_26` |
| 12 | (369, 559) | semáforo | Avenida Perimetral — `Avenida Perimetral` × Avenida Céu Aberto — `Ligacao_Centro_30` |
| 13 | (265, 559) | semáforo | Avenida Perimetral — `Avenida Perimetral` × Rua do Quero-quero — `Ligacao_Centro_36` |
| 14 | (474, 559) | semáforo | Avenida Perimetral — `Avenida Perimetral` × Rua dos Periquitos — `Ligacao_Centro_37` |
| 15 | (-125, 66) | semáforo | Avenida Horizonte — `trecho sem nome nº1` × Avenida do Carretel — `Av_Anel_Vila` |
| 16 | (619, 188) | semáforo | Avenida Central Reelo — `Avenida Central Reelo` × Rua da Linha — `Ligacao_Praça do Vento_12` |
| 17 | (920, 188) | semáforo | Avenida Central Reelo — `Avenida Central Reelo` × Rua do Pandeiro — `Ligacao_Praça do Vento_13` |
| 18 | (762, 188) | semáforo | Avenida Central Reelo — `Avenida Central Reelo` × Rua do Samba — `Ligacao_Praça do Vento_14` |
| 19 | (688, 188) | semáforo | Avenida Central Reelo — `Avenida Central Reelo` × Rua da Rosa dos Ventos — `Ligacao_Parque Solto_15` |
| 20 | (878, 188) | semáforo | Avenida Central Reelo — `Avenida Central Reelo` × Rua do Mormaço — `Ligacao_Parque Solto_16` |
| 21 | (369, 188) | semáforo | Avenida Central Reelo — `Avenida Central Reelo` × Travessa da Brisa — `Ligacao_Arena_27` × Avenida Céu Aberto — `Ligacao_Centro_31` |
| 22 | (265, 188) | semáforo | Avenida Central Reelo — `Avenida Central Reelo` × Rua do Quero-quero — `Ligacao_Centro_38` |
| 23 | (474, 188) | semáforo | Avenida Central Reelo — `Avenida Central Reelo` × Rua dos Periquitos — `Ligacao_Centro_39` |
| 24 | (180, 270) | semáforo | Avenida Oeste — `Av. Oeste` × Rua da Ladeira — `Ligacao_Laje Nova_1` × Rua da Vareta — `Ligacao_Centro_33` |
| 25 | (180, 32) | semáforo | Avenida Oeste — `Av. Oeste` × Beco do Vento — `Ligacao_Arena_24` |
| 26 | (180, 407) | semáforo | Avenida Oeste — `Av. Oeste` × Avenida das Pipas — `Ligacao_Centro_28` |
| 27 | (180, 479) | semáforo | Avenida Oeste — `Av. Oeste` × Rua do Cabresto — `Ligacao_Centro_32` × Rua do Cabresto — `Rua_local_3` |
| 28 | (562, -50) | semáforo | Avenida Leste — `Av. Leste` × Rua do João-de-barro — `Ligacao_Praça do Vento_7` |
| 29 | (562, 52) | semáforo | Avenida Leste — `Av. Leste` × Rua do Arco-Íris — `Ligacao_Praça do Vento_8` × Rua do Arco-Íris — `Ligacao_Arena_25` |
| 30 | (562, 130) | semáforo | Avenida Leste — `Av. Leste` × Rua da Rabiola — `Ligacao_Praça do Vento_11` |
| 31 | (562, 344) | semáforo | Avenida Leste — `Av. Leste` × Rua da Brisa Leve — `Ligacao_Parque Solto_17` |
| 32 | (562, 407) | semáforo | Avenida Leste — `Av. Leste` × Rua do Skate — `Ligacao_Parque Solto_18` × Avenida das Pipas — `Ligacao_Centro_29` |
| 33 | (562, 479) | semáforo | Avenida Leste — `Av. Leste` × Rua do Cabresto — `Ligacao_Centro_34` |
| 34 | (562, 270) | semáforo | Avenida Leste — `Av. Leste` × Rua da Vareta — `Ligacao_Centro_35` |
| 35 | (208, 407) | semáforo | Avenida das Pipas — `Centro_Bulevar` × Rua dos Canários — `Centro_Anel_O` × Avenida das Pipas — `Ligacao_Centro_28` |
| 36 | (534, 407) | semáforo | Avenida das Pipas — `Centro_Bulevar` × Rua do Tico-tico — `Centro_Anel_L` × Avenida das Pipas — `Ligacao_Centro_29` |
| 37 | (369, 407) | semáforo | Avenida das Pipas — `Centro_Bulevar` × Avenida Céu Aberto — `Centro_Av_Central` |
| 38 | (369, 527) | semáforo | Rua do Beija-flor — `Centro_Anel_N` × Avenida Céu Aberto — `Centro_Av_Central` × Avenida Céu Aberto — `Ligacao_Centro_30` |
| 39 | (369, 214) | semáforo | Rua do Bambu — `Centro_Anel_S` × Avenida Céu Aberto — `Centro_Av_Central` × Avenida Céu Aberto — `Ligacao_Centro_31` |
| 40 | (180, 188) | rotatória (R-2 nas entradas) | Avenida Central Reelo — `Avenida Central Reelo` × Avenida Oeste — `Av. Oeste` × Travessa da Caixa d'Água — `Ligacao_Centro_canto_92` |
| 41 | (562, 188) | rotatória (R-2 nas entradas) | Avenida Central Reelo — `Avenida Central Reelo` × Avenida Leste — `Av. Leste` × Beco das Andorinhas — `Ligacao_Centro_canto_93` |
| 42 | (180, 70) | rotatória (R-2 nas entradas) | Avenida Oeste — `Av. Oeste` |
| 43 | (180, 559) | rotatória (R-2 nas entradas) | Avenida Perimetral — `Avenida Perimetral` × Avenida Oeste — `Av. Oeste` × Beco das Andorinhas — `Ligacao_Centro_canto_90` |
| 44 | (562, 559) | rotatória (R-2 nas entradas) | Avenida Perimetral — `Avenida Perimetral` × Avenida Leste — `Av. Leste` × Beco do Arco-Íris — `Ligacao_Centro_canto_91` |
| 45 | (562, -130) | rotatória (R-2 nas entradas) | Avenida Perimetral — `Avenida Perimetral` × Avenida Leste — `Av. Leste` |
| 46 | (-205, 188) | rotatória (R-2 nas entradas) | Avenida Perimetral — `Avenida Perimetral` × Avenida Central Reelo — `Avenida Central Reelo` |
| 47 | (999, 188) | rotatória (R-2 nas entradas) | Avenida Perimetral — `Avenida Perimetral` × Avenida Central Reelo — `Avenida Central Reelo` |
| 48 | (180, -130) | rotatória (R-2 nas entradas) | Avenida Perimetral — `Avenida Perimetral` × Avenida Oeste — `trecho sem nome nº2` × Avenida do Carretel — `Av_Anel_Vila` |

Observação: a rotatória (180, 70) fica na Avenida Oeste em frente à saída leste da Vila. Os quatro cantos do anel do Centro saem em diagonal para as rotatórias das esquinas (`Ligacao_Centro_canto_90…93`, pedido do Eduardo: "preciso de saída para as rotatórias").

## As avenidas principais (descrição)

- **Avenida Perimetral** (`Avenida Perimetral`, 3.177 m, avenida 2+2 com canteiro): o anel externo. Sai de (−165, 65) a oeste da Vila, sobe pelo lado oeste em x = −205 até z = 559, corre pelo norte (z = 559) até x = 999, desce pelo leste (x = 999) até z = −130 e volta pelo sul (z = −130) até a rotatória (180, −130) — todos os cantos são curvos (raio ~40 m). Tem 14 semáforos (entradas dos bairros), 6 rotatórias (com a Central, a Oeste, a Leste e o anel da Vila), placas de 60 km/h e é a rua com mais casas (192). Do lado de fora começa a mata densa (floresta tropical a partir de 17 m da pista).
- **Avenida Central Reelo** (`Avenida Central Reelo`, 1.204 m): reta de oeste a leste em z = 188, de (−205, 188) a (999, 188). Passa entre a Vila e a Laje Nova, entre a Arena e o Centro e entre a Praça do Vento e o Parque Solto. Rotatórias em x = −205, 180, 562 e 999; 9 semáforos (entradas do Centro, Arena, Praça e Parque). 91 casas.
- **Avenida Oeste** (`Av. Oeste`, 669 m): reta norte-sul em x = 180, de z = −110 a 559, separando a coluna Vila/Laje Nova da coluna Arena/Centro. Rotatórias em z = 70 (saída da Vila), 188 e 559; semáforos nas entradas da Arena (z = 31,5), do Centro (z = 270, 407, 479). 44 casas.
- **Avenida Leste** (`Av. Leste`, 689 m): reta norte-sul em x = 562, de z = −130 a 559, separando Arena/Centro de Praça do Vento/Parque Solto. 7 semáforos, rotatórias em −130, 188 e 559. 16 casas.
- **Avenida do Carretel / anel da Vila** (`Av_Anel_Vila`, 484 m): contorna a Vila por oeste (x = −125) e sul (z = −124), terminando na rotatória (180, −130). Ao sul dela fica o lago (a água começa em z ≈ −137). 74 casas.
- **Rua da Vila (prolongada)** (`Vila_Avenida`, 186 m, coletora larga 2+2, 50 km/h): a rua da frente das lojas da Vila (z ≈ 65, x de −95 a 90): Reelo Pipas, Reelo Wear, Oficina do Tio, Barbearia, Reelo Bikes e Reelo Skate da Vila ficam nela. Continua com o mesmo nome (`Ligacao_Vila_0`, 73 m) até a Av. Oeste. Juntas: 79 casas.
- **Avenida das Pipas** (`Centro_Bulevar`, 331 m): o bulevar leste-oeste do Centro (z = 407; via de 33 m), ligado às avenidas Oeste e Leste por `Ligacao_Centro_28/29`.
- **Avenida Céu Aberto** (`Centro_Av_Central`, 310 m): a avenida norte-sul do meio do Centro (x = 369), que continua ao sul pela entrada norte da Arena e ao norte até a Perimetral.

## Tabela de TODAS as 105 ruas e avenidas

Colunas: comprimento calculado pelos pontos do eixo; "de → até" = primeiro e último ponto (x, z); bairros = por onde o eixo passa (caixas de bairro do brief; "entre bairros" = quadras); semáforos/rotatórias = nós da rede do trânsito a menos de 12 m do eixo; placas = `_sinais` daquela via; casas = casas novas cuja rua mais próxima é esta (`inventario/casas.json`, campo `rua`). Altura = cota do piso quando não é o chão (Laje Nova).

| nº | Nome no jogo | Nome técnico | Classe | Compr. | De → até | Bairros | Semáf. | Rotat. | Placas | Vel. | Casas |
|---|---|---|---|---|---|---|---|---|---|---|---|
| 0 | Avenida Perimetral | `Avenida Perimetral` | avenida | 3177 m | (-165, 65) → (179, -130) | entre bairros, Parque Solto | 14 | 6 | 28 semáforos; 11 R-2 (dê a preferência); 6 R-19 (60 km/h) | 60 km/h | 192 (Vila_Casa1 91, Vila_Casa2 77, Vila_Casa3 23, Praca_Casa2_LP 1) |
| 1 | Avenida Horizonte | `(trecho sem nome)` | avenida | 70 m | (-165, 65) → (-95, 66) | entre bairros, Vila | 1 | 0 | 2 semáforos; 2 R-19 (60 km/h) | 60 km/h | 0 |
| 2 | Avenida Oeste | `(trecho sem nome)` | avenida | 20 m | (179, -130) → (180, -110) | entre bairros | 0 | 1 | 2 semáforos; 2 R-19 (60 km/h) | 60 km/h | 0 |
| 3 | Avenida Central Reelo | `Avenida Central Reelo` | avenida | 1204 m | (-205, 188) → (999, 188) | Praça do Vento, Laje Nova, Centro, entre bairros | 8 | 4 | 16 semáforos; 6 R-2 (dê a preferência); 2 R-19 (60 km/h) | 60 km/h | 91 (Vila_Casa1 47, Vila_Casa2 37, Vila_Casa3 7) |
| 4 | Avenida Oeste | `Av. Oeste` | avenida | 669 m | (180, -110) → (180, 559) | entre bairros, Centro | 4 | 3 | 8 semáforos; 6 R-2 (dê a preferência); 2 R-19 (60 km/h) | 60 km/h | 44 (Vila_Casa2 23, Vila_Casa1 20, Vila_Casa3 1) |
| 5 | Avenida Leste | `Av. Leste` | avenida | 689 m | (562, -130) → (562, 559) | Parque Solto, Praça do Vento, entre bairros | 7 | 3 | 14 semáforos; 4 R-2 (dê a preferência); 2 R-19 (60 km/h) | 60 km/h | 16 (Vila_Casa2 8, Vila_Casa1 6, Vila_Casa3 2) |
| 6 | Avenida do Carretel | `Av_Anel_Vila` | avenida | 484 m | (-125, 66) → (180, -124) | entre bairros | 1 | 1 | 1 semáforo; 1 R-2 (dê a preferência); 4 R-19 (60 km/h) | 60 km/h | 74 (Vila_Casa2 46, Vila_Casa1 26, Vila_Casa3 2) |
| 7 | Rua da Vila (prolongada) | `Vila_Avenida` | coletora larga | 186 m | (-95, 66) → (90, 64) | Vila | 0 | 0 | 1 R-1 (PARE); 1 R-19 (50 km/h) | 50 km/h | 52 (Vila_Casa1 29, Vila_Casa2 18, Vila_Casa3 4, Loterica 1) |
| 8 | Rua dos Pardais | `LN_Rua_Alta` | rua local | 172 m | (-49, 364) → (97, 397) (piso 12,25→12,25 m) | Laje Nova | 0 | 0 | 2 R-19 (30 km/h) | 30 km/h | 18 (Favela_tipo_B 9, Favela_tipo_D 9) |
| 9 | Rua da Brisa Leve | `LN_Rua_Media` | rua local | 166 m | (8, 337) → (-109, 263) (piso 6,25→0,25 m) | Laje Nova | 0 | 0 | 1 R-1 (PARE); 3 R-19 (30 km/h) | 30 km/h | 26 (Favela_tipo_B 11, Favela_tipo_D 8, Favela_tipo_A 6, Favela_tipo_C 1) |
| 10 | Rua da Vareta | `LN_Rua_Baixa` | rua local | 256 m | (-138, 264) → (118, 262) | Laje Nova | 0 | 0 | 2 R-19 (30 km/h) | 30 km/h | 44 (Favela_tipo_B 24, Favela_tipo_D 13, Favela_tipo_A 6, LP_Predio1 1) |
| 11 | sem nome no GPS | `LN_Rua_Viela` | mão única | 40 m | (36, 304) → (36, 263) | Laje Nova | 0 | 0 | 1 R-1 (PARE) | 30 km/h | 3 (Favela_tipo_D 2, Favela_tipo_B 1) |
| 12 | Travessa do Bambu | `LN_Rua_Direita` | mão única | 44 m | (99, 307) → (100, 263) | Laje Nova | 0 | 0 | 2 R-1 (PARE) | 30 km/h | 7 (Favela_tipo_B 3, Favela_tipo_D 3, Favela_tipo_A 1) |
| 13 | Rua do Cata-vento | `LN_Rampa_S` | mão única | 86 m | (43, 364) → (-33, 335) (piso 12,25→6,25 m) | Laje Nova | 0 | 0 | 2 R-1 (PARE); 2 R-19 (30 km/h) | 30 km/h | 1 (Favela_tipo_D 1) |
| 14 | Rua do Cerrado | `Rua_do_Patio` | rua local | 55 m | (8, 337) → (61, 324) (piso 6,28→6,28 m) | Laje Nova | 0 | 0 | — | 30 km/h | 5 (Favela_tipo_A 2, Favela_tipo_D 2, Favela_tipo_B 1) |
| 15 | Travessa do Mirante | `Rampa_Direita` | mão única | 46 m | (61, 324) → (99, 307) (piso 6,28→0,28 m) | Laje Nova | 0 | 0 | 1 R-1 (PARE) | 30 km/h | 5 (Favela_tipo_A 2, Favela_tipo_D 1, Favela_tipo_C 1, Favela_tipo_B 1) |
| 16 | sem nome no GPS | `Rua_do_Muro` | mão única | 63 m | (36, 304) → (99, 306) | Laje Nova | 0 | 0 | 1 R-19 (30 km/h) | — | 3 (Favela_tipo_D 2, Favela_tipo_B 1) |
| 17 | Rua da Aceroleira | `Rua_Alta_Norte` | rua local | 377 m | (-49, 364) → (97, 397) (piso 12,28→12,28 m) | entre bairros, Laje Nova | 0 | 0 | 2 R-19 (30 km/h) | 30 km/h | 67 (Favela_tipo_D 22, Favela_tipo_B 14, Vila_Casa1 13, Vila_Casa2 9, Favela_tipo_A 7, Vila_Casa3 2) |
| 18 | Rua da Cachoeira | `NO_h1b_norte` | rua local | 48 m | (327, 479) → (327, 528) | Centro, entre bairros | 0 | 0 | 1 R-1 (PARE) | 30 km/h | 0 |
| 19 | Rua da Capoeira | `NE_h1b_norte` | rua local | 48 m | (397, 479) → (397, 528) | Centro, entre bairros | 0 | 0 | 1 R-1 (PARE) | 30 km/h | 0 |
| 20 | Avenida das Pipas | `Centro_Bulevar` | avenida | 331 m | (205, 407) → (537, 407) | Centro, entre bairros | 3 | 0 | 6 semáforos; 2 R-19 (60 km/h) | 60 km/h | 0 |
| 21 | Rua do Beija-flor | `Centro_Anel_N` | rua local | 324 m | (209, 528) → (533, 528) | entre bairros | 1 | 0 | 2 semáforos; 6 R-19 (30 km/h) | 30 km/h | 0 |
| 22 | Rua do Bambu | `Centro_Anel_S` | rua local | 325 m | (208, 213) → (534, 213) | Centro, entre bairros | 1 | 0 | 2 semáforos; 6 R-19 (30 km/h) | 30 km/h | 0 |
| 23 | Rua dos Canários | `Centro_Anel_O` | rua local | 309 m | (211, 216) → (211, 525) | Centro | 1 | 0 | 2 semáforos; 2 R-1 (PARE); 6 R-19 (30 km/h) | 30 km/h | 0 |
| 24 | Rua do Tico-tico | `Centro_Anel_L` | rua local | 309 m | (531, 216) → (531, 525) | entre bairros | 1 | 0 | 2 semáforos; 2 R-1 (PARE); 6 R-19 (30 km/h) | 30 km/h | 0 |
| 25 | Avenida Céu Aberto | `Centro_Av_Central` | avenida | 310 m | (369, 216) → (369, 526) | Centro | 3 | 0 | 4 semáforos; 2 R-19 (60 km/h) | 60 km/h | 0 |
| 26 | Rua do Quero-quero | `Centro_NO_v1` | rua local | 119 m | (265, 407) → (265, 526) | Centro, entre bairros | 0 | 0 | 2 R-1 (PARE); 2 R-19 (30 km/h) | 30 km/h | 0 |
| 27 | Rua do Cabresto | `Centro_NO_h1a` | rua local | 66 m | (211, 479) → (278, 479) | Centro | 0 | 0 | 3 R-1 (PARE); 2 R-19 (30 km/h) | 30 km/h | 0 |
| 28 | Rua do Cabresto | `Centro_NO_h1b` | rua local | 42 m | (327, 479) → (369, 479) | Centro | 0 | 0 | 1 R-1 (PARE) | 30 km/h | 0 |
| 29 | Rua dos Periquitos | `Centro_NE_v1` | rua local | 119 m | (474, 407) → (474, 526) | Centro, entre bairros | 0 | 0 | 2 R-1 (PARE); 2 R-19 (30 km/h) | 30 km/h | 0 |
| 30 | Rua do Cabresto | `Centro_NE_h1a` | rua local | 57 m | (474, 479) → (531, 479) | Centro, entre bairros | 0 | 0 | 2 R-1 (PARE) | 30 km/h | 0 |
| 31 | Rua do Cabresto | `Centro_NE_h1b` | rua local | 28 m | (369, 479) → (397, 479) | Centro | 0 | 0 | 1 R-1 (PARE) | 30 km/h | 0 |
| 32 | Rua do Quero-quero | `Centro_SO_v1` | rua local | 137 m | (265, 270) → (265, 407) | Centro | 0 | 0 | 2 R-1 (PARE); 2 R-19 (30 km/h) | 30 km/h | 0 |
| 33 | Rua dos Periquitos | `Centro_SE_v1` | rua local | 137 m | (474, 270) → (474, 407) | Centro | 0 | 0 | 2 R-1 (PARE); 2 R-19 (30 km/h) | 30 km/h | 0 |
| 34 | Beco do Sabiá | `Centro_SO_v2` | rua local | 49 m | (312, 312) → (312, 361) | Centro | 0 | 0 | 2 R-1 (PARE) | 30 km/h | 0 |
| 35 | Travessa da Laje | `Centro_SE_v2` | rua local | 30 m | (426, 330) → (426, 361) | Centro | 0 | 0 | — | 30 km/h | 0 |
| 36 | Travessa da Linha | `Centro_SO_v3` | mão única | 60 m | (340, 270) → (340, 330) | Centro | 0 | 0 | 2 R-1 (PARE); 2 R-19 (30 km/h) | 30 km/h | 0 |
| 37 | Rua da Capoeira | `Centro_SE_v3` | rua local | 60 m | (398, 270) → (398, 330) | Centro | 0 | 0 | 1 R-1 (PARE); 2 R-19 (30 km/h) | 30 km/h | 0 |
| 38 | Rua dos Pardais | `Centro_SO_h1` | rua local | 101 m | (211, 361) → (312, 361) | Centro | 0 | 0 | 3 R-1 (PARE); 2 R-19 (30 km/h) | 30 km/h | 0 |
| 39 | Rua dos Pardais | `Centro_SE_h1` | rua local | 105 m | (426, 361) → (531, 361) | Centro, entre bairros | 0 | 0 | 3 R-1 (PARE); 2 R-19 (30 km/h) | 30 km/h | 0 |
| 40 | Rua do Cajueiro | `Centro_SO_h2` | rua local | 53 m | (211, 312) → (265, 312) | Centro | 0 | 0 | 2 R-1 (PARE) | 30 km/h | 0 |
| 41 | Rua do Cajueiro | `Centro_SE_h2` | rua local | 57 m | (474, 312) → (531, 312) | Centro, entre bairros | 0 | 0 | 2 R-1 (PARE) | 30 km/h | 0 |
| 42 | Rua do Cajueiro | `Centro_SO_h3` | rua local | 48 m | (265, 312) → (312, 312) | Centro | 0 | 0 | 1 R-1 (PARE) | 30 km/h | 0 |
| 43 | Rua da Brisa Leve | `Centro_SO_h4` | rua local | 57 m | (312, 330) → (369, 330) | Centro | 0 | 0 | 1 R-1 (PARE) | 30 km/h | 0 |
| 44 | Rua da Brisa Leve | `Centro_SE_h4` | rua local | 57 m | (369, 330) → (426, 330) | Centro | 0 | 0 | 3 R-1 (PARE) | 30 km/h | 0 |
| 45 | Rua da Vareta | `Centro_SO_h5` | rua local | 158 m | (211, 270) → (369, 270) | Centro | 0 | 0 | 2 R-1 (PARE); 2 R-19 (30 km/h) | 30 km/h | 0 |
| 46 | Rua da Vareta | `Centro_SE_h5` | rua local | 161 m | (369, 270) → (531, 270) | Centro, entre bairros | 0 | 0 | 2 R-1 (PARE); 2 R-19 (30 km/h) | 30 km/h | 0 |
| 47 | Rua do Sanhaço | `Arena_Anel` | coletora | 978 m | anel fechado (passa por (371, -94)) | Arena | 0 | 0 | 5 R-19 (40 km/h) | 40 / 30 km/h | 0 |
| 48 | Rua da Rabiola | `Praca_Anel` | rua local | 966 m | anel fechado (passa por (620, -50)) | Praça do Vento, entre bairros | 0 | 0 | 8 R-19 (30 km/h) | 30 km/h | 96 (Vila_Casa1 36, Vila_Casa2 36, Vila_Casa3 24) |
| 49 | Rua das Amendoeiras | `Parque_Anel` | coletora | 1056 m | anel fechado (passa por (632, 244)) | Parque Solto, Praça do Vento, entre bairros | 0 | 0 | 4 R-19 (40 km/h) | 40 / 30 km/h | 5 (Vila_Casa2 3, Vila_Casa3 2) |
| 50 | Rua da Vila (prolongada) | `Ligacao_Vila_0` | coletora larga | 73 m | (90, 64) → (164, 64) | entre bairros | 0 | 0 | 1 R-2 (dê a preferência); 2 R-19 (50 km/h) | 50 km/h | 27 (Vila_Casa1 17, Vila_Casa2 9, Vila_Casa3 1) |
| 51 | Rua da Ladeira | `Ligacao_Laje Nova_1` | rua local | 63 m | (118, 262) → (180, 270) | Laje Nova, entre bairros, Centro | 1 | 0 | 1 semáforo; 1 R-19 (30 km/h) | 30 km/h | 6 (Favela_tipo_B 3, Favela_tipo_C 2, Favela_tipo_A 1) |
| 52 | Rua da Vareta | `Ligacao_Laje Nova_2` | rua local | 67 m | (-138, 264) → (-205, 264) | Laje Nova, entre bairros | 1 | 0 | 1 semáforo; 1 R-19 (30 km/h) | 30 km/h | 8 (Favela_tipo_D 5, Favela_tipo_B 1, Favela_tipo_C 1, Favela_tipo_A 1) |
| 53 | Rua da Linha | `Ligacao_Praça do Vento_3` | rua local | 80 m | (622, -50) → (622, -130) | entre bairros | 1 | 0 | 1 semáforo; 1 R-1 (PARE); 2 R-19 (30 km/h) | 30 km/h | 8 (Vila_Casa1 3, Vila_Casa2 3, Vila_Casa3 1, Praca_Casa2_LP 1) |
| 54 | Rua do Samba | `Ligacao_Praça do Vento_4` | rua local | 80 m | (764, -50) → (764, -130) | entre bairros | 1 | 0 | 1 semáforo; 1 R-1 (PARE); 2 R-19 (30 km/h) | 30 km/h | 13 (Vila_Casa2 7, Vila_Casa1 4, Vila_Casa3 2) |
| 55 | Rua do João-de-barro | `Ligacao_Praça do Vento_7` | rua local | 58 m | (620, -50) → (562, -50) | entre bairros | 1 | 0 | 1 semáforo; 1 R-1 (PARE) | 30 km/h | 1 (Vila_Casa3 1) |
| 56 | Rua do Arco-Íris | `Ligacao_Praça do Vento_8` | rua local | 58 m | (620, 52) → (562, 52) | Praça do Vento | 1 | 0 | 1 semáforo; 1 R-1 (PARE) | 30 km/h | 5 (Vila_Casa1 3, Vila_Casa2 2) |
| 57 | Rua do Arco-Íris | `Ligacao_Praça do Vento_9` | rua local | 77 m | (922, 58) → (999, 58) | entre bairros, Praça do Vento | 1 | 0 | 1 semáforo; 1 R-1 (PARE); 2 R-19 (30 km/h) | 30 km/h | 7 (Vila_Casa1 3, Vila_Casa2 3, Vila_Casa3 1) |
| 58 | Rua da Rabiola | `Ligacao_Praça do Vento_10` | rua local | 77 m | (922, 128) → (999, 128) | entre bairros, Praça do Vento | 1 | 0 | 1 semáforo; 1 R-1 (PARE); 2 R-19 (30 km/h) | 30 km/h | 6 (Vila_Casa3 3, Vila_Casa1 2, Vila_Casa2 1) |
| 59 | Rua da Rabiola | `Ligacao_Praça do Vento_11` | rua local | 58 m | (620, 130) → (562, 130) | Praça do Vento | 1 | 0 | 1 semáforo; 1 R-1 (PARE) | 30 km/h | 5 (Vila_Casa1 2, Vila_Casa2 2, Vila_Casa3 1) |
| 60 | Rua da Linha | `Ligacao_Praça do Vento_12` | rua local | 58 m | (619, 130) → (619, 188) | Praça do Vento | 1 | 0 | 1 semáforo; 1 R-1 (PARE) | 30 km/h | 3 (Vila_Casa2 1, Vila_Casa3 1, Vila_Casa1 1) |
| 61 | Rua do Pandeiro | `Ligacao_Praça do Vento_13` | rua local | 56 m | (920, 132) → (920, 188) | Praça do Vento | 1 | 0 | 1 semáforo; 1 R-1 (PARE) | 30 km/h | 4 (Vila_Casa1 2, Vila_Casa2 2) |
| 62 | Rua do Samba | `Ligacao_Praça do Vento_14` | rua local | 56 m | (762, 132) → (762, 188) | Praça do Vento | 1 | 0 | 1 semáforo; 1 R-1 (PARE) | 30 km/h | 4 (Vila_Casa2 2, Vila_Casa1 2) |
| 63 | Rua da Rosa dos Ventos | `Ligacao_Parque Solto_15` | rua local | 56 m | (688, 244) → (688, 188) | Praça do Vento | 1 | 0 | 1 semáforo; 1 R-1 (PARE) | 30 / 40 km/h | 0 |
| 64 | Rua do Mormaço | `Ligacao_Parque Solto_16` | rua local | 56 m | (878, 244) → (878, 188) | Praça do Vento | 1 | 0 | 1 semáforo; 1 R-1 (PARE) | 30 / 40 km/h | 0 |
| 65 | Rua da Brisa Leve | `Ligacao_Parque Solto_17` | rua local | 56 m | (618, 344) → (562, 344) | Parque Solto | 1 | 0 | 1 semáforo; 1 R-1 (PARE) | 30 / 40 km/h | 0 |
| 66 | Rua do Skate | `Ligacao_Parque Solto_18` | rua local | 56 m | (618, 407) → (562, 407) | Parque Solto | 1 | 0 | 1 semáforo; 1 R-1 (PARE) | 30 / 40 km/h | 0 |
| 67 | Rua do Cajueiro | `Ligacao_Parque Solto_19` | rua local | 61 m | (938, 314) → (999, 314) | entre bairros | 1 | 0 | 1 semáforo; 1 R-1 (PARE); 2 R-19 (30 km/h) | 30 / 40 km/h | 0 |
| 68 | Rua do Skate | `Ligacao_Parque Solto_20` | rua local | 61 m | (938, 404) → (999, 404) | entre bairros | 1 | 0 | 1 semáforo; 1 R-1 (PARE); 2 R-19 (30 km/h) | 30 / 40 km/h | 0 |
| 69 | Rua da Laje | `Ligacao_Parque Solto_21` | rua local | 95 m | (668, 464) → (668, 559) | Parque Solto | 1 | 0 | 1 semáforo; 1 R-1 (PARE); 2 R-19 (30 km/h) | 30 / 40 km/h | 9 (Vila_Casa1 5, Vila_Casa3 2, Vila_Casa2 2) |
| 70 | Rua da Caixa d'Água | `Ligacao_Parque Solto_22` | rua local | 95 m | (808, 464) → (808, 559) | Parque Solto | 1 | 0 | 1 semáforo; 1 R-1 (PARE); 2 R-19 (30 km/h) | 40 / 30 km/h | 7 (Vila_Casa2 3, Vila_Casa1 3, Praca_Casa2_LP 1) |
| 71 | Rua do Mormaço | `Ligacao_Parque Solto_23` | rua local | 95 m | (878, 464) → (878, 559) | Parque Solto | 1 | 0 | 1 semáforo; 1 R-1 (PARE); 2 R-19 (30 km/h) | 30 / 40 km/h | 7 (Vila_Casa1 3, Vila_Casa2 2, Vila_Casa3 1, Praca_Casa2_LP 1) |
| 72 | Beco do Vento | `Ligacao_Arena_24` | rua local | 31 m | (211, 32) → (180, 32) | Arena, entre bairros | 1 | 0 | 1 semáforo; 1 R-1 (PARE) | 30 km/h | 0 |
| 73 | Rua do Arco-Íris | `Ligacao_Arena_25` | rua local | 31 m | (531, 52) → (562, 52) | Arena, Praça do Vento | 1 | 0 | 1 semáforo; 1 R-1 (PARE) | 30 km/h | 0 |
| 74 | Travessa da Garoa | `Ligacao_Arena_26` | rua local | 36 m | (371, -94) → (370, -130) | entre bairros, Arena | 1 | 0 | 1 semáforo; 1 R-1 (PARE) | 30 km/h | 0 |
| 75 | Travessa da Brisa | `Ligacao_Arena_27` | coletora | 31 m | (369, 157) → (369, 188) | Arena, entre bairros, Centro | 1 | 0 | 1 semáforo; 1 R-1 (PARE) | 40 km/h | 0 |
| 76 | Avenida das Pipas | `Ligacao_Centro_28` | avenida | 25 m | (205, 407) → (180, 407) | Centro | 2 | 0 | 2 semáforos | 60 km/h | 0 |
| 77 | Avenida das Pipas | `Ligacao_Centro_29` | avenida | 25 m | (537, 407) → (562, 407) | Parque Solto, entre bairros | 2 | 0 | 2 semáforos | 60 km/h | 0 |
| 78 | Avenida Céu Aberto | `Ligacao_Centro_30` | avenida | 33 m | (369, 526) → (369, 559) | entre bairros | 2 | 0 | 2 semáforos | 60 km/h | 0 |
| 79 | Avenida Céu Aberto | `Ligacao_Centro_31` | avenida | 28 m | (369, 216) → (369, 188) | Centro | 2 | 0 | 2 semáforos | 60 km/h | 0 |
| 80 | Rua do Cabresto | `Ligacao_Centro_32` | rua local | 31 m | (211, 479) → (180, 479) | Centro | 1 | 0 | 1 semáforo; 1 R-1 (PARE) | 30 km/h | 0 |
| 81 | Rua da Vareta | `Ligacao_Centro_33` | rua local | 31 m | (211, 270) → (180, 270) | Centro | 1 | 0 | 1 semáforo; 1 R-1 (PARE) | 30 km/h | 0 |
| 82 | Rua do Cabresto | `Ligacao_Centro_34` | rua local | 31 m | (531, 479) → (562, 479) | Parque Solto, entre bairros | 1 | 0 | 1 semáforo; 1 R-1 (PARE) | 30 km/h | 0 |
| 83 | Rua da Vareta | `Ligacao_Centro_35` | rua local | 31 m | (531, 270) → (562, 270) | entre bairros, Praça do Vento | 1 | 0 | 1 semáforo; 1 R-1 (PARE) | 30 km/h | 0 |
| 84 | Rua do Quero-quero | `Ligacao_Centro_36` | rua local | 33 m | (265, 526) → (265, 559) | entre bairros | 1 | 0 | 1 semáforo; 1 R-1 (PARE) | 30 km/h | 0 |
| 85 | Rua dos Periquitos | `Ligacao_Centro_37` | rua local | 33 m | (474, 526) → (474, 559) | entre bairros | 1 | 0 | 1 semáforo; 1 R-1 (PARE) | 30 km/h | 0 |
| 86 | Rua do Quero-quero | `Ligacao_Centro_38` | rua local | 25 m | (265, 213) → (265, 188) | Centro | 1 | 0 | 1 semáforo; 1 R-1 (PARE) | 30 km/h | 0 |
| 87 | Rua dos Periquitos | `Ligacao_Centro_39` | rua local | 25 m | (474, 213) → (474, 188) | Centro | 1 | 0 | 1 semáforo; 1 R-1 (PARE) | 30 km/h | 0 |
| 88 | Beco das Andorinhas | `Ligacao_Centro_canto_90` | rua local | 46 m | (211, 525) → (180, 559) | entre bairros | 0 | 1 | 1 R-1 (PARE); 1 R-2 (dê a preferência) | 30 km/h | 0 |
| 89 | Beco do Arco-Íris | `Ligacao_Centro_canto_91` | rua local | 46 m | (531, 525) → (562, 559) | Parque Solto, entre bairros | 0 | 1 | 1 R-1 (PARE); 1 R-2 (dê a preferência) | 30 km/h | 0 |
| 90 | Travessa da Caixa d'Água | `Ligacao_Centro_canto_92` | rua local | 42 m | (211, 216) → (180, 188) | Centro | 0 | 1 | 1 R-1 (PARE); 1 R-2 (dê a preferência) | 30 km/h | 0 |
| 91 | Beco das Andorinhas | `Ligacao_Centro_canto_93` | rua local | 42 m | (531, 216) → (562, 188) | entre bairros, Praça do Vento | 0 | 1 | 1 R-1 (PARE); 1 R-2 (dê a preferência) | 30 km/h | 0 |
| 92 | Rua da Lua Cheia | `Rua_local_0` | rua local | 133 m | (-178, 68) → (-168, -65) | entre bairros | 0 | 0 | 1 R-1 (PARE); 2 R-19 (30 km/h) | 30 km/h | 66 (Vila_Casa2 35, Vila_Casa1 27, Vila_Casa3 4) |
| 93 | Beco do Vento | `Rua_local_1` | rua local | 48 m | (-125, 8) → (-173, 4) | entre bairros | 0 | 0 | 2 R-1 (PARE) | 30 km/h | 8 (Vila_Casa2 5, Vila_Casa1 3) |
| 94 | Rua do João-de-barro | `Rua_local_2` | rua local | 43 m | (-125, -61) → (-168, -65) | entre bairros | 0 | 0 | 1 R-1 (PARE) | 30 km/h | 8 (Vila_Casa1 5, Vila_Casa3 2, Vila_Casa2 1) |
| 95 | Rua do Cabresto | `Rua_local_3` | rua local | 385 m | (-205, 479) → (180, 479) | entre bairros, Centro | 1 | 0 | 1 semáforo; 1 R-1 (PARE); 2 R-19 (30 km/h) | 30 km/h | 172 (Vila_Casa1 90, Vila_Casa2 68, Vila_Casa3 13, Mecanica 1) |
| 96 | Rua das Mangueiras | `Rua_local_4` | rua local | 130 m | (-102, 559) → (-102, 429) (piso 0,02→12,28 m) | entre bairros | 0 | 0 | 2 R-1 (PARE); 2 R-19 (30 km/h) | 30 km/h | 8 (Vila_Casa1 4, Vila_Casa2 3, Vila_Casa3 1) |
| 97 | Rua dos Coqueiros | `Rua_local_5` | rua local | 130 m | (-12, 559) → (-12, 429) (piso 0,02→12,28 m) | entre bairros | 0 | 0 | 2 R-1 (PARE); 2 R-19 (30 km/h) | 30 km/h | 11 (Vila_Casa2 6, Vila_Casa1 4, Vila_Casa3 1) |
| 98 | Rua do Flamboyant | `Rua_local_6` | rua local | 130 m | (77, 559) → (77, 429) (piso 0,02→12,28 m) | entre bairros | 0 | 0 | 2 R-1 (PARE); 2 R-19 (30 km/h) | 30 km/h | 9 (Vila_Casa1 3, Vila_Casa3 3, Vila_Casa2 3) |
| 99 | Rua das Bananeiras | `Rua_local_7` | rua local | 188 m | (128, -124) → (128, 64) | entre bairros | 0 | 0 | 2 R-1 (PARE); 2 R-19 (30 km/h) | 30 km/h | 95 (Vila_Casa1 56, Vila_Casa2 32, Vila_Casa3 7) |
| 100 | Rua da Arraia | `Rua_local_8` | rua local | 52 m | (128, -29) → (180, -29) | entre bairros | 0 | 0 | 2 R-1 (PARE) | 30 km/h | 9 (Vila_Casa1 9) |
| 101 | Rua da Rabiola | `Rua_local_9` | rua local | 385 m | (-205, 124) → (180, 124) | entre bairros | 0 | 0 | 2 R-1 (PARE); 2 R-19 (30 km/h) | 30 km/h | 182 (Vila_Casa1 87, Vila_Casa2 83, Vila_Casa3 11, Galpao 1) |
| 102 | Rua das Mangueiras | `Rua_local_10` | rua local | 122 m | (-102, 188) → (-102, 66) | entre bairros, Laje Nova | 0 | 0 | 4 R-1 (PARE); 3 R-19 (30 km/h) | 30 km/h | 29 (Vila_Casa2 15, Vila_Casa1 12, Vila_Casa3 2) |
| 103 | Rua dos Coqueiros | `Rua_local_11` | rua local | 64 m | (-12, 188) → (-12, 124) | entre bairros, Laje Nova | 0 | 0 | 2 R-1 (PARE); 2 R-19 (30 km/h) | 30 km/h | 16 (Vila_Casa2 8, Vila_Casa1 7, Vila_Casa3 1) |
| 104 | Rua do Flamboyant | `Rua_local_12` | rua local | 64 m | (77, 188) → (77, 124) | entre bairros, Laje Nova | 0 | 0 | 2 R-1 (PARE); 2 R-19 (30 km/h) | 30 km/h | 17 (Vila_Casa1 11, Vila_Casa2 6) |

Notas sobre a tabela:
- Os eixos nº 1 (70 m, de (−165, 65) a (−95, 66)) e nº 2 (20 m, de (179, −130) a (180, −110)) não têm nome técnico; no GPS o nº 1 é **Avenida Horizonte** (liga a Perimetral à Rua da Vila) e o nº 2 é o pé da **Avenida Oeste** na rotatória sul.
- Na Laje Nova o trânsito usa rotas próprias (`rotas_laje_nova.json`); por isso várias ruas internas dela têm nome só em um ou dois trechos, ou nenhum (Viela, Rua do Muro).
- Ruas com vários nomes no GPS: a regra do gerador de nomes agrupa faixas por alinhamento, então ruas longas que cruzam várias quadras (ex.: `Rua_Alta_Norte`, `Praca_Anel`, `Parque_Anel`, `Arena_Anel`) recebem nomes diferentes por trecho. Na tabela aparece o nome mais frequente; os outros trechos estão listados abaixo.
- 18 casas novas não têm rua atribuída (campo `rua` vazio, todas nas quadras a noroeste da Vila).

### Trechos com nomes diferentes no GPS (anéis e ruas compridas)

- `trecho sem nome nº1`: Avenida Horizonte (4 faixas), Avenida Perimetral (2 faixas).
- `Av_Anel_Vila`: Avenida do Carretel (4 faixas), Avenida Perimetral (2 faixas).
- `LN_Rua_Alta`: Rua dos Pardais (2 faixas), Rua da Goiabeira (2 faixas).
- `LN_Rua_Baixa`: Rua da Vareta (5 faixas), Travessa do Carretel (3 faixas), Beco do Pandeiro (1 faixa).
- `Rua_Alta_Norte`: Rua da Aceroleira (4 faixas), Travessa da Rabiola (1 faixa), Beco da Pipa (1 faixa).
- `Centro_NO_h1b`: Rua do Cabresto (1 faixa), Beco da Goiabeira (1 faixa).
- `Centro_SO_v2`: Beco do Sabiá (3 faixas), Rua da Cachoeira (1 faixa).
- `Centro_SO_h1`: Rua dos Pardais (3 faixas), Beco da Escadinha (1 faixa).
- `Arena_Anel`: Rua do Sanhaço (2 faixas), Rua da Jaqueira (2 faixas).
- `Praca_Anel`: Rua da Rabiola (4 faixas), Rua da Linha (4 faixas), Rua do João-de-barro (2 faixas), Rua do Pandeiro (2 faixas).
- `Parque_Anel`: Rua das Amendoeiras (4 faixas), Rua da Pitangueira (2 faixas), Rua da Garoa (2 faixas), Rua do Sol (2 faixas), Rua das Estrelas (2 faixas), Rua da Pelada (2 faixas), Rua da Bicicleta (2 faixas), Rua do Morro Azul (2 faixas).
- `Ligacao_Laje Nova_1`: Rua da Ladeira (2 faixas), Travessa do Carretel (1 faixa), Beco do Pandeiro (1 faixa).
- `Ligacao_Laje Nova_2`: Rua da Vareta (2 faixas), Travessa do Carretel (2 faixas).
- `Rua_local_1`: Beco do Vento (1 faixa), Travessa do Sol (1 faixa).

## Ruas de cada bairro (resumo)

- **Vila**: Rua da Vila (prolongada) (frente das lojas, asfalto), anel da Vila (Avenida do Carretel), ruas locais `Rua_local_0/1/2` a oeste (Rua da Lua Cheia, Beco do Vento/Travessa do Sol, Rua do João-de-barro) e `Rua_local_7/8` a leste (Rua das Bananeiras, Rua da Arraia). O miolo é de escadarias e patamares (ver arquivo 09 e o arquivo da Vila).
- **Laje Nova** (ruas em três níveis): **Rua Baixa** (`LN_Rua_Baixa`, chão 0,25 m, 256 m de leste a oeste em z ≈ 263 — no GPS "Rua da Vareta"), **Rua Média** (`LN_Rua_Media`, sobe de 0,25 a 6,25 m), **Rua Alta** (`LN_Rua_Alta`, platô a 12,25 m), **Rampa em S** (`LN_Rampa_S`, mão única de descida 12,25→6,25 m; termina como alça na Rua Média já no sentido oeste), **Rua do Pátio** (`Rua_do_Patio`, 6,28 m, pelo pátio do festival), **Rampa Direita** (6,28→0,28 m, 13 %), **Rua do Muro**, **Viela** e **Rua Direita** (mão única) e o anel **Rua Alta Norte** no platô de 12,28 m (377 m, de (−116, 364) a (97, 429)). Ligações à cidade: `Ligacao_Laje Nova_1` (leste, para a Av. Oeste em (180, 270)) e `_2` (oeste, para a Perimetral em (−205, 263)). Ao norte, `Rua_local_4/5/6` descem do platô de 12,28 m até a Perimetral (z = 559).
- **Centro** (grade ortogonal): anel de 4 ruas (`Centro_Anel_N/S/O/L` — Rua do Beija-flor, Rua do Bambu, Rua dos Canários, Rua do Tico-tico), Avenida das Pipas (bulevar, z = 407) e Avenida Céu Aberto (x = 369) em cruz, mais 21 ruas internas (`Centro_NO_*`, `NE_*`, `SO_*`, `SE_*`, `NO_h1b_norte`, `NE_h1b_norte`). `Centro_SO_v3` é mão única por causa da torre T11. Cada lado do anel tem 3 acessos às avenidas: o do meio com semáforo e canteiro aberto, e dois perto das esquinas que só entram/saem à direita. Nenhuma casa nova (só prédios).
- **Arena**: anel próprio `Arena_Anel` (978 m, coletora 40 km/h, piso no chão 0,0) em volta do estádio, com ligações a oeste (Beco do Vento → Av. Oeste), a leste (Rua do Arco-Íris → Av. Leste), ao sul (Travessa da Garoa → Perimetral) e ao norte (Travessa da Brisa → Avenida Central, alinhada com a Avenida Céu Aberto).
- **Praça do Vento**: anel `Praca_Anel` (966 m, rua local) em volta da praça, com 96 casas em volta, e 10 ligações (`Ligacao_Praça do Vento_3…14`) para a Perimetral, a Av. Leste e a Av. Central.
- **Parque Solto**: anel `Parque_Anel` (1.056 m, coletora 40 km/h) em volta do parque, com 9 ligações (`Ligacao_Parque Solto_15…23`) para a Av. Central, a Av. Leste e a Perimetral.

## Quadras residenciais entre os bairros (resumo por zona)

As 1.517 casas novas estão listadas uma por uma em `inventario/casas.md` (e `inventario/casas.json`). Elas foram colocadas nas quadras abertas pela malha de 07/10
(lotes `Quadras_novas_lotes`) e nos bairros que tinham casas. Grupos na cena (`ReeloCityBairros/CasasNovas`): `Quadras_T07` (599), `Quadras` (470), `Vila_O12I` (278, casas da Praça do Vento/Parque Solto/leste), `LajeNova_Favela` (168), `Praca` (1) e `LajeNova` (1).

Modelos (descrição do inventário):

- **Vila_Casa2**: Casa da Vila tipo 2 — sobrado estreito (≈4,5 × 6 m), escala 0,58.
- **Vila_Casa1**: Casa da Vila tipo 1 — sobrado de bairro (≈5,5 × 7,4 m), escala 0,48 do modelo baixado.
- **Vila_Casa3**: Casa da Vila tipo 3 — casa térrea/sobrado de 7,9 × 12 m, alt. 7,5 m, fachada com parede pintada.
- **Praca_Casa2_LP**: Mansão (Casa2 da Praça, versão leve) — terreno murado 37 × 30 m com piscina e gramado.
- **Mecanica**: Oficina mecânica — 7,7 × 12 m.
- **Loterica**: Lotérica (marca fictícia) — 7,4 × 3,5 m.
- **Galpao**: Galpão — 12,2 × 15,7 m.
- **Favela_tipo_A**: Barraco/casa de favela tipo A (alvenaria sem reboco ou rebocada, laje), cor #d9b48a.
- **Favela_tipo_D**: Barraco/casa de favela tipo D (alvenaria sem reboco ou rebocada, laje), cor #93c793.
- **Favela_tipo_B**: Barraco/casa de favela tipo B (alvenaria sem reboco ou rebocada, laje), cor #efe9dc.
- **Favela_tipo_C**: Barraco/casa de favela tipo C (alvenaria sem reboco ou rebocada, laje), cor #7fb0d8.
- **LP_Predio1**: Prédio residencial Predio1 — 24 × 14 m, alt. 14 m.
- Cores de parede das casas da Vila: azul-claro #9cc9e6, verde-claro #b8d08d, rosa #e9a3a0, coral/salmão #e8836b, amarelo-mostarda #f2c14e ou a cor original do modelo; favela: #efe9dc (creme), #d9b48a (bege), #e8a39a (rosa), #7fb0d8 (azul), #f2c46a (amarelo), #93c793 (verde).

| Zona (campo `zona`) | Casas | Modelos | Cores mais comuns | Ruas principais |
|---|---|---|---|---|
| Quadras ao norte de Laje Nova | 149 | Vila_Casa1 67, Vila_Casa2 55, Vila_Casa3 12, Favela_tipo_B 7, Favela_tipo_D 4, Favela_tipo_A 3, Mecanica 1 | rosa (#e9a3a0) 30, verde-claro (#b8d08d) 29, azul-claro (#9cc9e6) 20 | Rua do Cabresto (Rua_local_3) 75, Avenida Perimetral (Avenida Perimetral) 28, Rua da Aceroleira (Rua_Alta_Norte) 28 |
| Laje Nova | 141 | Favela_tipo_D 57, Favela_tipo_B 57, Favela_tipo_A 21, Favela_tipo_C 5, LP_Predio1 1 | #efe9dc 31, #d9b48a 25, #e8a39a 24 | Rua da Vareta (LN_Rua_Baixa) 44, Rua da Brisa Leve (LN_Rua_Media) 26, Rua dos Pardais (LN_Rua_Alta) 18 |
| Quadras ao oeste de Vila do Reelo | 111 | Vila_Casa2 64, Vila_Casa1 41, Vila_Casa3 6 | rosa (#e9a3a0) 26, cor original do modelo 21, azul-claro (#9cc9e6) 21 | Rua da Lua Cheia (Rua_local_0) 64, Avenida do Carretel (Av_Anel_Vila) 33, Beco do Vento (Rua_local_1) 8 |
| Quadras ao noroeste de Laje Nova | 100 | Vila_Casa1 50, Vila_Casa2 35, Vila_Casa3 8, Favela_tipo_B 3, Favela_tipo_D 3, Favela_tipo_A 1 | coral/salmão (#e8836b) 19, azul-claro (#9cc9e6) 17, verde-claro (#b8d08d) 17 | Rua do Cabresto (Rua_local_3) 48, Avenida Perimetral (Avenida Perimetral) 37, Rua da Aceroleira (Rua_Alta_Norte) 12 |
| Quadras ao noroeste de Centro | 88 | Vila_Casa1 43, Vila_Casa2 39, Vila_Casa3 6 | azul-claro (#9cc9e6) 24, verde-claro (#b8d08d) 16, cor original do modelo 14 | Rua do Cabresto (Rua_local_3) 41, Avenida Perimetral (Avenida Perimetral) 26, Avenida Oeste (Av. Oeste) 15 |
| Praça do Vento | 87 | Vila_Casa1 36, Vila_Casa2 36, Vila_Casa3 15 | rosa (#e9a3a0) 17, coral/salmão (#e8836b) 16, cor original do modelo 16 | Rua da Rabiola (Praca_Anel) 35, Avenida Central Reelo (Avenida Central Reelo) 28, Avenida Leste (Av. Leste) 5 |
| Quadras ao sudoeste de Laje Nova | 86 | Vila_Casa1 43, Vila_Casa2 41, Vila_Casa3 2 | verde-claro (#b8d08d) 18, amarelo-mostarda (#f2c14e) 17, coral/salmão (#e8836b) 16 | Rua da Rabiola (Rua_local_9) 39, Avenida Central Reelo (Avenida Central Reelo) 22, Rua das Mangueiras (Rua_local_10) 19 |
| Quadras ao nordeste de Vila do Reelo | 70 | Vila_Casa1 45, Vila_Casa2 20, Vila_Casa3 5 | coral/salmão (#e8836b) 14, amarelo-mostarda (#f2c14e) 14, cor original do modelo 12 | Rua da Rabiola (Rua_local_9) 27, Rua da Vila (prolongada) (Ligacao_Vila_0) 23, Rua da Vila (prolongada) (Vila_Avenida) 14 |
| Quadras ao noroeste de Vila do Reelo | 67 | Vila_Casa1 33, Vila_Casa2 31, Vila_Casa3 3 | amarelo-mostarda (#f2c14e) 13, verde-claro (#b8d08d) 12, rosa (#e9a3a0) 12 | Rua da Rabiola (Rua_local_9) 22, (sem rua) (-) 18, Rua da Vila (prolongada) (Vila_Avenida) 10 |
| Quadras ao sudeste de Praça do Vento | 67 | Vila_Casa2 27, Vila_Casa1 26, Vila_Casa3 14 | coral/salmão (#e8836b) 19, amarelo-mostarda (#f2c14e) 15, azul-claro (#9cc9e6) 13 | Avenida Perimetral (Avenida Perimetral) 32, Rua da Rabiola (Praca_Anel) 31, Rua do Arco-Íris (Ligacao_Praça do Vento_9) 4 |
| Quadras ao sul de Laje Nova | 66 | Vila_Casa2 33, Vila_Casa1 30, Vila_Casa3 2, Galpao 1 | cor original do modelo 15, azul-claro (#9cc9e6) 15, rosa (#e9a3a0) 15 | Rua da Rabiola (Rua_local_9) 32, Avenida Central Reelo (Avenida Central Reelo) 18, Rua dos Coqueiros (Rua_local_11) 16 |
| Quadras ao sudeste de Laje Nova | 64 | Vila_Casa1 34, Vila_Casa2 26, Vila_Casa3 4 | cor original do modelo 14, azul-claro (#9cc9e6) 13, amarelo-mostarda (#f2c14e) 10 | Rua da Rabiola (Rua_local_9) 23, Avenida Central Reelo (Avenida Central Reelo) 22, Rua do Flamboyant (Rua_local_12) 17 |
| Quadras ao norte de Vila do Reelo | 60 | Vila_Casa1 30, Vila_Casa2 24, Vila_Casa3 5, Loterica 1 | amarelo-mostarda (#f2c14e) 14, cor original do modelo 13, verde-claro (#b8d08d) 9 | Rua da Rabiola (Rua_local_9) 32, Rua da Vila (prolongada) (Vila_Avenida) 28 |
| Quadras ao leste de Vila do Reelo | 59 | Vila_Casa1 32, Vila_Casa2 22, Vila_Casa3 5 | cor original do modelo 13, rosa (#e9a3a0) 13, azul-claro (#9cc9e6) 9 | Rua das Bananeiras (Rua_local_7) 58, Rua da Arraia (Rua_local_8) 1 |
| Parque Solto | 51 | Vila_Casa2 20, Vila_Casa1 20, Vila_Casa3 8, Praca_Casa2_LP 3 | azul-claro (#9cc9e6) 11, amarelo-mostarda (#f2c14e) 10, cor original do modelo 9 | Avenida Perimetral (Avenida Perimetral) 19, Rua da Laje (Ligacao_Parque Solto_21) 9, Rua da Caixa d'Água (Ligacao_Parque Solto_22) 7 |
| Quadras ao sul de Praça do Vento | 50 | Vila_Casa1 20, Vila_Casa2 18, Vila_Casa3 12 | rosa (#e9a3a0) 15, amarelo-mostarda (#f2c14e) 10, verde-claro (#b8d08d) 8 | Avenida Perimetral (Avenida Perimetral) 21, Rua da Rabiola (Praca_Anel) 16, Rua do Samba (Ligacao_Praça do Vento_4) 13 |
| Quadras ao oeste de Arena Reelo | 41 | Vila_Casa1 24, Vila_Casa2 16, Vila_Casa3 1 | cor original do modelo 9, amarelo-mostarda (#f2c14e) 9, verde-claro (#b8d08d) 9 | Avenida Oeste (Av. Oeste) 18, Rua da Arraia (Rua_local_8) 8, Rua da Rabiola (Rua_local_9) 6 |
| Quadras ao sudoeste de Vila do Reelo | 35 | Vila_Casa2 19, Vila_Casa1 14, Vila_Casa3 2 | cor original do modelo 9, coral/salmão (#e8836b) 8, azul-claro (#9cc9e6) 6 | Avenida do Carretel (Av_Anel_Vila) 30, Rua do João-de-barro (Rua_local_2) 3, Rua da Lua Cheia (Rua_local_0) 2 |
| Quadras ao sudeste de Vila do Reelo | 26 | Vila_Casa1 17, Vila_Casa2 7, Vila_Casa3 2 | rosa (#e9a3a0) 6, coral/salmão (#e8836b) 5, amarelo-mostarda (#f2c14e) 5 | Rua das Bananeiras (Rua_local_7) 22, Avenida do Carretel (Av_Anel_Vila) 4 |
| Quadras ao leste de Praça do Vento | 24 | Vila_Casa1 9, Vila_Casa2 9, Vila_Casa3 6 | coral/salmão (#e8836b) 6, cor original do modelo 6, verde-claro (#b8d08d) 4 | Avenida Perimetral (Avenida Perimetral) 7, Rua da Rabiola (Ligacao_Praça do Vento_10) 6, Rua da Rabiola (Praca_Anel) 5 |
| Quadras ao nordeste de Laje Nova | 21 | Vila_Casa1 8, Vila_Casa2 6, Favela_tipo_D 4, Favela_tipo_B 2, Favela_tipo_A 1 | rosa (#e9a3a0) 5, amarelo-mostarda (#f2c14e) 4, verde-claro (#b8d08d) 2 | Rua da Aceroleira (Rua_Alta_Norte) 12, Rua do Cabresto (Rua_local_3) 8, Rua do Flamboyant (Rua_local_6) 1 |
| Quadras ao sudoeste de Praça do Vento | 16 | Vila_Casa2 7, Vila_Casa1 6, Vila_Casa3 3 | coral/salmão (#e8836b) 5, cor original do modelo 3, verde-claro (#b8d08d) 3 | Rua da Rabiola (Praca_Anel) 9, Avenida Leste (Av. Leste) 6, Rua da Linha (Ligacao_Praça do Vento_3) 1 |
| Quadras ao sudoeste de Arena Reelo | 15 | Vila_Casa1 9, Vila_Casa2 5, Vila_Casa3 1 | coral/salmão (#e8836b) 4, cor original do modelo 4, amarelo-mostarda (#f2c14e) 2 | Avenida Oeste (Av. Oeste) 9, Rua das Bananeiras (Rua_local_7) 4, Avenida do Carretel (Av_Anel_Vila) 2 |
| Quadras ao sudeste de Arena Reelo | 10 | Vila_Casa2 4, Vila_Casa1 3, Vila_Casa3 2, Praca_Casa2_LP 1 | cor original do modelo 3, coral/salmão (#e8836b) 2, verde-claro (#b8d08d) 2 | Rua da Linha (Ligacao_Praça do Vento_3) 7, Avenida Perimetral (Avenida Perimetral) 3 |
| Quadras ao leste de Parque Solto | 8 | Vila_Casa2 4, Vila_Casa1 3, Vila_Casa3 1 | coral/salmão (#e8836b) 2, verde-claro (#b8d08d) 2, azul-claro (#9cc9e6) 2 | Avenida Perimetral (Avenida Perimetral) 7, Rua das Amendoeiras (Parque_Anel) 1 |
| Quadras ao nordeste de Parque Solto | 3 | Vila_Casa1 2, Vila_Casa2 1 | verde-claro (#b8d08d) 1, rosa (#e9a3a0) 1, azul-claro (#9cc9e6) 1 | Avenida Perimetral (Avenida Perimetral) 3 |
| Quadras ao leste de Arena Reelo | 1 | Vila_Casa3 1 | rosa (#e9a3a0) 1 | Rua do João-de-barro (Ligacao_Praça do Vento_7) 1 |
| Quadras ao noroeste de Arena Reelo | 1 | Vila_Casa2 1 | amarelo-mostarda (#f2c14e) 1 | Rua da Rabiola (Rua_local_9) 1 |

Destaques nas quadras (casas especiais que estão no inventário): uma **Lotérica** (marca fictícia) na Rua da Vila; uma **Oficina mecânica** e um **Galpão** nas quadras ao norte/sul da Laje Nova (Rua do Cabresto / Rua da Rabiola); um **prédio residencial LP_Predio1** na Rua Baixa da Laje Nova; e **mansões** `Praca_Casa2_LP` (terreno murado 37 × 30 m com piscina e gramado) na Perimetral e nas ligações do Parque Solto.

## Fontes consultadas

- C:\Users\USURIO~2\AppData\Local\Temp\claude\9755f735e9a4ba49\d65b26cd-65d9-4517-8167-c597bfb7a556\scratchpad\mapa\eixos.json (105 eixos)
- C:\Users\USURIO~2\AppData\Local\Temp\claude\9755f735e9a4ba49\d65b26cd-65d9-4517-8167-c597bfb7a556\scratchpad\mapa\cena.json e arvore.txt (cena atual)
- D:\Pipa Verse\Pipa-Verse\tools\malha\unity\malha_viaria.json (_sinais, _cruz_semaforo, _arvores, _predios_removidos/recuados, malhas)
- D:\Pipa Verse\Pipa-Verse\tools\malha\padrao_viario.py (seções, sinalização, velocidades)
- D:\Pipa Verse\Pipa-Verse\PipaVerse-Unity63\Assets\PipaVerse\Resources\Trafego\rede_trafego.json (faixas, nós, semáforos, rotatórias, postes)
- D:\Pipa Verse\Pipa-Verse\PipaVerse-Unity63\Assets\PipaVerse\Resources\Trafego\nomes_ruas.json (nomes no jogo)
- D:\Pipa Verse\Pipa-Verse\tools\gta4\nomes_ruas\gerar_nomes_ruas.py
- D:\Pipa Verse\Pipa-Verse\design\mapa\cerebro_reelo_city\inventario\casas.json e casas.md
- C:\Users\Usuário\.claude\projects\D--Pipa-Verse-Pipa-Verse\memory\pipa-verse-malha-viaria.md
- C:\Users\Usuário\.claude\projects\D--Pipa-Verse-Pipa-Verse\memory\pipa-verse-ruas-texturas.md
- C:\Users\Usuário\.claude\projects\D--Pipa-Verse-Pipa-Verse\memory\pipa-verse-carros-trafego.md
- C:\Users\Usuário\.claude\projects\D--Pipa-Verse-Pipa-Verse\memory\feedback-nada-na-rua.md
- C:\Users\Usuário\.claude\projects\D--Pipa-Verse-Pipa-Verse\memory\pipa-verse-mapa-gps.md
- C:\Users\Usuário\.claude\projects\D--Pipa-Verse-Pipa-Verse\memory\pipa-verse-ruas-laje-nova-r1.md
