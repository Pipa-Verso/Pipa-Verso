# t24 — chão do prédio (12/11/2026)

**Pedido do Eduardo:** "Esse chão tem que remover do prédio e deixar somente o prédio em cima da calçada."
Imagem: `tools/agentes_12-11/imagens/t24_chao_do_predio.png`.

## Causa
É o prédio `203_genipabu_build` (Bairro_Centro/PrediosNovos/Predio_203_genipabu_build). O .glb do Sketchfab trouxe o lote
inteiro junto: uma placa de 35,2 x 22,0 m e 0,68 m de altura (`Mesh2306_Color_M04_0` = laterais da placa), a rua cinza
(`Mesh2306___0`, 159 m², a 0,68 m) e a calçada branca (triângulos baixos do `Mesh2306_FrontColor_0`, ~690 m² por face).
A limpeza de 19/10 (`tools/predios_centro/b_limpar_um_a_um.py`) só tirava as peças pelo NOME (road/calçada/ground...),
e essas peças têm nomes genéricos, por isso ficaram.

## Onde procurei
Os 36 .glb de `Assets/PipaVerse/Cenario/ReeloCity/PrediosCentro` (+ T31/), lidos direto do disco (`glb_chao.py`, `varrer.py`,
`niveis.py` nesta pasta: área horizontal baixa por nó e altura da placa) → `varredura_glb.txt`; fotos dos modelos limpos
(`fotos/folha_candidatos*.jpg`); as instâncias na cena `ReeloCity.unity` (grep das instâncias `Predio_<glb>`).
Os 45 de `PrediosCentro/Reais` (feitos por nós) e os 11 `T31_*` (o "Terreo" de pedra de 1,1 m é o térreo do prédio) NÃO têm lote.

## Prédios com o mesmo problema (todos no plano `plano.txt`)
| prédio | o que sai | altura da placa |
|---|---|---|
| 203_genipabu_build (o da foto) | placa + rua + calçada | 0,68 m |
| 83_residential_complex | placa preta `Object_10` | 0,96 m |
| 99_tower_residential | calçadas `Plane001/002` + meios-fios `Line196/197` | 0,63 m |
| 137_pr_dio_para_sketchfab | lote redondo com rua `Cube_Mat.2_0`, `Cube_Mat.3.1_0` (+ rodapés Z deles) | 0,51 m |
| 167_a_bim_solution | placa com estacionamento `Cube__0` | 0,73 m |
| 111_residential_complex | embasamento preto `Box625` | 2,84 m |
| 73_residential_complex | embasamento preto `Box326` | 2,30 m |
| 118_residential_complex | embasamento escuro `Object_31` | 3,39 m |
| B154_predio_2 | duas calçadas `pCube21/pCube1_calçada` | 0,65 m |
| B75_one_facade_building | piso de cimento `Object_4` | 0,05 m |
| 52_residential_complex | placa de 0,18 m dentro do `Object_10` (aparada) | 0,18 m |
| 95_residential_complex | placa de 0,61 m dentro do `Object_34` (aparada) | 0,61 m |
| 248_classic_argentine_corner | calçada de esquina de 0,30 m dentro do `Object_3/4` (aparada) | 0,30 m |

Ficam como estão (o "baixo" é parte do prédio): 117 (térreo azul), 190 (base laranja), 55 (piso do térreo), 72, 96 (muro),
B58, libertad, 15, 70, 93, 3_old, T31_*.

## O que faz (`tools/ue/rs/t24_cena.cs`, uma chamada, fora do Play)
1. Nó inteiro do lote → APAGADO da instância (com a cópia `_LOD1` e os `Z_Rodape` dele); nó misto → malha nova sem os
   triângulos abaixo do corte (`PrediosCentro/SemChao/*.asset`, LOD0 e LOD1, MeshCollider junto). LODGroup sem renderer nulo.
