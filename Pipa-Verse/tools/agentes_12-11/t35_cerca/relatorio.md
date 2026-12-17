# t35 — "Tem essa cerca aí mas tá faltando coisa embaixo dela." (12/11/2026)

## Onde é
Imagem `tools/agentes_12-11/imagens/t35_cerca.png`: a **laje da Laje Nova** (bloco de 3,5 m com a lona azul em cima, x −109…−50,
z 369…395, topo y 15,25), cercada pela balaustrada `ReeloCityBairros/Bairro_LajeNova/Guarda_corpos`. Achei comparando a foto (lona azul,
torres de tijolo com caixa-d'água, rampa à esquerda) com fotos de modo edição. Procurei também: Cerca_pilar/Cerca_grade do Bairro_Parque,
muretas da Vila/Arena, Bairro_Praca (sem cerca), Guarda_corpos_T15_bordas.

## Causa (provada)
1. **O bloco da laje não estava lá.** `tools/ue/rs/r1_trocar.cs:101-102` (R1, 21/10) lê os `DELTA_*.bin` como **deslocamento** e soma
   à posição, mas `tools/agentes_20-10/R1/py/preparar_unity.py` (`grava_delta`) grava neles a **posição final** no mundo (V0 + D).
   Resultado: `Laje_Principal_Base` (piso + muro de 3,5 m da laje) e `Laje_Caixa_e_Floreiras` estavam em x −1422…−652, z 4808…5138
   (≈ 4,8 km longe). A balaustrada ficou no ar, 2,95 m acima do terreno de baixo (y 12,25) — o "vão embaixo da cerca".
2. **A ponta sul da balaustrada estava picada** (mesmo R1): o filtro "legit" apagou parte dos triângulos e o recuo da frente
   (368,30 → 369,85) foi feito por triângulo → balaústres/pilares rasgados, pontas soltas.
3. O mesmo erro do item 1 jogou longe `Postes_ornamentais` (27 060 vért.) e `Bandeirinhas_Patio` (11 544 vért.) da Laje Nova —
   **não mexi** (fora do tópico); o mesmo script conserta: `t35_restaura.cs` com `@OBJS@=Postes_ornamentais,Bandeirinhas_Patio`.

## O que fiz
- `tools/ue/rs/t35_restaura.cs` (aplicado 14:2x): vértices de `Laje_Principal_Base` e `Laje_Caixa_e_Floreiras` na posição final
  gravada no DELTA (mundo → local). Mesma malha/UV/materiais (LN_laje_piso / LN_muro_claro), colisor atualizado. Cena salva.
  **APLICADO 14:2x** (cena ReeloCity salva; 0 blocos `!u!115`; 0 `error CS`).
- `tools/ue/rs/t35_frente.cs` (+ `t35_frente_sim.cs` / `t35_frente_apl.cs`): **PRONTO, NÃO APLICADO** (sem vez na fila). Refaz a ponta sul
  picada da balaustrada (x −87,7…−59,2) a partir da balaustrada original do dump do R1, acompanhando a frente nova da laje.
  Rodar: na vez da fila, `bash rs.sh t35_frente_sim.cs 160` (conferir tirados/postos e "maior movimento" ≤ 1,6 m) e depois
  `bash rs.sh t35_frente_apl.cs 160`; fotos de conferência: `bash rs.sh t35_f2.cs 165` (modo edição, lista f2.txt).
  Backup do asset: `antes/R1_Bairro_LajeNova_Guarda_corpos.asset`.
- `tools/ue/rs/t35_prova.cs`: prova para o Play único do coordenador (cidade já carregada): mede a base da cerca, fotografa de baixo
  e de cima do degrau DEPOIS, desliga o bloco SÓ naquele Play para a foto ANTES, religa, devolve o jogador.
  Saída: `t35_cerca/prova.txt` + `t35_cerca/fotos/play_*.png`. (Compilação não confirmada: editor travado no Play do o12c.)
- `tools/ue/rs/t35_base.cs` (parede de contenção genérica) — não usado; ficou para os vãos pequenos se o Eduardo quiser.

## Medição (modo edição, raios na física da cena, `t35_base_sim.cs`)
- ANTES: balaustrada da laje com 1 193 arestas de base sem apoio, vão de 2,95 m (até 3,85 m) em volta da laje inteira;
  `Laje_Principal_Base` em x −1422…−652, z 4808…5138.
- DEPOIS do restauro: laje em x −109,45…−50,20, z 369,85…395,30, y 11,75…15,25 (muro de 3,5 m até 0,5 m dentro do chão).
  Sem apoio restam 102 arestas na ponta sul (x −87,6…−59,0, z 369,8…371,2) = exatamente o trecho picado que `t35_frente.cs` refaz,
  e ~25 pontinhos isolados de 1–4 arestas (pilar de canto passando poucos cm da quina do muro).
- Outras cercas iguais (Guarda_corpos_T15_bordas e pontas da Guarda_corpos em y 6,2/12,2): só pontas de pilar de 2–3 m passando
  da quina de muro sobre desnível de 6 m: (40,8…43,3; 309), (85,9…88,6; 358), (−101,2; 357,5), (−122,5…−121,2; 363,5),
  (100,7…101,1; 372,7), (105,1; 374,5), (−125,2; 364,2) — fotos `fotos/ed_c41.png`, `ed_c87.png`, `ed_cm101.png`, `ed_cm122.png`, `ed_c105.png`.
  Não mexi (não é o caso da foto; precisam de decisão: recortar a ponta ou fechar com muro).

## Fotos (modo edição, câmera temporária fora do Play)
- ANTES: `D:/Pipa Verse/Pipa-Verse/tools/agentes_12-11/t35_cerca/fotos/ed_laje_geral.png`, `ed_laje_sw.png` (cerca no ar, sombra lá embaixo)
- DEPOIS: `.../fotos/ed2_laje_geral.png`, `ed2_laje_sw.png` (laje de volta, muro embaixo da cerca), `ed2_laje_frente_baixo.png` e
  `ed2_laje_frente_cima.png` (mostram a ponta sul picada que falta aplicar), `ed2_laje_oeste_baixo.png`.
- Play: NÃO feito (fila; editor travado desde ~15:56 no Play do o12c). Prova pronta em `t35_prova.cs`.

## Observações
- A laje volta com o piso aprovado do R1 (LN_laje_piso, bege) por cima do terreno de terra/capim que aparecia no print — é o bloco
  original da Laje Nova; o capim que estava embaixo fica dentro do bloco (não aparece).
- Mesmo bug do r1_trocar.cs deixou `Postes_ornamentais` e `Bandeirinhas_Patio` da Laje Nova a ~3–5 km de distância: conserto pronto
  (`t35_restaura.cs` com `@OBJS@=Postes_ornamentais,Bandeirinhas_Patio`, simulado: nº de vértices confere), não aplicado (fora do tópico).
- `r1_trocar.cs:102` continua errado: se alguém rodar o R1 de novo, os 4 objetos voltam a ser jogados longe (trocar a soma por
  `V[i] = t.InverseTransformPoint(d)`).
- 14:04 peguei a trava sem a fila (a regra da fila chegou depois); 15:47 um laço antigo meu pegou a trava fora da fila — soltei na hora (15:48).
- ProjectSettings com M (NavMeshAreas, ProjectSettings, Quality, Timeline, VersionControl) — não fui eu (não entrei em Play).

## STATUS
PARCIAL — bloco da laje APLICADO e conferido em modo edição; ponta sul da cerca e prova no Play BLOQUEADAS pela fila da trava
(saí da fila às 17:00 para não travar ninguém; me chame de volta para aplicar `t35_frente_apl.cs` e rodar `t35_prova.cs`).

## Atualização 20:1x (decisões do coordenador)
- r1_trocar.cs:102 CORRIGIDO (DELTA = posição final: `V[i] = t.InverseTransformPoint(d)`); original em `antes/r1_trocar.cs`.
- Novo `tools/ue/rs/t35_recorte.cs` (+ _sim/_apl): recorta a cerca onde ela passa da quina do muro sobre o vazio (triângulo sem chão até
  0,5 m abaixo do fundo local da cerca, 5 raios com folga de 6 cm). Backup do T15_bordas em `antes/`.
- Laço da fila parado. O lote do coordenador aplica, na ordem: t35_restaura_apl2 → t35_frente_sim (critério) → t35_frente_apl →
  t35_recorte_sim (critério) → t35_recorte_apl; prova: t35_prova.cs. Comandos e critérios em `tools/agentes_12-11/LOTE_status.txt` (linha t35).

## Fase B (22:00) — veredito: **PROVA INVÁLIDA (fotos) — números ainda com 116 pontos sem apoio** (avaliação 12/11, 23:xx)
- Aplicado tudo do lote (restaura 21:33, frente 21:35, recorte 21:35). Números da prova (22:10): o bloco da laje está no lugar
  (Laje_Principal_Base x −109,5…−50,2, z 369,9…395,3), o jogador fica em pé nela (pés 15,27), os 3 raios de baixo batem no muro novo;
  ANTES (bloco desligado) 849/849 pontos da base sem apoio.
- MAS DEPOIS ainda há 116 de 849 pontos da base da cerca sem apoio (> 5 cm), maior vão 3,07 m — e a prova não diz onde. Pode ser quina
  (ponto 1–5 cm fora da borda do muro, o raio cai até o chão lá embaixo) ou vão de verdade; sem isso não dá para dizer que "não falta nada embaixo".
- FOTOS: TODAS as fotos da fase B deste tópico mostram o rosto do Digo ("Esse é o Marreco..."), não o alvo: o Dialogo.LateUpdate (Scripts/Demo/Dialogo.cs:326-367) toma a Camera.main enquanto a fala está aberta, por cima do ConferirOlhar/CameraCinema.
- Rodada 2: `tools/ue/rs/t35_prova2.cs` — mede de novo cada ponto sem apoio 6 cm para dentro da laje (separa quina × vão de verdade) e
  lista os trechos de 1 m com vão de verdade. A prova2 aborta se a fala continuar aberta, ainda desliga o Dialogo (e esconde o cartão) só durante as fotos, anota em cada foto onde a câmera estava e o ângulo do alvo ("FORA DO QUADRO" = foto não vale) e devolve o jogador em chão seco. `rodada2/ORDEM.txt`, `rodada2/prova.sh`.

## Fase C (00:00) — veredito: **FALHOU (93 pontos de vão de verdade na frente sul) + fotos inválidas** (avaliação 13/11)
- Prova2 (prova2.txt 00:27): laje no lugar, jogador em pé nela (15,27), 3 raios de baixo batem no muro; MAS 116 pontos da base da balaustrada
  sem apoio, dos quais 93 são VÃO DE VERDADE (6 cm para dentro ainda sem nada; vão 2,76–3,07 m até a rua): 39 trechos de 1 m, quase todos na
  frente SUL (x −87…−62, z 368–371) e 3 pontos na quina leste (x −51, z 374). Os outros 23 são só quina (1–5 cm fora da borda, invisíveis).
- Causa: o t35_frente pôs a balaustrada original do R1 (frente antiga z 368,30) e moveu até 1,55 m, mas a frente nova da laje é irregular
  (z 369,85…370,74 nos raios da prova); em vários trechos a balaustrada ficou até ~1 m para fora do muro, no ar.
- FOTOS NÃO VALEM para o trecho: o cartão "Clique para jogar" cobre o centro = exatamente a ponta sul (x −76) mirada pelas fotos.
- Rodada 3: `tools/ue/rs/t35_frente3_sim.cs`/`_apl.cs` (fora do Play): traz a balaustrada para cima do muro — por faixa de 0,25 m, o menor
  deslocamento (+z na frente sul, −x na leste) que põe todos os pontos sem apoio em cima da laje + 3 cm, perfil contínuo (dilatado 1 faixa e
  interpolado: nada rasga, balaústre anda inteiro); confere com a MESMA medida da prova e só grava se der 0 vão, deslocamento ≤ 1,6 m e
  nenhum vértice dentro de outro objeto (floreiras/caixa). Backup do asset em `rodada3/antes/`. Prova: `tools/ue/rs/t35_prova3.cs` (+2 fotos
  de baixo nos trechos x −84 e x −67, cartão transparente) + `rodada3/prova.sh`.

## Rodada 4 (13/11, 02:xx) — completar a base sob a cerca (rodada 3 recusada pela simulação)
- Rodada 3 recusada às 01:41 pela própria simulação: mover a balaustrada deixava 42 pontos sem apoio, 13 vértices dentro de outro objeto e
  17 faixas sem solução (`rodada3/frente3_simular.txt`). Mover não fecha.
- Medi FORA do Unity, lendo do disco as malhas `R1_Bairro_LajeNova_Laje_Principal_Base` e `_Guarda_corpos` (transform do Bairro_LajeNova =
  translação −10; 0,25; 323, conferida pela caixa que a prova mede no Play). O modelo reproduz a prova exatamente: 849 pontos de base, 116 sem apoio.
  - O topo da laje é um polígono de 12 lados (1244,7 m²). Na frente sul a balaustrada passa até 1,17 m PARA FORA dele, no ar sobre a calçada.
  - Os 20 pontos que a rodada 3 não resolvia ("nem 2 m resolve", x −78…−77, −74…−73, −71…−70) são trechos da cerca SEM PÉ: o recorte de 12/11
    cortou a mureta de baixo e o resto da cerca começa em 15,50 (25 cm acima do topo da laje, 15,25).
- Conserto (`rodada4/gerar_base.py` → `rodada4/base4.txt`):
  - B: 9 pedaços (20,5 m²), o muro/laje estendido até debaixo da balaustrada onde ela passa da borda (fecho de cada pedaço da pegada da cerca
    com a laje vizinha), RECORTADO exatamente no contorno do topo da laje (área em comum 0,000000 m²: só encosta na parede). Topo 15,25 = topo
    da laje; o lado de fora desce até o chão medido no Unity. Avanço máximo para fora do muro 1,25 m.
  - M: 3 muretas (0,91 m²), de 15,25 até 15,50, sob os 3 trechos sem pé (a mesma altura de onde a cerca começa).
  - Simulado fora do Unity: prova 116 → **0** pontos sem apoio; os 4803 vértices do pé da cerca, **0** sem apoio; **0** vértices da cerca dentro da
    mureta (`rodada4/simulacao_fora_do_unity.txt`). Material/UV = os da laje (topo = submalha 0, lado = submalha 1). Malha: 196 tri de topo + lados + fundo.
- `tools/ue/rs/t35_base4_sim.cs` / `_apl.cs` (compilados com 0 erros) refazem no Unity, antes de gravar, o que eu não posso medir fora:
  - conferem que laje e cerca são as mesmas do disco;
  - medem o chão sob cada vértice (pé a 5 mm dentro do chão; fresta no pé ≤ 10 mm);
  - testam interpenetração: colisores (OverlapBox a cada 10 cm) e malhas sem colisor (vértices dentro do volume);
  - testam faces viradas para dentro e se o chão é asfalto;
  - fazem a MESMA medida da prova com a base nova como colisor.
  O `aplicar.sh` só grava com "CRITÉRIO OK"; senão para e pede o avaliador. Prova: `tools/ue/rs/t35_prova4.cs` (+ foto da mureta x −73;
  o ANTES desliga também a base nova) + `rodada4/prova.sh`. Ordem: `rodada4/ORDEM.txt`.
- Observação: o pé da balaustrada fica 5 cm dentro do topo da base nova, igual ao que já acontece em toda a laje (pé em 15,20, topo em 15,25).

## Fase D (01:45) — veredito: **PENDENTE — rodada 4 pronta, ainda não aplicada** (avaliação 13/11)
- A rodada 3 foi recusada pela simulação (01:41). A rodada 4 (completar a base sob a cerca, `rodada4/`) ficou pronta às 02:xx. Simulação fora do
  Unity: 116 → 0 pontos sem apoio, 0 interpenetração com a cerca e com a laje. Falta o coordenador rodar `rodada4/aplicar.sh` (fora do Play;
  só grava com "CRITÉRIO OK", depois de medir no Unity o chão, a interpenetração com o resto da cena e a mesma medida da prova) e depois
  `rodada4/prova.sh` num Play novo.

## Rodada 4 v2 (13/11, 09:xx) — a v1 foi RECUSADA pela simulação no Unity (08:33); corrigida
- Recusa (`rodada4/antes_v1/base4_simular.txt`): fresta pé×chão 651 mm, 1 toque de colisor em `LN_R1_Q-2_5`, pisos Patamar 118 / Q-2_5 52 / Escada 2.
- Causa (achada lendo do disco os MESMOS colisores que o Unity acertou — `rodada4/py/chao.py`; o modelo reproduz 118/52/2 e os 651 mm exatos):
  - `LN_R1_Q-2_5` (e Q-1_5/Q-2_6) = tile da rua do R1: colisor `LN_R1_Q-2_5_COL.asset` (render nos filhos `_LOD0..2`, por isso o .cs v1 lia o
    material como "-" e NÃO via asfalto). Submalhas = materiais do LOD0: 0 asfalto, 1 meio-fio, 2 calçada, 3 concreto. Na frente sul da laje há
    CALÇADA (12,40…12,45, inclinada) de z ≈ 367,4 até 369,80 (borda vertical até 12,20), meio-fio em z ≈ 367,0…367,4 e asfalto ao sul.
    A base ficava metade na calçada, metade no Patamar (12,25): o toque em Q-2_5 era a calçada, 18 cm acima do pé da base.
  - `Escada_Laje` (x −57,1…−53,5, z 369,85…374): a v1 punha 0,10 m² de base EM CIMA dos degraus e o fundo ligava vértice de degrau (13,9 m) a
    vértice de piso (12,25) → fresta de 651 mm em (−53,72; 372,85).
  - Asfalto/meio-fio sob a base: 0 m² (a base fica ≥ 1,3 m da guia) — não precisou recuar para a borda.
- Conserto (`rodada4/gerar_base.py` → `rodada4/base4.txt` v2): (1) base sem a pegada da escada (+3 mm: encosta na parede lateral, não sobe nos
  degraus); (2) cortada pelo contorno da calçada: 5 pedaços com fundo NA calçada (grade 25 cm, borda a cada 5 cm) e 9 com fundo no Patamar 12,25
  (o degrau de 18 cm entre eles fica embaixo da calçada); (3) cada vértice traz o chão real medido 1 cm para dentro do pedaço (−5 mm de assentamento).
  Mureta (3 pedaços) igual. 14 + 3 pedaços, 1394 tri de topo, 559 faces de lado.
- `tools/ue/rs/t35_base4_sim.cs`/`_apl.cs` v2: usa o chão do arquivo e CONFERE com raio no mesmo ponto (±3 mm); material pelo LOD0/submalha do
  colisor (asfalto/meio-fio visível agora, também numa grade de 10 cm); interpenetração SEM chão isento (caixa só inteira dentro do pedaço, coluna
  a partir do chão mais alto sob a caixa +3 cm); vértice na borda exata de uma malha usa o chão mais alto a ±2 mm; fresta ≤ 10 mm e afundamento
  ≤ 15 mm, pontas 2 cm para dentro da aresta. Arquivos v1 em `rodada4/antes_v1/`.
- Simulação fora do Unity v2 (`rodada4/simulacao_fora_do_unity.txt`, com Q-2_5/Q-1_5/Q-2_6 incluídos): chão divergente 0; fresta 0,0 mm / afundamento 5,1 mm
  (1674 amostras nas faces de fora); superfícies de chão/escada/rua dentro do volume 0 (12 603 raios + 326 730 pontos de faces verticais); vértices
  de 13 malhas vizinhas dentro 0 (6 417); asfalto/meio-fio 0 m²; escada 0 m²; prova 849 pontos, sem apoio 0; pé da cerca 4803, sem apoio 0.
  STATUS: PRONTA, NÃO APLICADA — falta o coordenador rodar `rodada4/aplicar.sh` e depois `rodada4/prova.sh` num Play novo.
- Comando do coordenador: o MESMO, `bash agentes_12-11/t35_cerca/rodada4/aplicar.sh` (copia a cena de agora para `ReeloCity_antes_r4.unity`).

## Fase F (12:27) — veredito: **PROVADO NO PLAY** (avaliação 13/11)
- Base v2 aplicada antes do Play (`faseF/t35_aplicado`: CRITÉRIO OK, cena salva, !u!115=0). Prova `t35_prova4.cs` (`faseF/t35_cerca_rodada4.txt` / `prova4.txt`, 12:30):
  - `T35_Base_Cerca` na cena, (−109,5; 12,2; 368,8)…(−50,2; 15,5; 393,9), com colisor.
  - Base da cerca: 849 pontos — ANTES (bloco desligado) 849 sem apoio, maior vão 3,07 m, 204 trechos de 1 m com vão → DEPOIS **0 sem apoio, maior vão 0,00 m, 0 trechos**.
  - Raios em x −85 / −75,7 / −65: antes "passa por baixo da cerca" → depois batem na `T35_Base_Cerca` (z 370,42 / 369,70 / 369,82).
  - Jogador posto em cima da laje (−92; 381): pés em 15,27 depois de 2 s (topo 15,25) — fica em pé, não cai.
- Fotos (olhadas uma a uma), `D:/Pipa Verse/Pipa-Verse/tools/agentes_12-11/t35_cerca/fotos/`:
  - `r4_play_antes_baixo.png` (bloco desligado: balaustrada no ar sobre o terreno) × `r4_play_depois_baixo.png` (muro inteiro da calçada até a cerca, sem vão);
  - `r4_play_depois_baixo_trecho_x-84.png`, `_x-67.png`, `r4_play_depois_mureta_x-73.png`: nenhum céu/vão embaixo da cerca; o muro assenta na calçada;
  - `r4_play_depois_cima_oeste.png`, `_cima_ponta.png`: piso da laje e balaustrada normais, nada novo saindo para dentro.
- Observação para o Eduardo (não bloqueia): de baixo, o topo do muro novo mostra pequenos degraus de altura sob a balaustrada (entre 15,25 e
  15,50, onde entram as 3 muretas) e o pé do muro acompanha o desnível da calçada; não há vão, mas o acabamento é visível em `r4_play_depois_mureta_x-73.png`.
- rodada6: nenhuma.
