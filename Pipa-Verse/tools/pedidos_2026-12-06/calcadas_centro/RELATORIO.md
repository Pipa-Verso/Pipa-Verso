# Calçadas do Centro sem calçada — RELATÓRIO (06/12/2026)

Pedido do Eduardo: *"tem um monte de calçada no centro sem calçada"* (visto no jogo compilado).

## 1. Qual dos dois casos: CENA (fonte), não pipeline de build
- O defeito está nas **malhas da fonte** (`PipaVerse-Unity63`). A cópia de build `D:/Pipa Verse/PipaVerse-Web` tem os mesmos buracos
  (mesmo `indexCount` nas mesmas submalhas, sincronizada em 03/12 12:12). As calçadas de quadra do Centro (`Calcada_quadra_N`, < 160 m)
  **não** são recortadas por célula pelo `WebSetoresCenas.RecortarPisos` (só pisos > 160 m). O recorte por célula não perde triângulos:
  cada um vai inteiro para a célula do seu centro. **Nada a corrigir em `tools/web/*.cs`.**
- **Causa (git):** o item 04 de 02/12 (`tools/pedidos_2026-12-02/04_mancha_azul/item04_centro_apagar.py`, commit `cf14ffaf8`) apagou a
  submalha 0 (slot do material azul `Rua_Calcada_Centro`) de 14 calçadas `Bairro_Centro/Calcada_quadra_N` e do visual da 15. Esses
  2.556 triângulos eram o **tampo e as guias** que o 7b (30/11, peças contínuas) tinha posto no slot errado. O relatório do item 04 dizia
  que havia chão embaixo de 100 %. Não havia:
  * **quadra 15 inteira** ficou sem calçada (aparece o `Asfalto_base`, 15 cm abaixo);
  * nas outras 13 quadras, os 2.556 triângulos eram **paredes de guia** (meio-fio, y −0,08…0,15). A beira da calçada ficou aberta.
- **Achado no caminho (também calçada faltando):** 4 sobras das ruas internas velhas do Centro (`Bairro_Centro/Rua_SO_v3`,
  `Rua_SO_h3_1`, `Rua_NE_h1b_1`, `Rua_SO_v2`, Recortes de out/2026, y 0,004) aparecem como **vala com fundo de asfalto dentro da
  calçada**, 15 cm abaixo do tampo. Há ainda um buraco de 0,25 m² sem nada embaixo.

## 2. Trechos achados (coordenadas de mundo, x/z em m)
Ferramentas, todas SÓ LEITURA da cena e das malhas do disco: `cena_na_caixa.py` (caixa 180–560), `achar_trechos.py` (beira de asfalto
sem calçada, passo 0,5 m), `guias.py` (beira com calçada mas sem face de guia), `paredes.py` (guias apagadas), `valas.py` (asfalto
velho à mostra dentro da calçada) e `buracos.py` (buracos da calçada e o que tem em cima).

| # | Onde | x | z | Tamanho | O que era |
|---|---|---|---|---|---|
| T1 | quadra 15 (L, entre Bulevar e Av. Central) | 268,2–360,2 | 333,9–396,0 | **208 m de beira de rua**, 4.183 m² | calçada inteira apagada (item 04) |
| G1 | quadra 21, balão do retorno (norte) | 281,1–285,6 | 480,4–486,6 | 8,5 m | guia apagada |
| G2 | quadra 21, balão do retorno (sul) | 281,1–285,6 | 472,2–478,4 | 8,5 m | guia apagada |
| G3 | quadra 20/21, boca do retorno | 271,3–273,7 | 471,1–471,8 e 487,0–487,6 | 2 × 3,0 m | guia apagada |
| G4 | quadra 8, esquina sul | 358,4–358,7 | 275,3–275,7 | 1,0 m | guia apagada |
| G5 | quadra 22 | 402,4–403,5 | 476,3 | 1,5 m | guia apagada |
| V1 | quadra 8 (vala `Rua_SO_v3`) | 342,7–343,2 | 275,3–308,6 | 0,5 × 33 m, 15,2 m² | asfalto velho dentro da calçada |
| V2 | entre quadras 7 e 12 (vala `Rua_SO_h3_1`) | 271,2–312,5 | 297,5–298,0 | 0,25 × 41 m, 10,4 m² | asfalto velho dentro da calçada |
| V3 | quadra 22 (poço `Rua_NE_h1b_1`) | 402,2–404,2 | 476,0–478,2 | 4,0 m² | asfalto velho dentro da calçada |
| V4 | quadra 7 (`Rua_SO_v2`) | 313,5–315,5 | 300,8–301,0 | 0,47 m² | asfalto velho dentro da calçada |
| V5 | quadra 12 | 308,7–309,0 | 304,1–305,2 | 0,25 m² | buraco sem nada embaixo |