2. Assenta: altura de referência = maior entre o topo da placa e o pé do que ficou; a calçada real é medida com 24 raios em
   volta do prédio (1,2 m fora, ignorando o próprio prédio, mediana); o prédio desce até a referência ficar na calçada.
3. Proteção: prédio com chão não medido, calçada irregular (>0,8 m), deslocamento > 4 m ou nó faltando é PULADO e listado.
4. Estado anterior (posição + nós) em `antes/estado_antes_aplicar.txt` para desfazer.

## Status
- Script compilado (0 erros) às 20:1x; comando entregue ao coordenador em `tools/agentes_12-11/LOTE_status.txt` (linha t24 CENA).
- APLICADO: aguardando o lote do coordenador (saída em `aplicar_saida.txt`).
- Prova no Play: `bash rs.sh t24_prova.cs 60` → `fotos/depois_<glb>.png` + `fotos/depois_log.txt` (base × calçada, placas restantes).
- ANTES: a foto do Eduardo (não houve Play meu antes do método novo); os números do antes estão em `varredura_glb.txt`/`antes/`.
- Observação: o NavMesh baked não muda sozinho (as placas saem; o caminho dos NPCs não depende delas).

## Fase B (22:00) — veredito: **FALHOU** (avaliação 12/11, 23:xx)
- O prédio da foto do Eduardo NÃO foi consertado. `aplicar_saida.txt`: 8 dos 13 prédios foram PULADOS com "calçada irregular (>0,8 m)",
  inclusive o `203_genipabu_build` da foto (e 83, 137, 73, 118, B154, 95, 248). Só 99, 167, 111, B75 e 52 foram aplicados.
  Na prova (fotos/depois_log.txt) o 203 continua com base −0,147 (a mesma de antes) e 2 placas largas.
- Causa: `tools/ue/rs/t24_cena.cs:116` pula se max−min dos 24 raios em volta > 0,8 m. Basta UM raio bater num vizinho/poste (no 203 o
  máximo foi 16,35 m; a mediana é 0,151 em todos) para pular o prédio.
- A prova também mediu mal: "base" somava LOD1 e Z_Rodape (o 167 deu −10,95 m) e "placas largas" contava telhado.
- FOTOS: TODAS as fotos da fase B deste tópico mostram o rosto do Digo ("Esse é o Marreco..."), não o alvo: o Dialogo.LateUpdate (Scripts/Demo/Dialogo.cs:326-367) toma a Camera.main enquanto a fala está aberta, por cima do ConferirOlhar/CameraCinema.
- Rodada 2 (pronta, compilada fora do Unity com csc 0 erros):
  - `tools/ue/rs/t24_cena2_sim.cs` / `t24_cena2_apl.cs`: mesma lógica do t24_cena, regra nova = pula só se < 16 dos 24 raios ficam a ±30 cm
    da mediana; roda SÓ nos 8 pulados (`rodada2/plano2.txt`; B154 só com o pCube1_calçada, o pCube21 o t21 já apagou; regex sem vírgula);
    acha o prédio por `PrediosNovos/Predio_<glb>` (o t21 desempacotou o B154). Os 5 já aplicados não são tocados (o 52 seria aparado de novo).
    Saída `rodada2/simular2_saida.txt`, `aplicar2_saida.txt`, `estado_antes_aplicar2.txt`; cópia da cena em `rodada2/ReeloCity_antes_r2.unity`.
  - `rodada2/aplicar.sh` (fora do Play, com critério de parada) e `tools/ue/rs/t24_prova2.cs` + `rodada2/prova.sh`. A prova2 aborta se a fala continuar aberta, ainda desliga o Dialogo (e esconde o cartão) só durante as fotos, anota em cada foto onde a câmera estava e o ângulo do alvo ("FORA DO QUADRO" = foto não vale) e devolve o jogador em chão seco.

## Fase C (00:00) — veredito: **FALHOU (1 de 13: o 95) + fotos inválidas** (avaliação 13/11)
- Rodada 2 aplicada (23:48): 7 dos 8 prédios pulados foram consertados, INCLUSIVE o 203 da foto do Eduardo (placa + rua apagadas, calçada
  aparada a 0,70 m, prédio desceu 0,402 m). Prova2 (fotos/r2_log.txt 00:24): 12 de 13 com "placas no chão restantes 0" (137 e 73 têm 1 cada,
  mas medi no .glb: `Instance_11_Mat.3_0` do 137 = degraus/canteiros de 0,49–0,68 m que ficavam EM CIMA da placa, e `Shape016` do 73 =
  patamar de 2,30–2,75 m em cima do embasamento — partes do prédio, agora na calçada).
- FALHOU: o `95_residential_complex` foi pulado de novo ("só 13 de 24 raios a ±30 cm da mediana": 11 raios caem em vizinhos). A placa de
  0,61 m dele continua (no .glb: 136 triângulos do Object_34 com topo ≤ 0,62 m, 602,9 m² de faces horizontais).
- 248_classic (pergunta do coordenador): CERTO. Simulei o corte fora do Unity no .glb (mesmos números do Unity: Object_3 28.501 e Object_4
  4.686 triângulos): o que saiu é só o que fica todo abaixo de 0,31 m — 25.166 triângulos HORIZONTAIS (188,6 m², o piso/calçada do lote:
  a calçada de pedra é muito detalhada) e 3.335 verticais (11,6 m² ≈ perímetro 59 m × 0,2 m = as faces do meio-fio). O que fica vai de
  x −7,5…8,3 / z −6,6…6,2 (a faixa de calçada de 0,4–0,8 m em 2 lados saiu) e 932 triângulos de parede atravessam o corte (paredes
  inteiras, só enterradas). "base −0,160" = 0,150 − 0,31: o pé das paredes está 31 cm DENTRO da calçada (não aparece), não flutua.
- FOTOS NÃO VALEM: o cartão "Clique para jogar" cobre o centro = exatamente a base dos prédios; no 203 a câmera ficou atrás de um prédio vizinho.
- Rodada 3: `tools/ue/rs/t24_cena3_sim.cs`/`_apl.cs` só para o 95 (chão = grupo mais baixo das 24 amostras com ≥ 8 raios; no 95 = 0,151),
  `rodada3/plano3.txt`, `rodada3/aplicar.sh` (fora do Play, para sozinho se o 95 for pulado); `tools/ue/rs/t24_prova3.cs` (cartão transparente,
  câmera no lado ABERTO do prédio: 14 m livres à frente) + `rodada3/prova.sh`.

## Fase D (01:45) — veredito: **PASSOU** (avaliação 13/11)
- Rodada 3 aplicada (01:36): o 95 aparado (136 triângulos da placa), cena salva, !u!115=0.
- fotos/r3_log.txt (01:54): os 13 prédios com "placas no chão restantes 0", fora o 137 e o 73, que têm 1 cada. Medi no .glb que essas duas
  peças são partes do prédio (degraus/canteiros do 137 e patamar do 73), não placa de chão. Todos com o pé no nível da calçada ou enterrado
  (−1 a −3542 mm, sem flutuar). O 95 passou de pulado para −620 mm, sem placa.
- Fotos válidas (alvo a 0–1° do centro, sem o cartão): `fotos/r3_248_classic...png` (prédio de esquina direto na calçada),
  `r3_95_...png`, `r3_118_...png` (térreo com canteiros e grade no nível da calçada).
- 203 (o da foto do Eduardo): em `r3_203_genipabu_build.png` o prédio aparece à esquerda do centro (4 andares, portões, pinheiros, igual ao
  print), com o muro e os portões direto na calçada, sem a placa elevada nem a calçada branca. No centro da foto há um bloco escuro de outro
  objeto: ele fica fora do lote do 203 (no .glb o lote vai de z −11 a +11 m em volta de (427,6; 253,9); o bloco está em z ≈ 269).
  Conferi no .glb o que sobrou do 203 acima da calçada: só degraus (cerâmica, 0,5 m²), grades (`Componente_14_*`) e portões, e nenhum piso
  largo. A placa e a rua saíram.