Ficaram como estão (conferido, não é calçada faltando): 4 buracos debaixo de prédios (`Predio_Q21_045`, `Q7_024`, `Q4_015`, `Q9_013`),
2 das lojas Reelo Bikes/Skate, 2 debaixo de `PrediosReais/LP_Predio_Q20_113` e `PrediosNovos/LP_B75_one_facade_building` (apoiados na
`Rua_NO_v1` a y 0,02, que por isso fica), e 6 cobertos pelo `Lotes_predios_removidos`.

## 3. Correção (geradores, sem recorte sobre recorte)
1. **`restaurar.py`** (mesma regra do T06b de 26/11): a geometria contínua do 7b volta inteira, só que no slot do material neutro do
   próprio renderer (submalha 1 = `Meio_fio.002`, o material das calçadas vizinhas do Centro), com o UV de mundo /1,5 das vizinhas.
   Fonte: as malhas de antes do item 04 (`04_mancha_azul/antes/centro_apagar/`). Só vale se os vértices de hoje forem byte a byte os de
   lá e as outras submalhas iguais (conferido). **2.555 triângulos voltam e 1 não volta (já havia cópia). Nenhum vértice movido. O slot azul fica vazio.**
2. **`preencher_valas.py`:** cada buraco da calçada que não é lote nem tem prédio em cima, mais o que aparece de cada sobra de
   asfalto velho, vira **tampo** da quadra que o cerca. O tampo usa o polígono exato com os vértices das bordas vizinhas, Delaunay restrito, y 0,15 = tampo
   vizinho, slot neutro, normal (0,1,0), UV de mundo /1,5. Onde encosta na pista ganha a parede da guia (0,76 m na V1). As paredes que forravam
   a vala ficariam enterradas e saem do índice (q7 358, q8 4, q12 14, q22 8 triângulos). As 4 sobras de asfalto velho são **apagadas**
   (malha vazia, como as outras ~45 `Rua_*` do Centro). O visual e o colisor delas são a mesma malha.
3. **Colisão = visual:** 19 das 21 calçadas do Centro já usam a própria malha como colisor. As quadras 4 e 22 usavam uma cópia velha
   de face dupla (`Colisao_T14/FaceDupla/*_T14dupla`), sem o que voltou e sem o tampo novo da V3 → `calcada_centro_colisor.cs` passa o
   `MeshCollider` delas para a malha do `MeshFilter` (cena). Na 15, o visual (`Calcada_quadra_15_t18`) e o colisor
   (`Recortes/Bairro_Centro_Calcada_quadra_15`) recebem os mesmos 684 triângulos (702 = 702).

## 4. Conferência (`python conferir.py` — reprova com saída 1)
Rodada contra as malhas JÁ GRAVADAS em `Assets` (06/12 13:16), depois de aplicar:

| Conferência | Antes | Depois |
|---|---|---|
| a) trechos de beira de asfalto **sem calçada** (≥ 1 m) | 1 (T1, 208 m) | **0** (0,0 m; pontinhos < 1 m: 0) |
| b) paredes de guia apagadas pelo item 04 ainda sem parede no lugar | 2.556 tri | **0** |
| c) triângulos de calçada **sobre o asfalto** (pista à mostra) | — | **0** |
| d) camada dupla (tampo novo sobre outro chão) | — | **0,000 m²** |
| e) q15: triângulos do visual × colisor | — | **702 = 702** (0 diferentes) |
| f) triângulos no slot azul `Rua_Calcada_Centro` | 0 | **0** |
| g) valas de asfalto velho à mostra dentro da calçada | 5 (30,3 m², V1–V5) | **0** (0,00 m²) |
| h) beira de asfalto com calçada SEM face de guia a ≤ 10 cm | 25,5 m (G1–G5) | **0,0 m** (de 6.488 m) |

**RESULTADO: APROVADO.** Mesma altura (tampo y 0,15 = vizinhas), mesmo material (`Meio_fio.002`, slot 1 do próprio renderer),
mesmo UV de mundo /1,5, nada sobre o asfalto, nada dentro de prédio (buracos sob prédios/lojas ficaram de fora, ver §2).

## 5. Aplicação no Unity (com a trava)
- Trava `tools/.trava_unity` pega 12:57 ("calcadas centro 06/12"), depois que o agente dos postes soltou. Unity fechado para gravar.
- `python aplicar.py --aplicar`: as **19 malhas** gravadas (14 `Recortes/Bairro_Centro_Calcada_quadra_N`, `MalhasCortadas/Calcada_quadra_15_t18`,
  4 sobras `Recortes/Bairro_Centro_Rua_{SO_v3,SO_h3_1,NE_h1b_1,SO_v2}`), conferindo o md5 de partida de cada uma.
  Cópias de antes em `antes/` (+ `antes/md5_aplicar.json`). Desfazer: `python aplicar.py --desfazer`.
- Cena: cópia `antes/ReeloCity_antes_colisor_2026-12-06.unity`; `calcada_centro_colisor.cs` (simular → aplicar):
  `achados 2 trocados 2`, `cena salva: True` (`colisor_log.txt`). Diferença na cena = **2 linhas** (`m_Mesh` dos `MeshCollider`
  de `Calcada_quadra_4` e `Calcada_quadra_22`, agora a malha do visual). As malhas `_T14dupla` continuam usadas pelas quadras 3 e 10, não foram mexidas.
- Unity fechado (13:15, processo saiu) e trava movida para `trava_solta_1315/`. Nenhum Play, nenhuma build compilada.
- **Setores:** NÃO regerados por mim. As 19 malhas são os mesmos `.asset` que os setores referenciam (entram sozinhas); a troca dos
  2 colisores é mudança de cena → regerar os setores **uma vez só no fim**, junto com os postes (`tools/ue/rs/o12f_gerar_cidade.cs`).

## 6. Provas
- Plantas (malha do disco, vista de cima): `plots/antes_centro_geral.png` × `plots/depois_centro_geral.png`,
  `plots/antes_quadra15.png` × `depois_quadra15.png`, `antes_quadra7_guia.png` × `depois_quadra7_guia.png`,
  `antes_valas_q7_q8.png` × `depois_valas_q7_q8.png`.
- Fotos da câmera de edição (cena aberta, sem Play), 7 pares em `production/qa/evidence/build-2026-12-06/`:
  `calcada_centro_{antes,depois}_{1_quadra15_bulevar, 2_quadra15_esquina_L, 3_quadra16_guia, 4_quadra7_guia, 5_vala_quadra7_12,
  6_vala_quadra8, 7_topo_quadra15}.png`. Na 1 e na 7 a quadra 15 passa de asfalto puro para calçada inteira com guia; na 6 a vala escura
  ao pé da parede da quadra 8 some.

## 7. Commit
Commit `229f6fb5e` (sem push): 19 malhas, 2 linhas da cena, esta pasta (sem `antes/`, caches `_*.pkl`, `guid_mapa.json` e `novos/`) e as 14 fotos.