## Rodada LP (15/11/2026) — prédios low poly (O12G) — PROVA PRONTA, ainda NÃO rodada no Play
- Os 13 prédios deste tópico saíram INTEIROS na troca: 203, 83, 99, 137, 167, 111, 73, 118, B154, B75, 52, 95 e 248.
  No lugar deles entraram `LP_*` sem chão, com pegada só do prédio, postos no chão achado por raio.
- Análise fora do Unity (`t07_janelas_predios/rodada_lp/lp_glb_analise.py`), nos 83 LP:
  - pé da malha em y = 0 em todos (0 fora de ±2 mm);
  - 0 placa baixa larga.
- O risco que sobra está na cena, e a prova mede no Play:
  - o chão em volta do prédio;
  - fresta embaixo da parede (> 30 mm);
  - pé enterrado (> 300 mm);
  - buraco;
  - chão que só tem colisão, sem malha visível;
  - lote velho de outro objeto que sobrou.
- Prova: `bash tools/agentes_12-11/t24_chao_predio/rodada_lp/prova.sh`, que roda `tools/ue/rs/t24_prova_lp.cs` (0 erros CS).
  O resultado sai em `rodada_lp/registro.txt` (`T24_LP=PASSOU|FALHOU`), com as fotos `rodada_lp/fotos/t24lp_*` (203, 95, 248 e 118). Não há aplicar.sh.

## Rodada LP2 (16/11/2026) — análise da fase P (T24_LP=FALHOU): os 2 itens são do MEDIDOR, não há chão a apagar
- Passaram: fresta 0 (máximo 1 mm), buraco 0, pé enterrado no máximo 151 mm (limite 300), placas do LP 0.
- "chão invisível 8": todos no `LP_Predio_Q26_083`, lado x = 493,5, colisor `Calcada_quadra_26_colisor`.
  - A malha visível `Calcada_quadra_26` existe e cobre os 8 pontos. Lido do .asset `Cenario/ReeloCity/Recortes/Bairro_Centro_Calcada_quadra_26.asset` com `rodada_lp2/malha_yaml.py`: 2 triângulos a 0,1505 m em cada ponto.
  - Ela fica na cena de setor Perto_10_10, e o colisor fica no núcleo. A prova olhou 1 s depois de chegar, antes do setor do chão carregar.
- "lote velho 5": eram pedaços da malha viária cortados por célula (`Preenchimento_frestas_c_6_5` e o `_medio` dele, 2 x 2 prédios, e `Calcadas_c_-5_4`). A regra usava a caixa do objeto, que tem o tamanho da célula (50 m).
  - Nos triângulos (`Environment/Shops/Shared/MalhasCortadas/Preenchimento_frestas_t18.asset` e `Calcadas_t18.asset`), em volta do T31_B356 e do Q7_025 não há nenhum triângulo acima da calçada.
  - No `LP_residencial_a_beira-mar` é a calçada da rua (topo a 0,15 m) passando sob o prédio. A base dele está em −0,10 m, num gramado a −0,08 m. Fica como informação para a O12, e não apago: é calçada da cidade, não sobra do t24.
- Medidor corrigido em `tools/ue/rs/t24_prova_lp2.cs` (0 erros CS), rodado por `rodada_lp2/prova.sh`:
  - chão sem malha é reconferido com a câmera nele por até 4 s;
  - "lote velho" passa a contar por triângulos horizontais dentro da pegada + 3 m;
  - a malha viária vira só informativo.
- Sem aplicar.sh: nenhum objeto comprovado como sobra do t24.
