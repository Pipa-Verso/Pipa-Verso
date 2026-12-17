# P01c — Remada e andar do skate refeitos no Blender, com o TÊNIS do jogo e EMENDAS sem tranco (23–24/11/2026) — SUSPENSO EM 24/11 15:15; AS 4 AÇÕES FINAIS ESTÃO NO ARQUIVO DE APROVAÇÃO E PASSAM NO CONFERIDOR; FALTA O PRINT NO Q32

**TRABALHO SUSPENSO em 24/11 às 15:15 por ordem do coordenador** (o Eduardo quer o skate resolvido no Unity, não refazendo
animação no Blender). Nada destas ações foi ao Unity. O P01d (20 ações) não foi executado e está suspenso. Estado exato:
- **Arquivo de aprovação** `Animacoes/Blender/APROVAR_skate_remada_2026-11-23.blend`: gravado às **15:04:18** (977.147.118 bytes),
  gravação completa, pelo `finalizar.py`. Contém as quatro ações `_v2` FINAIS (corpo + `_skate`), as mesmas da cópia leve, as
  `_APROVADA` intactas (0,007–0,008 mm de diferença para a 1ª medição), tela em `xl_remar_v2`, quadro 32, avatar calçado.
  Medido NELE às 15:01–15:04: `xl_remar PASSA`, `xl_remar_entra PASSA`, `xl_remar_sai PASSA`, `xl_andar PASSA` (`conferir.py`);
  Biomecanica 0 fora; tornozelo −19,84° / −19,75° / −19,95° / −19,81° (laço / entrada / saída / andar).
- **Cópia leve** `..._trabalho_leve.blend` (14:56): as mesmas quatro ações; não há nada que esteja só nela.
- **Fotos**: as 442 fotos e as 42 folhas da pasta de evidência foram refeitas às 15:02–15:04 com a versão final (as das 10:19
  estão em `versao_10h19_substituida/`). **As 42 folhas foram conferidas uma a uma depois da suspensão, só lendo os .jpg: nenhum
  defeito visto** (seção 10).
- **Print** `janela_blender_parada.png` (15:05): tirado com a tela no quadro 0 e o arquivo marcado como alterado pela captura;
  NÃO serve como o print "parado no q32". O arquivo foi fechado sem salvar depois disso, então em disco ficou o estado do `finalizar.py`.
- **Não feito**: print no q32, commit do `.blend` (não entra sem ordem), pedido de aprovação ao Eduardo.
- As seções 2, 6, 7 e 14 abaixo têm os números da cópia leve das 14:50–14:56, que são os das ações agora gravadas no arquivo de aprovação.
**Uma coisa que o Eduardo tem de saber antes de aprovar — ENTRADA:** o pé esquerdo percorre **75,3 mm** encostado no shape
(bola do pé) contra **65,5 mm** no clipe antigo. Decisão do coordenador (24/11, 15:00): prevalece a emenda sem salto; o critério
do total na entrada passa a ser "mínimo geométrico + 3 mm" = 76,2 mm (está no `conferir.py`, com o comentário da origem).
**Por que 75,3 e não 65,5:** a emenda exige que o pé esquerdo saia da pose do andar (q0) e chegue na pose do
laço (q14) com salto 0,0 mm. Entre essas duas poses a bola do pé esquerdo está 73,2 mm afastada em linha reta sobre o shape,
com o tornozelo no mesmo ponto. O pé esquerdo é o único apoio da entrada do q2 em diante, então a bola tem de percorrer pelo
menos 73,2 mm encostada no shape; a v2 percorre 75,3 (eram 73,7 antes da correção da emenda entrada → laço). O aprovado somava 65,5 porque não emendava (salto de 4–28 cm na troca de
clipe). "Total ≤ aprovado + 3" e "emenda 0,0 mm" não podem valer juntos para esse pé; por isso a decisão acima.
**Prova numérica** (`python prova_total_entrada.py`, saída gravada em `prova_total_entrada.txt`): com a bola do pé esquerdo
fixa só no q0 e no q14 e livre nos 13 quadros do meio (qualquer trilha de shape, qualquer IK, qualquer giro), o menor total é
73,18 mm; com o total preso a 68,51 mm o resolvedor não acha solução.
```
bola do pé E em relação ao shape (mm): q0 [-158.7 -249.6] | q14 [ -97.3 -289.4] | distância em linha reta 73.18
tênis E × shape por quadro (mm): [0.5, 0.8, 0.5, 0.5, 0.5, 0.5, 0.5, 0.4, 0.5, 0.6, 0.4, 0.5, 0.4, 0.7, 0.8] | tênis D × shape: [0.4, 0.5, 11.5, 24.1, None, None, None, None, None, None, None, 45.0, 39.6, 45.3, 44.6]
total atual da v2: 75.34 mm | total do aprovado: 65.51 | limite pedido (aprovado + 3): 68.51
MENOR total possível com os dois extremos fixos (otimizador, 26 variáveis livres): 73.18 mm
com o total preso a ≤ 68.51 mm: o resolvedor NÃO achou solução; melhor total que ele alcançou: 73.18 mm (falta 4.66)
```
As quatro ações finais foram levadas ao arquivo de aprovação às 15:01–15:04 por `janela_oficial.sh` (ver o estado da suspensão, no
topo). Cópia da cópia leve antes do ajuste do laço, da entrada e do andar:
`APROVAR_skate_remada_2026-11-23_trabalho_leve_antes_ajuste_3acoes_2026-11-24_1350.blend`. Nada foi ao Unity, sem build.

## Histórico curto de 24/11
- 00:07: o PC desligou no meio da medição; nada se perdeu (arquivo de aprovação das 23:14 e cópia leve das 00:06 abriram inteiros).
- 09:25–10:19: emendas levadas ao arquivo de aprovação e remedidas; corrigido o tranco laço → saída.
- 10:30–11:10: duas tentativas na saída que foram DESCARTADAS: pouso do pé direito no q9 (o pé esquerdo passava a arrastar até
  18 mm por quadro) e pés cravados por IK (tornozelo −21,8°, torção 84,7°, tênis 12,4 mm dentro do shape).
- 15:01–15:15: janela do arquivo de aprovação (sinal `tools/.janela_blender`): as 4 ações gravadas e medidas nele; às 15:15, ordem de parada.
- 11:20–13:50: decisão final do coordenador (a saída não pode ser PIOR que a aprovada em arrasto e aceleração; não se refaz a
  coreografia) e ajuste mínimo da saída, descrito na seção 7.
- A vigia de memória criou `tools/.PARAR_MEMORIA` várias vezes (09:52, 10:01, 10:08, 10:26, 11:30, 13:26); em todas salvei e
  fechei o meu Blender e só reabri com o alerta apagado e memória livre suficiente. Nenhum trabalho se perdeu.

## O que abrir
`Animacoes/Blender/APROVAR_skate_remada_2026-11-23.blend` (cópia de `skate_genies.blend`; os dois originais não foram tocados).

| Clipe do jogo | Aprovada (intacta: 0,007–0,008 mm de diferença para a 1ª medição) | Nova, ao lado |
|---|---|---|
| laço da remada (`pose_skate_remar.json`) | `xl_remar_APROVADA` | `xl_remar_v2` (+ `xl_remar_v2_skate`) |
| entrada da remada | `xl_remar_entra_APROVADA` | `xl_remar_entra_v2` (+ `_skate`) |
| saída da remada | `xl_remar_sai_APROVADA` | `xl_remar_sai_v2` (+ `_skate`) |
| andar no skate | `xl_andar_APROVADA` | `xl_andar_v2` (+ `_skate`) |

Cada `_v2` tem a ação do corpo e a do shape (`_skate`); as duas andam juntas. No arquivo também existem `xl_ollie_v2` e
`xl_nollie_v2` (+ `_skate`), começo do P01d de ontem, interrompido pela mudança de ordem: são rascunho, não fazem parte desta
entrega e nenhuma ação `_APROVADA` foi alterada.

## 1. Tênis
- **Qual:** `Tenis_T2` ("Tênis Reelo Wear panda preto e branco"), o que já vem no guarda-roupa do jogador
  (`tools/roupas/unity/pecas.json`: `guarda: true`, preço 0). Malha e pesos do arquivo aprovado em 30/10,
  `Roupas/Quebrada/Tenis_QuebradaStore.blend`. Nada foi modelado nem inventado.
- **Como foi posto** (`calcar.py`): a malha é religada ao esqueleto do avatar do skate. Medido: as juntas do pé são iguais nos
  dois esqueletos (tornozelo → ponta 0,1556 m, tornozelo a 0,0765 m), então a escala é 1 e os pesos são os mesmos
  (`*FootBind`, `*ToeBaseBind`, `*LegTwist3Bind`). Objeto `Tenis_P01c`, 5.294 vértices. A pele do pé debaixo do tênis (252
  vértices) fica escondida por máscara, como o `escondeBase` do jogo.
- **Medidas:** `medir_lib.py` passou a medir tudo na malha calçada (tênis no lugar do pé). Sola: **21,4 mm** abaixo do pé
  descalço; cada tênis tem 12,7 cm de largura.
- **O que o tênis mostrou no clipe aprovado** (ele foi feito para o pé descalço): sola 23–40 mm dentro do shape e 30–35 mm
  dentro do chão na remada; tênis um dentro do outro até 18,7 mm no laço e 27,4 mm na entrada.

## 2. Resultado com tênis (todos os quadros, na malha; cópia leve, 24/11 às 14:51–14:56)
`conferir.py` → `conferir.json`. Critérios desta tabela: as quatro ações cumprem todos. O critério de arrasto contra o aprovado
está na seção 7 (a entrada falha só no total da bola do pé esquerdo).

| Critério | Laço (42 q) | Entrada (15 q) | Saída (21 q) | Andar (300 q) |
|---|---|---|---|---|
| Pior folga tênis×tênis / perna×perna (≥ 15 mm) | -18,7 → **21,7 mm** | -27,4 → **15,7 mm** | 0,4 → **19,0 mm** | 136,8 → **141,6 mm** |
| Quadros com folga < 15 mm | 20 → **0** | 13 → **0** | 2 → **0** | 0 → **0** |
| Vértices de uma perna/tênis dentro da outra | 3331 → **0** | 1498 → **0** | 0 → **0** | 0 → **0** |
| Tênis de apoio × shape, pior (≤ 1 mm) | dentro → **0,9 mm** (mín. 0,3) | dentro → **0,8 mm** (mín. 0,4) | 0,1 → **0,8 mm** (mín. 0,3) | dentro → **0,7 mm** (mín. 0,3) |
| Tênis dentro do shape (mm) | 34,9 → **0,0** | 37,5 → **0,0** | 40,2 → **0,0** | 28,3 → **0,0** |
| Tênis dentro do chão z=0 (mm) | 35,2 → **0,0** | 0,0 → **0,0** | 0,0 → **0,0** | 0,0 → **0,0** |
| Triângulos do corpo/tênis cruzando shape ou rodas | 10161 → **0** | 2793 → **0** | 4123 → **0** | 92378 → **0** |
| Mão/braço × pernas (vértices dentro; pior folga) | 4863; -40,6 → **0; +3,0 mm** | 478; -14,6 → **0; +3,1 mm** | 1134; -28,7 → **0; +2,9 mm** | 3840; -13,8 → **0; +3,2 mm** |
| Membro × tronco / outro membro (vértices) | 3367 → **0** | 1500 → **0** | 6 → **0** | 92 → **0** |
| Biomecânica: juntas fora | 0 → **0** | 0 → **0** | 0 → **0** | 0 → **0** |
| Tornozelo (limite −20…35°) | -17,5…3,7 → -19,8…-2,0 | -17,5…1,0 → -19,7…3,4 | -17,4…-14,5 → -19,9…-12,4 | -15,8…-5,2 → -19,8…-12,0 |
| Torção máxima (≤ 36°) | 27,3 → **29,2°** | 36,1 → **31,5°** | 18,1 → **17,3°** | 10,3 → **11,0°** |
| Laço fecha (1º × último quadro) | 0,0 → 0,0 mm | não é laço | não é laço | 0,01 → 0,01 mm |

Tênis que empurra × chão z=0 no laço, q9–14: **0,5–0,5 mm acima** (pedido: ≤ 8 mm, 0 dentro). Pulo lateral do pé direito do laço (q32/33/38/39), cm/q²: 11,7 / 11,3 / 8,0 / 9,4 → **5,6 / 4,8 / 1,9 / 3,8**.

### Tremor (maior aceleração por osso em relação ao shape, cm/quadro², antes → depois)
| Osso | Laço | Entrada | Saída | Andar |
|---|---|---|---|---|
| Pé direito | 14,9 → 6,2 | 6,3 → 4,5 | 1,1 → 3,8 | 0,1 → 0,2 |
| Ponta do pé direito | 13,0 → 5,4 | 5,6 → 4,9 | 1,1 → 4,8 | 0,1 → 0,1 |
| Joelho direito | 9,0 → 6,9 | 7,9 → 7,8 | 1,0 → 4,3 | 0,1 → 0,2 |
| Joelho esquerdo | 4,9 → 5,4 | 4,7 → 4,5 | 1,8 → 1,6 | 0,2 → 0,2 |
| Pé esquerdo | 1,2 → 1,4 | 1,2 → 1,7 | 4,0 → 4,1 | 0,1 → 0,0 |
| Mão esquerda | 2,6 → 2,6 | 2,7 → 1,8 | 0,8 → 1,8 | 0,4 → 0,4 |
| Mão direita | 1,7 → 1,4 | 1,8 → 2,1 | 1,2 → 2,0 | 0,1 → 0,1 |
"Antes" = ação aprovada com o mesmo tênis. "Tênis × shape" = a menor entre a folga vertical sobre o tampo e a distância real
malha × malha. Tornozelo exato, todos os quadros (`torn_4.py`): laço −19,84° (q38) … −1,97°; entrada −19,75° (q13) … +3,37°;
saída −19,95° (q6) … −12,38°; andar −19,81° (q133) … −11,97°; limite −20° … +35°; Biomecanica 0 juntas fora nas quatro.

Sobre o tremor da saída: no clipe aprovado a saída começava com o pé direito já parado, 21–25 cm longe de onde o laço o
deixava, e a freada inteira era o salto da emenda (35,3 cm/q²). Agora a pose é contínua e o pé direito freia NO AR nos cinco
primeiros quadros da saída; a maior aceleração de qualquer osso dentro da saída é 4,8 cm/q² (ponta do pé direito), abaixo do
pico do próprio laço (5,4).

## 3. Causa (skill `engineering:debug`: reproduzir → isolar → diagnosticar → corrigir)
1. **Reproduzido** no Blender, no clipe aprovado, sem o Unity. Não é do Play nem do remendo `aplicar_pes.py`.
2. **Isolado** comparando com a amostra de origem do Skater XL (`C:\re_skate\amostras\R_Com_Pushing_Light.json`): lá o pé que
   empurra volta quase em linha com o pé de apoio (1–2 cm de lado), atravessando a canela do nosso avatar.
3. **Diagnóstico:** o conversor de 15/10 (`tools/skate_anim/retarget_skaterxl.py`) (a) empurrava a perna só até encostar, sem
   margem, e só nos quadros em que media colisão, o que deixou o pé pulando 10 cm de lado em 1 quadro (q32→33, q38→39);
   (b) media com o pé descalço, sem a sola de 21 mm nem a largura do tênis; (c) nunca conferiu braço × pernas.
4. **Correção** no clipe, não por cima no Unity.

## 4. O que mudou na remada (gerador `gerar_v2.py`, sempre a partir da ação aprovada)
- **Perna que empurra abre pelo quadril** (a perna inteira gira em volta da cabeça do fêmur; joelho e ritmo iguais) até os
  tênis ficarem a ≥ 22 mm: 76–84 mm no tornozelo (≈ 7–8° de abdução) enquanto o pé passa ao lado do pé de apoio, zero no fim
  do empurrão. Curva suave no tempo, nunca um quadro isolado.
- **Laço q33–38:** o caminho lateral do tornozelo é a linha contínua entre q32 e q39 e o joelho aponta para o lado
  interpolado; avanço e altura iguais. O pé passa por fora em vez de pular para a frente do outro (pernas não cruzam mais).
- **Sola:** os dois tornozelos sobem 21,4 mm em todos os quadros; depois o pé de apoio é assentado no shape (0,3–0,8 mm, sem
  cruzar a quina) e o pé que empurra fica 0,4–0,5 mm acima do chão.
- **Tornozelo:** onde a canela deitava mais de 19° sobre o pé, o calcanhar sobe o que falta.
- **Entrada:** o pé direito começa apoiado com o tênis dentro do outro (11 mm); ele recua 40 mm ao longo do shape (para o
  tail) nos q0–1 e isso some em rampa até o q6; o pulo de direção do joelho esquerdo (q3→4, do clipe original) foi alisado (4,7 → 2,2);
  torção do joelho direito acima de 31° repartida com o tornozelo (36,1 → 31,7°); o último quadro entrega a perna direita
  onde o laço começa.
- **Saída:** o pé direito chega do laço freando no ar e pousa no q6; a troca de base dos pés é a do clipe aprovado, sem arrastar mais do que nele (seções 6 e 7).
- **Mãos e braços:** giram no ombro o mínimo para sair das coxas e do tronco com folga, em curva suave e reconferida
  (laço até 8,9° / 7,4°; entrada 4,1° / 6,6°; saída 2,1° / 6,0°).
- **Emendas (24/11):** perto de cada emenda todos os ossos e a altura do quadril são misturados com o clipe vizinho, e o shape
  passa a seguir o tornozelo de apoio (seção 6). Por isso quadril, tronco e cabeça mudam nos quadros de emenda; fora deles
  ficam como no aprovado.

Skill `3d-games`: o que ela traz de aplicável é o princípio de colisão ("formas simples para a física, malha só onde precisa").
Aqui a lei do projeto pede medida na malha: conferência por BVH da malha deformada e correção por cinemática, com suavização
no tempo para não criar tremor.

## 5. Andar no skate (`xl_andar_v2`) — o que foi corrigido, e só isso
| Defeito do aprovado (com tênis) | Antes | Depois |
|---|---|---|
| Mão/braço esquerdo dentro do tronco | 92 vértices somados, até 3,5 mm | **0** |
| Mãos/braços dentro das coxas | 3.840 vértices somados, até 13,8 mm | **0** (pior folga +3,2 mm) |
| Tênis dentro do shape | até 28,3 mm | **0** |
| Tênis × shape (os dois são apoio) | dentro | **0,3–0,7 mm** nos 300 quadros |
| Triângulos cruzando shape/rodas | 92.378 | **0** |
| Biomecânica / torção | 0 fora / 10,3° | 0 fora / 11,0° |
| Tremor / laço | nenhum / 0,01 mm | nenhum (maior aceleração 0,4 cm/q², na mão esquerda, igual ao aprovado) / 0,01 mm |

Como: tornozelos sobem a sola e assentam no shape; braços giram no ombro em curva suave. As pernas não foram abertas (folga
141,6 mm). O tornozelo esquerdo fica parado no ponto (−39, −176) mm do shape nos 300 quadros. O andar não foi refeito hoje:
é o mesmo da cadeia de ontem (gravado no arquivo de aprovação às 09:25 de hoje) e foi remedido às 10:15.

## 6. Emendas entre os clipes — pose igual nos dois lados, sem tranco
**Como o jogo emenda:** o `Skate.cs` encaixa cada clipe pelo SHAPE (`skate_<nome>.json`). Por isso a medida é em relação ao
shape: posição de cada osso no último quadro de um clipe contra o primeiro do seguinte (salto de pose) e a aceleração
quadro anterior → quadro da emenda → quadro seguinte (tranco de velocidade), comparada com o maior pico que o mesmo osso já tem
dentro dos dois clipes. `emendas_medir.py` → `emendas_medidas.json`. Emendas medidas: andar q299 → entrada q0; entrada q14 →
laço q0; laço q25 → saída q0 (`Q_SAI_REMADA = 25` no `Skate.cs`); saída q20 → andar q0; laço q41 → laço q0.

| Emenda | Salto de pose, aprovado (mm): pés / joelhos / quadril / maior | Salto de pose, v2 (mm): todos os 11 ossos | Tranco, aprovado: maior aceleração na emenda (cm/q²) | Tranco, v2: maior aceleração na emenda (osso) / pico desse osso dentro dos dois clipes |
|---|---|---|---|---|
| andar→entrada | 119,6 / 59,2 / 56,8 / 119,6 | **0,0** | 12,2 (tornozelo E) | **1,3** (mão E) / 1,8 |
| entrada→laço | 242,6 / 276,2 / 228,3 / 276,2 | **0,0** | 29,0 (joelho D) | **0,8** (ponta E) / 0,8 |
| laço→saída | 249,2 / 262,6 / 229,2 / 262,6 | **0,0** | 35,3 (joelho D) | **5,3** (ponta D) / 5,4 |
| saída→andar | 90,9 / 122,9 / 86,8 / 122,9 | **0,0** | 12,3 (joelho E) | **0,4** (mão E) / 1,8 |
| laço→laço | 0,0 / 0,0 / 0,0 / 0,0 | **0,0** | 1,2 (joelho E) | **0,2** (ponta E) / 0,5 |

- **andar→entrada** (aceleração na emenda / pico dentro dos clipes, cm/q²): quadril 0,8/1,7; tronco 0,8/1,6; cabeça 0,8/1,7; joelho E 0,6/4,5; joelho D 0,7/7,8; tornozelo E 0,4/1,7; tornozelo D 1,0/4,5; ponta E 0,5/0,8; ponta D 1,0/4,9; mão E 1,3/1,8; mão D 0,4/2,1. Nenhum osso acima do pico.
- **entrada→laço** (aceleração na emenda / pico dentro dos clipes, cm/q²): quadril 1,0/1,9; tronco 0,5/1,6; cabeça 0,7/1,7; joelho E 2,1/5,4; joelho D 2,1/7,8; tornozelo E 1,4/1,7; tornozelo D 2,1/6,2; ponta E 0,8/0,8; ponta D 2,2/5,4; mão E 1,4/2,6; mão D 1,3/2,1. Nenhum osso acima do pico.
- **laço→saída** (aceleração na emenda / pico dentro dos clipes, cm/q²): quadril 1,3/1,9; tronco 1,3/1,4; cabeça 1,2/1,4; joelho E 1,0/5,4; joelho D 4,6/6,9; tornozelo E 0,7/4,1; tornozelo D 4,4/6,2; ponta E 1,1/3,0; ponta D 5,3/5,4; mão E 2,1/2,6; mão D 1,5/2,0. Nenhum osso acima do pico.
- **saída→andar** (aceleração na emenda / pico dentro dos clipes, cm/q²): quadril 0,1/1,5; tronco 0,1/1,3; cabeça 0,1/1,4; joelho E 0,0/1,6; joelho D 0,0/4,3; tornozelo E 0,0/4,1; tornozelo D 0,1/3,8; ponta E 0,0/3,0; ponta D 0,1/4,8; mão E 0,4/1,8; mão D 0,0/2,0. Nenhum osso acima do pico.
- **laço→laço** (aceleração na emenda / pico dentro dos clipes, cm/q²): quadril 0,1/1,9; tronco 0,3/1,4; cabeça 0,4/1,2; joelho E 1,6/5,4; joelho D 1,2/6,9; tornozelo E 0,4/1,4; tornozelo D 0,7/6,2; ponta E 0,2/0,5; ponta D 0,6/5,4; mão E 0,3/2,6; mão D 0,0/1,4. Nenhum osso acima do pico.
Medido depois de todos os ajustes (14:56). Nenhuma aceleração de emenda acima do pico de dentro dos clipes.

**Metas do pedido:** pés ≤ 2 mm → **0,0 mm**; joelhos e quadril ≤ 5 mm → **0,0 mm**; sem tranco de velocidade → em nenhuma
das cinco emendas algum osso acelera mais do que já acelera dentro dos próprios clipes; no aprovado a emenda acelerava 12 a
35 cm/q².

**Pé de apoio no mesmo lugar do shape** (tornozelo sobre o shape, mm; x = de lado, y = ao longo do shape):

| Clipe | Tornozelo esquerdo, aprovado | Tornozelo esquerdo, v2 |
|---|---|---|
| andar | x −40…−39, y −179…−168 | **x −39, y −176 nos 300 quadros** |
| entrada | x −113…−82, y −145…−82 | **x −39, y −176 nos 15 quadros** |
| laço | x −57…−40, y −3…40 | **x −39, y −176 nos 42 quadros** |
| saída | x −135…−85, y −252…−147 | começa em x −39, y −176 (q0, igual ao laço), faz a troca de base do clipe aprovado e termina em x −39, y −176 (q20, igual ao andar) |

No aprovado o pé de apoio estava em quatro lugares diferentes do shape (de −252 a +40 mm ao longo dele): era isso que fazia o
corpo pular 4–28 cm na troca de clipe. Agora o tornozelo de apoio fica no mesmo ponto, o do andar, no andar, na entrada e no laço; na saída os pés fazem a troca de base do clipe aprovado (seção 7) e terminam nos pontos do andar.

**Como foi feito** (`emendas_lib.py`, `e1_fontes_trilhas.py`, `e2_exato.py`, `limite_final.py`, `reparo.py`):
1. O shape segue o tornozelo de apoio: a ação `_skate` de cada clipe tem a posição do shape por quadro.
2. Perto de cada emenda a pose de partida é misturada com a do clipe vizinho (rotações de todos os ossos e altura do quadril);
   depois de gerado, o quadro da emenda recebe exatamente a pose do vizinho e a diferença é diluída nos quadros ao lado.
3. **Laço → saída:** no laço o pé direito passa por cima do shape a 10 cm/quadro; na saída ele assenta. A perna direita da
   saída continua o movimento do laço freando, com o pé NO AR nos quadros 1–5 (4–6,5 mm acima do shape) e pouso no q6.
   Aceleração na emenda, tornozelo / ponta / joelho direitos: 8,0 / 10,0 / 8,2 (23/11) → **4,3 / 5,3 / 4,5 cm/q²** (picos de
   dentro dos clipes: 6,2 / 5,4 / 6,9).
4. O limite do tornozelo é reaplicado de forma contínua no tempo (`limite_suave_sai.py`) e `reparo.py` confere quadro a quadro
   tênis × shape (sobe o que cruzou, desce o apoio que ficou acima de 1 mm).

**Nada regrediu nas quatro ações:** a tabela da seção 2 foi medida depois das emendas e do ajuste da saída.

## 7. Saída: arrasto dos pés não pior que no clipe aprovado
**Critério (coordenador, 24/11):** a troca de base da saída (os dois pés andando encostados no shape) existe no clipe que o
Eduardo aprovou e não se refaz. A `xl_remar_sai_v2` não pode ser PIOR que a `_APROVADA`: em cada quadro em que o tênis está em
contato (≤ 1 mm do shape neste quadro e no anterior), o tornozelo e a bola do pé andam em relação ao shape no máximo o que
andam no aprovado + 1 mm, e no total no máximo o total do aprovado + 3 mm; aceleração de cada osso ≤ o maior entre o pico do
aprovado e 5,4 cm/q². O `conferir.py` reprova a saída sozinho se isso estourar.

**Como estava a saída das 10:19 por esse critério:** pior que o aprovado em vários quadros — pé direito freando encostado
no shape nos q1–5 (até 60 mm por quadro contra 8,6), pé esquerdo nos q2–10 (até 15,7 contra 4,4), bola do pé direito nos
q13–19 e pé esquerdo nos q17–19. Causa: o shape passou a seguir um pé de cada vez, o que concentrava a troca de base em menos quadros.

**Ajuste mínimo aplicado** (sem refazer a coreografia; `trilha_otima.py` calcula fora do Blender, `saida_ajuste.py` aplica):
- o pé direito freia no ar nos q1–5 (arco de 6 mm) e pousa no q6;
- a posição do shape por quadro é corrigida em até 25 mm, em curva suave, zero no q0 e no q20 (as emendas não mudam);
- o tornozelo de cada pé é deslocado no plano do shape por IK: até 31 mm no esquerdo (q4–18) e até 19 mm no direito (só
  até o q8), e o pé gira em volta da normal do shape até 3,4° (esquerdo) e 16,9° (direito, q9–16), com o joelho acompanhando;
- acerto fino: shape até 2 mm (`saida_ajuste_p2.py`) e calcanhar 0,05–0,3° em 9 quadros (`pitch_fino_sai.py`, `pitch_fino_e.py`).

**Saída, quadro a quadro (mm por quadro em relação ao shape; "no ar" = tênis a mais de 1 mm do shape):**

| Quadro | Tornozelo D: aprovado → v2 | Ponta D: aprovado → v2 | Tênis D × shape v2 (mm) | Tornozelo E: aprovado → v2 | Ponta E: aprovado → v2 | Tênis E × shape v2 (mm) |
|---|---|---|---|---|---|---|
| 1 | 8,6 → no ar | 10,0 → no ar | 4,0 | 13,7 → 4,0 | 20,1 → 13,0 | 0,8 |
| 2 | 9,1 → no ar | 10,2 → no ar | 6,0 | 9,7 → 10,2 | 14,1 → 14,5 | 0,7 |
| 3 | 9,4 → no ar | 10,8 → no ar | 6,5 | 6,6 → 6,9 | 9,1 → 9,7 | 0,3 |
| 4 | 9,3 → no ar | 11,7 → no ar | 5,7 | 4,4 → 4,7 | 5,8 → 6,4 | 0,6 |
| 5 | 11,0 → no ar | 13,1 → no ar | 4,0 | 3,9 → 4,3 | 4,6 → 5,2 | 0,4 |
| 6 | 10,2 → no ar | 14,8 → no ar | 0,8 | 4,7 → 5,0 | 5,7 → 6,3 | 0,6 |
| 7 | 10,0 → 10,3 | 16,5 → 15,1 | 0,8 | 5,6 → 6,3 | 6,6 → 6,6 | 0,5 |
| 8 | 9,8 → 10,1 | 17,6 → 16,4 | 0,7 | 5,9 → 6,5 | 6,7 → 6,8 | 0,4 |
| 9 | 9,1 → 9,4 | 17,8 → 17,6 | 0,5 | 5,8 → 6,4 | 6,0 → 6,3 | 0,6 |
| 10 | 6,6 → 7,0 | 16,7 → 15,7 | 0,4 | 5,4 → 5,9 | 5,1 → 5,4 | 0,5 |
| 11 | 3,5 → 3,9 | 15,2 → 14,0 | 0,6 | 5,9 → 6,2 | 5,9 → 6,2 | 0,6 |
| 12 | 8,2 → 8,5 | 6,1 → 5,5 | 0,6 | 6,4 → 6,8 | 3,8 → 4,3 | 0,5 |
| 13 | 3,3 → 4,1 | 2,5 → 3,4 | 0,4 | 5,9 → 6,4 | 3,5 → 3,7 | 0,6 |
| 14 | 3,2 → 3,9 | 3,3 → 4,3 | 0,4 | 18,6 → 4,2 | 19,7 → 11,3 | 0,5 |
| 15 | 2,4 → 3,1 | 5,1 → 6,0 | 0,4 | 51,0 → 44,6 | 43,9 → 31,9 | 0,3 |
| 16 | 4,1 → 4,5 | 6,1 → 7,0 | 0,6 | 38,5 → 35,1 | 24,0 → 12,1 | 0,4 |
| 17 | 4,2 → 3,1 | 6,0 → 6,8 | 0,6 | 2,9 → 3,2 | 11,6 → 10,1 | 0,5 |
| 18 | 4,0 → 3,0 | 4,8 → 5,6 | 0,6 | 6,5 → 5,7 | 6,5 → 6,8 | 0,4 |
| 19 | 2,6 → 1,9 | 2,7 → 3,5 | 0,6 | 2,7 → 3,0 | 3,1 → 3,1 | 0,5 |
| 20 | 0,0 → 0,6 | 0,0 → 0,6 | 0,4 | 0,0 → 0,4 | 0,0 → 0,4 | 0,5 |
| **soma** | 128,7 → 73,3 (em contato) | 191,0 → 121,4 (em contato) |  | 204,0 → 175,8 (em contato) | 205,8 → 170,0 (em contato) | |
Maior diferença v2 − aprovado em um quadro: tornozelo E +0,7, bola E +0,6, tornozelo D +0,8, bola D +0,9 mm (tolerância +1).
Somas em contato: todas menores que as do aprovado.

**O mesmo critério nas outras três ações.** Nas versões das 10:19 elas já eram piores que as aprovadas (o shape seguia só o
tornozelo esquerdo e o giro do pé ficava todo na bola): laço até +5,7 mm num quadro; entrada até +15,8 mm e 102,9 mm no total
contra 65,5; andar 49,1 mm no total contra 44,1. Ajustadas em 24/11 na cópia leve, com o mesmo método:
- **Laço (PASSA):** o pé direito passa 1,2 mm mais alto sobre o shape nos q23, 24, 26 e 27 (q25, o da emenda com a saída, não é
  tocado); shape corrigido em até 9 mm; apoio reassentado. Maior diferença num quadro +1,0 mm; somas 37,7 / 66,6 mm
  (tornozelo / bola do pé esquerdo) contra 106,5 / 122,3 do aprovado.
- **Andar (PASSA):** o shape acompanha 15% do vaivém da bola do pé direito (até 0,75 mm). Bola do pé direito 41,7 mm contra 44,1.
- **Entrada (PASSA, com o critério do total decidido pelo coordenador):** shape até 25 mm, IK até 7 mm, giro do pé esquerdo até 10,5°, acerto
  fino do shape até 3,5 mm (inclui a emenda entrada → laço). Por quadro: maior diferença +0,9 mm (passa). Joelho direito 7,8 cm/q² (aprovado 7,9). Total da
  bola do pé esquerdo 75,3 mm contra 65,5 + 3 — o mínimo possível com a emenda em 0,0 mm é 73,2 (ver o Estado, no topo).

**Entrada, quadro a quadro:**

| Quadro | Tornozelo D: aprovado → v2 | Ponta D: aprovado → v2 | Tênis D × shape v2 (mm) | Tornozelo E: aprovado → v2 | Ponta E: aprovado → v2 | Tênis E × shape v2 (mm) |
|---|---|---|---|---|---|---|
| 1 | 9,3 → 6,0 | 8,9 → 9,2 | 0,5 | 4,0 → 4,4 | 4,2 → 5,1 | 0,8 |
| 2 | 29,3 → no ar | 11,7 → no ar | 11,5 | 3,3 → 3,5 | 3,9 → 4,7 | 0,5 |
| 3 | 33,8 → no ar | 24,6 → no ar | 24,1 | 4,3 → 3,6 | 4,4 → 5,3 | 0,5 |
| 4 | 38,4 → no ar | 47,9 → no ar | fora | 5,0 → 4,8 | 5,6 → 6,5 | 0,5 |
| 5 | 40,5 → no ar | 45,5 → no ar | fora | 5,7 → 5,8 | 6,3 → 7,2 | 0,5 |
| 6 | 38,5 → no ar | 40,6 → no ar | fora | 7,0 → 5,3 | 7,0 → 7,9 | 0,5 |
| 7 | 44,9 → no ar | 59,0 → no ar | fora | 8,7 → 5,1 | 6,5 → 7,4 | 0,4 |
| 8 | 47,6 → no ar | 65,6 → no ar | fora | 6,4 → 5,9 | 1,5 → 2,4 | 0,5 |
| 9 | 64,7 → no ar | 83,1 → no ar | fora | 6,2 → 6,6 | 0,3 → 1,2 | 0,6 |
| 10 | 60,8 → no ar | 75,6 → no ar | fora | 8,0 → 8,9 | 3,8 → 4,7 | 0,4 |
| 11 | 39,7 → no ar | 52,6 → no ar | 45,0 | 9,2 → 10,1 | 5,9 → 6,8 | 0,5 |
| 12 | 6,3 → no ar | 10,9 → no ar | 39,6 | 7,3 → 8,2 | 7,0 → 7,9 | 0,4 |
| 13 | 48,2 → no ar | 44,6 → no ar | 45,3 | 3,0 → 1,3 | 9,2 → 7,5 | 0,7 |
| 14 | 0,0 → no ar | 0,0 → no ar | 44,6 | 0,0 → 0,9 | 0,0 → 0,8 | 0,8 |
| **soma** | 502,0 → 6,0 (em contato) | 570,6 → 9,2 (em contato) |  | 78,1 → 74,3 (em contato) | 65,5 → 75,3 (em contato) | |

**Laço, quadro a quadro:**

| Quadro | Tornozelo D: aprovado → v2 | Ponta D: aprovado → v2 | Tênis D × shape v2 (mm) | Tornozelo E: aprovado → v2 | Ponta E: aprovado → v2 | Tênis E × shape v2 (mm) |
|---|---|---|---|---|---|---|
| 1 | 34,7 → no ar | 35,0 → no ar | 43,9 | 5,8 → 5,2 | 1,3 → 1,8 | 0,8 |
| 2 | 50,3 → no ar | 50,8 → no ar | fora | 1,6 → 2,6 | 3,4 → 4,4 | 0,7 |
| 3 | 69,0 → no ar | 72,0 → no ar | 43,7 | 3,7 → 1,4 | 3,3 → 3,8 | 0,7 |
| 4 | 94,1 → no ar | 98,4 → no ar | 16,7 | 4,3 → 0,3 | 3,7 → 0,8 | 0,7 |
| 5 | 85,2 → no ar | 103,0 → no ar | 1,8 | 7,4 → 0,4 | 7,2 → 1,2 | 0,7 |
| 6 | 67,2 → no ar | 97,1 → no ar | 7,9 | 7,3 → 0,9 | 7,2 → 0,9 | 0,7 |
| 7 | 59,4 → no ar | 90,9 → no ar | 8,2 | 8,4 → 1,1 | 8,4 → 1,2 | 0,7 |
| 8 | 53,3 → no ar | 92,9 → no ar | 10,0 | 3,9 → 1,2 | 3,8 → 1,0 | 0,8 |
| 9 | 110,3 → no ar | 94,5 → no ar | 21,6 | 4,5 → 1,2 | 4,5 → 1,2 | 0,8 |
| 10 | 75,9 → no ar | 93,6 → no ar | 40,6 | 1,8 → 1,1 | 1,3 → 0,7 | 0,7 |
| 11 | 83,6 → no ar | 88,9 → no ar | fora | 2,3 → 0,9 | 2,1 → 0,9 | 0,8 |
| 12 | 84,3 → no ar | 71,6 → no ar | fora | 0,5 → 0,8 | 0,4 → 0,6 | 0,7 |
| 13 | 44,3 → no ar | 45,5 → no ar | fora | 0,3 → 0,6 | 0,4 → 0,6 | 0,8 |
| 14 | 8,7 → no ar | 26,6 → no ar | fora | 1,5 → 0,4 | 1,7 → 0,4 | 0,7 |
| 15 | 6,8 → no ar | 13,8 → no ar | fora | 1,1 → 0,3 | 1,2 → 0,2 | 0,7 |
| 16 | 11,4 → no ar | 11,8 → no ar | fora | 1,7 → 0,2 | 2,0 → 0,3 | 0,9 |
| 17 | 13,5 → no ar | 6,4 → no ar | fora | 1,0 → 0,0 | 0,8 → 0,3 | 0,9 |
| 18 | 18,7 → no ar | 8,0 → no ar | fora | 1,8 → 0,0 | 1,7 → 0,2 | 0,9 |
| 19 | 24,1 → no ar | 16,1 → no ar | fora | 2,6 → 0,1 | 2,5 → 0,0 | 0,9 |
| 20 | 42,1 → no ar | 41,7 → no ar | fora | 3,1 → 0,1 | 3,1 → 0,1 | 0,7 |
| 21 | 58,1 → no ar | 65,2 → no ar | fora | 3,3 → 0,1 | 3,1 → 0,2 | 0,8 |
| 22 | 70,6 → no ar | 81,0 → no ar | fora | 3,8 → 0,0 | 3,6 → 0,6 | 0,8 |
| 23 | 85,7 → no ar | 94,5 → no ar | 1,6 | 2,6 → 0,1 | 4,1 → 3,8 | 0,8 |
| 24 | 90,5 → no ar | 104,3 → no ar | 1,9 | 2,4 → 0,2 | 6,1 → 6,0 | 0,9 |
| 25 | 96,7 → no ar | 111,3 → no ar | 0,5 | 1,2 → 0,4 | 6,5 → 6,0 | 0,8 |
| 26 | 92,9 → no ar | 114,1 → no ar | 1,7 | 0,7 → 0,6 | 5,1 → 4,5 | 0,5 |
| 27 | 78,6 → no ar | 106,0 → no ar | 1,8 | 1,9 → 0,8 | 4,4 → 2,6 | 0,6 |
| 28 | 72,6 → no ar | 101,7 → no ar | 1,6 | 2,0 → 1,0 | 2,5 → 1,6 | 0,5 |
| 29 | 76,2 → no ar | 96,1 → no ar | 38,9 | 1,1 → 1,1 | 1,3 → 0,4 | 0,4 |
| 30 | 60,4 → no ar | 72,0 → no ar | 41,7 | 0,7 → 1,2 | 2,1 → 2,2 | 0,3 |
| 31 | 56,8 → no ar | 63,3 → no ar | 40,6 | 1,3 → 1,2 | 3,1 → 1,6 | 0,4 |
| 32 | 44,6 → no ar | 50,2 → no ar | 36,0 | 0,5 → 1,0 | 2,2 → 0,8 | 0,4 |
| 33 | 109,0 → no ar | 114,1 → no ar | fora | 0,4 → 0,9 | 1,8 → 0,3 | 0,5 |
| 34 | 25,5 → no ar | 27,4 → no ar | fora | 0,3 → 0,8 | 0,9 → 0,8 | 0,6 |
| 35 | 15,5 → no ar | 15,9 → no ar | fora | 0,6 → 0,5 | 0,7 → 0,4 | 0,4 |
| 36 | 6,0 → no ar | 2,6 → no ar | fora | 2,4 → 0,1 | 1,5 → 1,0 | 0,4 |
| 37 | 13,0 → no ar | 11,2 → no ar | fora | 3,6 → 1,1 | 2,5 → 2,9 | 0,5 |
| 38 | 25,8 → no ar | 25,6 → no ar | 40,8 | 4,0 → 2,4 | 3,5 → 4,0 | 0,5 |
| 39 | 93,4 → no ar | 87,7 → no ar | 36,2 | 4,2 → 1,2 | 4,8 → 2,5 | 0,3 |
| 40 | 0,0 → no ar | 0,0 → no ar | 36,2 | 0,0 → 0,5 | 0,0 → 0,4 | 0,6 |
| 41 | 38,4 → no ar | 38,3 → no ar | 44,6 | 4,8 → 3,7 | 2,6 → 3,1 | 0,8 |
| **soma** | 2247,2 → 0,0 (em contato) | 2541,0 → 0,0 (em contato) |  | 106,5 → 37,7 (em contato) | 122,3 → 66,6 (em contato) | |

**Andar (um quadro a cada 25; nenhum quadro fora da tolerância nos 300):**

| Quadro | Tornozelo D: aprovado → v2 | Ponta D: aprovado → v2 | Tênis D × shape v2 (mm) | Tornozelo E: aprovado → v2 | Ponta E: aprovado → v2 | Tênis E × shape v2 (mm) |
|---|---|---|---|---|---|---|
| 25 | 0,1 → 0,0 | 0,0 → 0,1 | 0,5 | 0,1 → 0,0 | 0,1 → 0,0 | 0,4 |
| 50 | 0,1 → 0,0 | 0,1 → 0,1 | 0,5 | 0,0 → 0,0 | 0,1 → 0,0 | 0,4 |
| 75 | 0,1 → 0,0 | 0,2 → 0,0 | 0,6 | 0,1 → 0,0 | 0,2 → 0,0 | 0,5 |
| 100 | 0,2 → 0,1 | 0,1 → 0,1 | 0,4 | 0,2 → 0,0 | 0,2 → 0,0 | 0,4 |
| 125 | 0,1 → 0,0 | 0,0 → 0,1 | 0,6 | 0,1 → 0,0 | 0,0 → 0,1 | 0,4 |
| 150 | 0,1 → 0,1 | 0,1 → 0,2 | 0,6 | 0,1 → 0,0 | 0,2 → 0,1 | 0,4 |
| 175 | 0,4 → 0,2 | 0,3 → 0,1 | 0,4 | 0,2 → 0,0 | 0,2 → 0,0 | 0,6 |
| 200 | 0,2 → 0,1 | 0,2 → 0,1 | 0,6 | 0,3 → 0,0 | 0,3 → 0,0 | 0,5 |
| 225 | 0,0 → 0,1 | 0,0 → 0,1 | 0,5 | 0,1 → 0,0 | 0,1 → 0,0 | 0,4 |
| 250 | 0,0 → 0,0 | 0,0 → 0,0 | 0,3 | 0,0 → 0,0 | 0,0 → 0,0 | 0,3 |
| 275 | 0,1 → 0,0 | 0,1 → 0,0 | 0,4 | 0,1 → 0,0 | 0,1 → 0,0 | 0,3 |
| **soma** | 41,1 → 34,5 (em contato) | 44,1 → 41,7 (em contato) |  | 37,1 → 7,5 (em contato) | 40,1 → 13,9 (em contato) | |

## 8. Pente fino das outras ações de skate do arquivo (correção delas = tarefa seguinte)
202 ações com par `_skate` medidas com o tênis, todos os quadros (as de mais de 120 quadros, de 3 em 3): mão/braço × tronco,
braço × braço, perna × perna, perna × tronco e mão/braço × pernas (`pente_fino.py` → `pente_fino.json`, `pente_fino.md`).
- **`_APROVADA`: 20 de 38 têm vértice dentro** (tabela completa no fim). As piores: `xl_frear_APROVADA` (perna × perna
  11,3 mm no q63; braço D × pernas 5,5 mm; braço D × tronco 3,3 mm em 20 quadros), `vm_fs_180_APROVADA` (braço E × pernas
  11,1 mm no q21), `xl_curva_dir_APROVADA` (braço E × pernas 6,1 mm em 10 quadros), `xl_ollie_ar_APROVADA` (braço D × pernas
  3,4 mm). As 16 manobras `vm_*_APROVADA` da lista têm 1 vértice do braço E 1,5–1,7 mm dentro do tronco só no último quadro (q21).
- **Limpas (18):** as 13 de grind/slide/manual (`vm_boardslide`, `vm_casper`, `vm_crooked`, `vm_darkslide`, `vm_feeble`,
  `vm_grind_50_50`, `vm_grind_5_0`, `vm_lipslide`, `vm_manual`, `vm_nose_manual`, `vm_nosegrind`, `vm_smith`,
  `vm_tailslide`), `sk_carregar`, `sk_largar`, `sk_pegar`, `xl_curva_esq`, `xl_ollie`.
- Cópias de trabalho e trechos (`mn_*`, `sk_*`, `xl_t_*`, `xl_demo`): 105 de 164 com vértice dentro; as piores são
  `mn_kickflip_impact` (perna × tronco 69 mm), `mn_heelflip_extend` (perna × perna 50 mm), `mn_5_0_XL` / `mn_crooked_XL` /
  `mn_nosegrind_XL` (braço E × pernas 46 mm). Lista completa no fim.
- O pente fino não mediu tênis × shape nem biomecânica dessas ações; pelo que o andar e a remada mostraram, a sola de 21 mm
  deve estar dentro do shape em todas as que foram feitas descalças.

## 9. P01d — só preparado, nada executado no Blender
Por ordem do coordenador o P01d ficou parado; o que existe é só script e medida de leitura, em `tools/pedidos_2026-11-23/p01d_manobras/`:
- `medir_38.py` e `medidas/antes_*.json`: as 38 ações `_APROVADA` de skate medidas com o tênis (só leitura).
- `resumo_38.py` → `resumo_38.md` / `resumo_38.json`: as 38 precisam de versão nova (a sola de 21 mm fica dentro do shape em
  todas); torção acima de 36° em `vm_impossible` (41,0°), `xl_ollie_ar` (39,0°) e `xl_ollie_pop` (55,2°); `xl_frear` com perna
  dentro da outra (11,3 mm).
- `gerar_p01d.py` e `rodar_p01d.py`: gerador derivado do `gerar_v2.py` (sola a partir do quadril, normal do shape por quadro,
  assento automático, braço só onde há vértice dentro). **Ainda não foi rodado.**
- Nenhuma `_v2` das 20 ações foi entregue. Executa-se depois que o Eduardo vir a remada.

## 10. Fotos com tênis (viewport, `view_context=True`) — geração de 24/11 às 15:02–15:04, do arquivo de aprovação gravado às 15:04:18
Pasta `production/qa/evidence/pedidos_2026-11-23/p01c_remada/`: 442 fotos soltas (`antes_*` / `depois_*`) e **42 folhas**
"antes em cima, depois embaixo", todas da versão FINAL das quatro ações. Versões anteriores, só para comparação:
`versao_10h19_substituida/`, `antes_do_ajuste_laco_saida/`, `antes_das_emendas/`, `descalco_versao_anterior/`.

**As 42 folhas desta geração foram abertas e conferidas uma a uma em 24/11, depois da suspensão (só leitura dos .jpg, sem abrir o
Blender).** Em cada uma procurei: tênis colados ou um dentro do outro, tênis dentro do shape ou do chão, tornozelo, joelho ou
punho torcido, mão dentro do corpo, malha distorcida. **Não vi defeito em nenhuma das 42.** O que vi em cada grupo:
- **Saída (11)** — `folha_sai_lado`, `_frente`, `_cima` (q0, 2, 5, 10, 15, 20): corpo sobe do agachado para em pé, pés sempre
  sobre o shape, mãos fora das coxas. `folha_sai_zlado`, `_zfrente`, `_ztras`, `_zbaixo` (q0, 1, 2, emenda com o laço): pé
  direito de ponta sobre o shape no q0 (pose do laço) e logo acima dele nos q1–2, vão visível entre os tênis, joelhos sem
  torção visível, mão direita ao lado da coxa. `folha_sai_pes_zlado`, `_zfrente`, `_ztras`, `_zbaixo` (q5, 12, 13, 16, 18, 20):
  solas em cima do shape, sem afundar; tênis separados; no antes a sola afundava no shape.
- **Entrada (7)** — `folha_entra_lado`, `_frente`, `_cima` (q0, 2, 4, 6, 9, 11, 13): do em pé ao agachado, pé direito sai do
  shape e desce para o lado. `folha_entra_zlado`, `_zfrente`, `_ztras`, `_zbaixo` (q3, 4, 5, 7, 9, 13): tênis separados em
  todos (no antes estavam um dentro do outro nos q3–5), pé esquerdo assentado, pé direito passando por fora.
- **Laço (13)** — `folha_remar_lado_a/b`, `_frente_a/b`, `_cima_a/b` (q0…38): postura igual à aprovada; a vista de frente
  mostra a perna direita aberta para o lado. `folha_remar_zlado`, `_zfrente`, `_ztras`, `_zbaixo` (q1, 3, 26, 30, 32, 35, 39):
  vão entre os tênis em todos (no antes colados ou dentro nos q1, 3, 30, 32, 39 e pernas cruzadas no q35), pé de empurrar ao
  lado do shape, sola sobre o shape. `folha_remar_juntas_zfrente`, `_zlado`, `_ztras` (q6, 26, 33, 35, 38): quadril, joelhos e
  mãos sem malha entrando uma na outra; mãos ao lado das coxas.
- **Andar (11)** — `folha_andar_lado`, `_frente`, `_cima` (q0, 75, 150, 225, 299): parado em pé no shape, iguais entre si.
  `folha_andar_pes_zlado`, `_zfrente`, `_ztras`, `_zbaixo` (q0, 100, 200): os dois tênis em cima do shape (no antes a sola
  afundava), separados. `folha_andar_maos_zlado`, `_zladoE`, `_zfrente`, `_ztras` (q0, 112, 150, 299): mãos fora das coxas e do tronco.
Limite do que a foto prova: folgas de milímetros (sola a 0,3–0,9 mm do shape, pé direito 4–6,5 mm no ar na saída) não se
distinguem nas folhas; essas valem pelas medidas das seções 2 e 7. A vista de cima mostra pouco (a cabeça cobre os pés).

**Prints da tela:** `janela_blender_parada.png` (24/11, 15:05) foi tirado com a tela no **quadro 0**, não no q32, e com o
arquivo marcado como alterado: **não vale como o print "parado no q32"**. Esse print fica PENDENTE para quando o Blender for
liberado. `tela_final_blender.png` é da mesma captura.

## 11. Limitações reais
- O tênis medido é o padrão do guarda-roupa (`Tenis_T2`). Os outros calçados da loja têm outra forma; a folga de 22 mm do
  gerador é a margem para eles, mas não foram medidos um a um.
- O servidor MCP do Blender não conectou nesta sessão; o código foi mandado direto ao add-on MCP do Blender aberto (porta
  9876; o protocolo real do add-on 1.0.3 é `{"type":"execute","code":...}` terminado em `\0`).
- As emendas dependem de o jogo usar as ações `_skate` novas (o shape segue o pé). No Unity o `Skate.cs` também assenta o pé
  pela sola em tempo de execução; depois de exportar é preciso medir no Play.
- As quatro ações finais estão no arquivo de aprovação (15:04:18) e na cópia de trabalho leve; são as mesmas.

## 12. Scripts (`tools/pedidos_2026-11-23/p01c_remada/`)
- `calcar.py` (tênis), `gerar_v2.py` (gerador), `rodar_remar.py`, `rodar_entra_sai.py`, `rodar_andar.py` (parâmetros).
- Saída (24/11): `trilha_otima.py` (fora do Blender), `saida_ajuste.py`, `saida_ajuste_p2.py`, `limite_suave_sai.py`, `pitch_fino_sai.py`, `pitch_fino_e.py`, `deslize_medir.py`, `deslize_tabela.py`, `leve_sai_1019.py`, `janela_ajuste.sh`; parâmetros usados em `trilha_otima_p1b.json` e `trilha_otima_p2shape.json`. Tentativas descartadas, guardadas só como registro: `saida_pouso.py`, `saida_pes.py`, `saida_cravada.py`, `bracos_sai.py`, `suave_ls.py`.
- Emendas: `emendas_lib.py`, `e1_fontes_trilhas.py`, `e2_exato.py`, `limite_final.py`, `reparo.py`, `emendas_medir.py`,
  `emendas_diag.py`, `diag_ls.py`, `torn_exato.py`.
- Ordem completa no arquivo leve: `sh cadeia4.sh e1_fontes_trilhas.py rodar_andar.py rodar_remar.py rodar_entra_sai.py
  e2_exato.py limite_final.py reparo.py` (para se existir `tools/.PARAR_MEMORIA`; grava a cópia leve a cada passo); depois, com
  o arquivo de aprovação aberto, `leve_devolver.py` (ou `leve_devolver_3.py`) e `finalizar.py`.
- Medidas: `medir_lib.py`, `medir_antes.py`, `medir_depois.py`, `medir_depois_es.py`, `medir_andar.py`, `medir_andar_v2.py`,
  `conferir.py`, `pente_fino.py`, `tabelas.py`, `rel_partes.py`; saídas em `medidas/*.json`, `conferir.json`,
  `emendas_medidas.json`, `pente_fino.json`, `pente_fino.md`, `tabelas.md`, `cadeia_*.txt`.
- Fotos e tela: `fotos_lib.py`, `fotos_remar.py`, `fotos_es.py`, `fotos_sai_pes.py`, `fotos_andar.py`, `folha.py`,
  `folhas_todas.py`, `finalizar.py`, `tela.py`, `janela.ps1`, `estado.py`, `fechar.py`, `mcp_send.py`.

## 13. Próximos passos (fora desta tarefa)
1. **Suspenso por ordem do coordenador (24/11, 15:15).** Quando o Blender for liberado: tirar o print da janela parada em `xl_remar_v2`, quadro 32 (`ABRIR_PARA_APROVAR.bat` + `janela.ps1`). Depois, a aprovação do Eduardo.
2. Depois do "aprovado" (outra tarefa, com a trava do Unity): renomear para `_APROVADA`, exportar corpo e shape com
   `tools/skate_anim/exportar_xl_unity.py`, tirar o remendo `AfastarPes()` do `Skate.cs` (`aplicar_pes.py`) e medir no Play.
3. P01d: rodar o que está preparado (seção 9).

## 14. Tabelas por quadro (avatar calçado, antes → depois; cópia leve, 24/11 às 14:50–14:56)
"Folga pernas" = menor distância entre a malha de um tênis/canela e a da outra perna (negativo = dentro).
"Braço×perna" = menor distância de braços e mãos às pernas e tênis (negativo = dentro).
"Tênis × shape" = menor entre a folga vertical e a distância real (valores negativos no "antes" = sola abaixo do tampo);
"fora" = o tênis não está sobre nem perto do shape.

### Laço `xl_remar` (42 quadros)

| q | folga pernas mm (vért. dentro) antes → depois | membro×corpo (vért.) antes → depois | braço×perna mm (vért. dentro) antes → depois | tênis E × shape mm antes → depois | tênis D × shape mm antes → depois | tênis (pior dos dois): dentro do shape / do chão mm antes → depois | tênis D altura mín. (z) mm antes → depois | biomecânica fora | torção máx ° antes → depois |
|---|---|---|---|---|---|---|---|---|---|
| 0 | -9.3 (125) → 36.6 (0) | 130 → 0 | -12.3 (85) → 9.7 (0) | -1.8 → 0.8 | -1.9 → 44.6 | 27.5/0.0 → 0.0/0.0 | 51.2 → 88.8 | 0 → 0 | 12.1 → 16.2 |
| 1 | -11.4 (143) → 44.0 (0) | 143 → 0 | -12.9 (82) → 7.6 (0) | -2.0 → 0.8 | -2.0 → 43.9 | 24.0/0.0 → 0.0/0.0 | 49.5 → 88.3 | 0 → 0 | 12.6 → 15.6 |
| 2 | -14.8 (91) → 53.1 (0) | 91 → 0 | -8.8 (40) → 11.9 (0) | -2.0 → 0.7 | -1.8 → fora | 23.3/0.0 → 0.0/0.0 | 49.0 → 91.0 | 0 → 0 | 13.0 → 19.0 |
| 3 | -11.3 (199) → 36.7 (0) | 203 → 0 | -11.0 (60) → 16.9 (0) | -2.0 → 0.7 | -1.9 → 43.7 | 24.8/0.0 → 0.0/0.0 | 47.1 → 89.3 | 0 → 0 | 12.0 → 18.2 |
| 4 | -12.0 (177) → 46.7 (0) | 177 → 0 | -17.3 (89) → 15.8 (0) | -1.9 → 0.7 | -1.7 → 16.7 | 29.3/0.0 → 0.0/0.0 | 44.9 → 77.7 | 0 → 0 | 9.1 → 11.1 |
| 5 | -11.1 (67) → 65.3 (0) | 69 → 0 | -21.4 (118) → 12.3 (0) | -1.9 → 0.7 | -2.0 → 1.8 | 32.0/0.0 → 0.0/0.0 | 42.3 → 70.8 | 0 → 0 | 8.7 → 10.0 |
| 6 | 18.3 (0) → 73.3 (0) | 1 → 0 | -19.5 (129) → 12.4 (0) | -1.9 → 0.7 | -1.9 → 7.9 | 33.2/0.0 → 0.0/0.0 | 41.0 → 74.0 | 0 → 0 | 7.4 → 12.0 |
| 7 | 32.5 (0) → 95.0 (0) | 3 → 0 | -18.4 (86) → 13.5 (0) | -2.0 → 0.7 | -1.8 → 8.2 | 32.9/0.0 → 0.0/0.0 | 42.4 → 49.4 | 0 → 0 | 7.2 → 14.3 |
| 8 | 47.9 (0) → 101.8 (0) | 1 → 0 | -7.4 (31) → 23.2 (0) | -2.0 → 0.8 | -1.8 → 10.0 | 34.9/0.0 → 0.0/0.0 | 62.1 → 24.7 | 0 → 0 | 10.3 → 19.1 |
| 9 | 167.4 (0) → 198.9 (0) | 0 → 0 | -9.3 (42) → 18.3 (0) | -2.0 → 0.8 | fora → 21.6 | 22.8/33.8 → 0.0/0.0 | -33.8 → 0.5 | 0 → 0 | 8.7 → 15.9 |
| 10 | 239.2 (0) → 248.7 (0) | 0 → 0 | -19.4 (86) → 9.2 (0) | -1.8 → 0.7 | fora → 40.6 | 22.6/34.3 → 0.0/0.0 | -34.3 → 0.5 | 0 → 0 | 9.2 → 14.9 |
| 11 | >300 (0) → >300 (0) | 0 → 0 | -23.4 (98) → 3.5 (0) | -1.8 → 0.8 | fora → fora | 22.6/33.7 → 0.0/0.0 | -33.7 → 0.5 | 0 → 0 | 9.3 → 14.0 |
| 12 | >300 (0) → >300 (0) | 0 → 0 | -18.6 (90) → 9.7 (0) | -2.0 → 0.7 | fora → fora | 22.6/35.2 → 0.0/0.0 | -35.2 → 0.5 | 0 → 0 | 8.9 → 11.9 |
| 13 | >300 (0) → >300 (0) | 0 → 0 | -11.4 (54) → 15.6 (0) | -2.0 → 0.8 | fora → fora | 22.6/34.5 → 0.0/0.0 | -34.5 → 0.5 | 0 → 0 | 9.0 → 12.2 |
| 14 | >300 (0) → >300 (0) | 0 → 0 | -7.5 (44) → 17.0 (0) | -2.0 → 0.7 | fora → fora | 22.6/30.3 → 0.0/0.0 | -30.3 → 0.5 | 0 → 0 | 16.7 → 20.0 |
| 15 | >300 (0) → >300 (0) | 0 → 0 | -3.9 (19) → 15.2 (0) | -1.9 → 0.7 | fora → fora | 22.5/0.0 → 0.0/0.0 | 4.9 → 28.0 | 0 → 0 | 13.4 → 15.8 |
| 16 | >300 (0) → >300 (0) | 0 → 0 | 1.0 (0) → 14.7 (0) | -2.0 → 0.9 | fora → fora | 22.6/0.0 → 0.0/0.0 | 45.0 → 67.1 | 0 → 0 | 9.8 → 11.5 |
| 17 | >300 (0) → >300 (0) | 0 → 0 | 7.0 (0) → 14.5 (0) | -1.7 → 0.9 | fora → fora | 22.7/0.0 → 0.0/0.0 | 75.9 → 97.5 | 0 → 0 | 8.6 → 9.9 |
| 18 | >300 (0) → >300 (0) | 0 → 0 | 5.8 (0) → 12.0 (0) | -1.9 → 0.9 | fora → fora | 22.8/0.0 → 0.0/0.0 | 98.8 → 120.0 | 0 → 0 | 7.2 → 8.3 |
| 19 | >300 (0) → >300 (0) | 0 → 0 | 0.4 (0) → 8.7 (0) | -1.8 → 0.9 | fora → fora | 22.8/0.0 → 0.0/0.0 | 113.3 → 134.3 | 0 → 0 | 6.3 → 7.5 |
| 20 | >300 (0) → >300 (0) | 0 → 0 | -1.9 (4) → 5.7 (0) | -1.8 → 0.7 | fora → fora | 22.8/0.0 → 0.0/0.0 | 114.6 → 135.2 | 0 → 0 | 5.9 → 6.6 |
| 21 | >300 (0) → >300 (0) | 0 → 0 | -9.7 (28) → 6.5 (0) | -1.7 → 0.8 | fora → fora | 22.8/0.0 → 0.0/0.0 | 106.3 → 126.5 | 0 → 0 | 5.8 → 5.8 |
| 22 | 258.2 (0) → 248.7 (0) | 0 → 0 | -15.3 (52) → 10.0 (0) | -1.8 → 0.8 | fora → 164.7 | 22.9/0.0 → 0.0/0.0 | 88.3 → 108.6 | 0 → 0 | 5.5 → 5.5 |
| 23 | 180.2 (0) → 166.2 (0) | 0 → 0 | -17.1 (55) → 16.5 (0) | -1.9 → 0.8 | fora → 1.6 | 16.6/0.0 → 0.0/0.0 | 66.8 → 93.8 | 0 → 0 | 6.8 → 6.6 |
| 24 | 101.4 (0) → 99.8 (0) | 0 → 0 | -18.3 (52) → 25.0 (0) | -2.0 → 0.9 | 8.4 → 1.9 | 16.9/0.0 → 0.0/0.0 | 45.9 → 76.8 | 0 → 0 | 10.0 → 9.8 |
| 25 | 26.9 (0) → 39.0 (0) | 0 → 0 | -19.8 (58) → 33.8 (0) | -2.0 → 0.8 | -2.0 → 0.5 | 31.4/0.0 → 0.0/0.0 | 47.1 → 74.8 | 0 → 0 | 12.3 → 12.1 |
| 26 | 3.7 (0) → 33.3 (0) | 3 → 0 | -29.3 (95) → 34.4 (0) | -1.9 → 0.5 | -1.9 → 1.7 | 31.9/0.0 → 0.0/0.0 | 42.5 → 76.0 | 0 → 0 | 15.1 → 14.8 |
| 27 | -10.1 (173) → 40.9 (0) | 173 → 0 | -37.6 (151) → 24.0 (0) | -2.0 → 0.6 | -1.8 → 1.8 | 32.5/0.0 → 0.0/0.0 | 41.7 → 75.9 | 0 → 0 | 16.4 → 17.6 |
| 28 | -11.4 (304) → 23.8 (0) | 304 → 0 | -40.6 (189) → 20.4 (0) | -1.6 → 0.5 | -1.9 → 1.6 | 32.1/0.0 → 0.0/0.0 | 42.1 → 68.1 | 0 → 0 | 18.1 → 19.5 |
| 29 | -10.9 (221) → 30.5 (0) | 221 → 0 | -40.1 (348) → 10.2 (0) | -1.7 → 0.4 | -2.0 → 38.9 | 30.7/0.0 → 0.0/0.0 | 43.0 → 75.9 | 0 → 0 | 22.4 → 24.1 |
| 30 | -11.3 (345) → 26.9 (0) | 345 → 0 | -38.4 (228) → 13.1 (0) | -1.9 → 0.3 | -1.7 → 41.7 | 29.9/0.0 → 0.0/0.0 | 46.8 → 82.1 | 0 → 0 | 19.8 → 21.4 |
| 31 | -11.4 (362) → 21.7 (0) | 362 → 0 | -34.9 (221) → 11.8 (0) | -2.0 → 0.4 | -1.5 → 40.6 | 31.2/0.0 → 0.0/0.0 | 50.0 → 87.5 | 0 → 0 | 20.0 → 21.6 |
| 32 | -18.7 (298) → 22.0 (0) | 298 → 0 | -34.2 (287) → 8.3 (0) | -2.0 → 0.4 | -1.9 → 36.0 | 31.6/0.0 → 0.0/0.0 | 58.0 → 95.9 | 0 → 0 | 23.5 → 25.3 |
| 33 | -7.5 (143) → 44.5 (0) | 143 → 0 | -37.2 (336) → 5.2 (0) | -2.0 → 0.5 | 9.6 → fora | 31.9/0.0 → 0.0/0.0 | 112.5 → 155.0 | 0 → 0 | 27.2 → 29.1 |
| 34 | 9.9 (0) → 59.1 (0) | 0 → 0 | -34.3 (315) → 6.3 (0) | -2.0 → 0.6 | 7.8 → fora | 32.0/0.0 → 0.0/0.0 | 118.0 → 160.2 | 0 → 0 | 27.3 → 29.2 |
| 35 | 20.4 (0) → 66.5 (0) | 0 → 0 | -31.8 (290) → 5.7 (0) | -1.9 → 0.4 | 4.3 → fora | 32.0/0.0 → 0.0/0.0 | 119.2 → 161.2 | 0 → 0 | 27.2 → 29.2 |
| 36 | 18.9 (0) → 66.5 (0) | 0 → 0 | -30.8 (262) → 3.8 (0) | -1.9 → 0.4 | -0.4 → fora | 31.7/0.0 → 0.0/0.0 | 113.6 → 155.6 | 0 → 0 | 27.0 → 29.1 |
| 37 | 1.8 (0) → 55.8 (0) | 0 → 0 | -29.4 (226) → 3.0 (0) | -1.9 → 0.5 | -1.8 → fora | 32.0/0.0 → 0.0/0.0 | 103.5 → 145.5 | 0 → 0 | 26.0 → 28.4 |
| 38 | -11.3 (180) → 34.7 (0) | 182 → 0 | -28.3 (211) → 6.1 (0) | -1.6 → 0.5 | -1.9 → 40.8 | 34.7/0.0 → 0.0/0.0 | 71.4 → 113.0 | 0 → 0 | 24.2 → 26.7 |
| 39 | -11.1 (189) → 30.5 (0) | 195 → 0 | -16.0 (118) → 7.0 (0) | -1.9 → 0.3 | -1.8 → 36.2 | 30.8/0.0 → 0.0/0.0 | 58.0 → 94.5 | 0 → 0 | 13.7 → 15.4 |
| 40 | -11.1 (189) → 30.5 (0) | 193 → 0 | -13.2 (99) → 9.5 (0) | -1.9 → 0.6 | -1.8 → 36.2 | 30.8/0.0 → 0.0/0.0 | 58.0 → 94.5 | 0 → 0 | 13.7 → 15.4 |
| 41 | -9.3 (125) → 36.6 (0) | 130 → 0 | -12.3 (85) → 9.7 (0) | -1.8 → 0.8 | -1.9 → 44.6 | 27.5/0.0 → 0.0/0.0 | 51.2 → 88.8 | 0 → 0 | 12.1 → 16.2 |

Resumo: pior folga das pernas **-18.7 → 21.7 mm**; quadros com folga < 15 mm: **20 → 0**; vértices dentro (pernas): 3331 → 0; membro×corpo: 3367 → 0; braço×perna: 4863 → 0 vértices dentro, pior -40.6 → 3.0 mm; torção máx 27.3 → 29.2°; biomecânica fora 0 → 0.

### Entrada `xl_remar_entra` (15 quadros)

| q | folga pernas mm (vért. dentro) antes → depois | membro×corpo (vért.) antes → depois | braço×perna mm (vért. dentro) antes → depois | tênis E × shape mm antes → depois | tênis D × shape mm antes → depois | tênis (pior dos dois): dentro do shape / do chão mm antes → depois | tênis D altura mín. (z) mm antes → depois | biomecânica fora | torção máx ° antes → depois |
|---|---|---|---|---|---|---|---|---|---|
| 0 | -11.1 (52) → 151.0 (0) | 52 → 0 | 19.1 (0) → 3.1 (0) | -1.9 → 0.5 | -2.0 → 0.4 | 23.7/0.0 → 0.0/0.0 | 50.7 → 64.6 | 0 → 0 | 18.1 → 11.7 |
| 1 | -7.8 (33) → 143.7 (0) | 33 → 0 | 19.4 (0) → 8.0 (0) | -1.9 → 0.8 | -1.8 → 0.5 | 23.8/0.0 → 0.0/0.0 | 47.6 → 64.4 | 0 → 0 | 17.0 → 11.2 |
| 2 | -5.5 (20) → 116.1 (0) | 20 → 0 | 12.1 (0) → 19.0 (0) | -1.9 → 0.5 | 10.4 → 11.5 | 23.6/0.0 → 0.0/0.0 | 61.4 → 68.6 | 0 → 0 | 15.7 → 10.6 |
| 3 | -9.6 (33) → 71.4 (0) | 33 → 0 | 11.7 (0) → 27.0 (0) | -1.9 → 0.5 | 19.9 → 24.1 | 23.5/0.0 → 0.0/0.0 | 61.2 → 72.0 | 0 → 0 | 14.2 → 9.8 |
| 4 | -23.7 (57) → 31.5 (0) | 57 → 0 | -1.9 (11) → 21.3 (0) | -2.0 → 0.5 | 69.0 → 68.9 | 23.3/0.0 → 0.0/0.0 | 104.8 → 106.2 | 0 → 0 | 28.7 → 20.4 |
| 5 | -23.6 (50) → 17.9 (0) | 50 → 0 | -10.3 (33) → 13.7 (0) | -2.0 → 0.5 | 110.7 → 135.9 | 23.2/0.0 → 0.0/0.0 | 142.1 → 158.5 | 0 → 0 | 36.1 → 31.2 |
| 6 | -23.1 (35) → 25.3 (0) | 35 → 0 | -9.8 (35) → 12.3 (0) | -1.9 → 0.5 | 125.1 → 163.5 | 21.1/0.0 → 0.0/0.0 | 153.0 → 185.3 | 0 → 0 | 34.1 → 31.5 |
| 7 | -27.4 (46) → 30.3 (0) | 46 → 0 | -8.8 (33) → 16.1 (0) | -2.0 → 0.4 | 103.6 → 174.8 | 26.6/0.0 → 0.0/0.0 | 151.7 → 184.4 | 0 → 0 | 31.6 → 31.1 |
| 8 | -24.7 (49) → 40.6 (0) | 49 → 0 | -14.6 (53) → 11.9 (0) | -1.9 → 0.5 | 76.6 → 165.4 | 31.2/0.0 → 0.0/0.0 | 150.1 → 172.8 | 0 → 0 | 28.0 → 25.5 |
| 9 | -15.8 (71) → 17.0 (0) | 71 → 0 | -5.1 (31) → 16.3 (0) | -1.8 → 0.6 | 47.4 → 120.1 | 35.6/0.0 → 0.0/0.0 | 151.1 → 151.4 | 0 → 0 | 18.0 → 17.5 |
| 10 | 16.1 (0) → 18.0 (0) | 0 → 0 | -5.9 (40) → 13.9 (0) | -1.7 → 0.4 | 57.4 → fora | 37.5/0.0 → 0.0/0.0 | 146.9 → 129.1 | 0 → 0 | 18.5 → 17.8 |
| 11 | 33.5 (0) → 15.7 (0) | 0 → 0 | -6.5 (29) → 14.4 (0) | -1.7 → 0.5 | 34.8 → 45.0 | 36.2/0.0 → 0.0/0.0 | 128.4 → 105.8 | 0 → 0 | 22.8 → 17.8 |
| 12 | 11.0 (0) → 24.8 (0) | 0 → 0 | -5.8 (36) → 17.3 (0) | -1.6 → 0.4 | 0.0 → 39.6 | 35.7/0.0 → 0.0/0.0 | 99.4 → 90.9 | 0 → 0 | 24.7 → 15.5 |
| 13 | -11.7 (526) → 38.3 (0) | 527 → 0 | -9.9 (70) → 9.7 (0) | -2.0 → 0.7 | -1.9 → 45.3 | 34.5/0.0 → 0.0/0.0 | 86.8 → 88.8 | 0 → 0 | 22.6 → 16.2 |
| 14 | -11.7 (526) → 36.6 (0) | 527 → 0 | -11.8 (107) → 9.7 (0) | -2.0 → 0.8 | -1.9 → 44.6 | 34.5/0.0 → 0.0/0.0 | 86.8 → 88.8 | 0 → 0 | 22.6 → 16.2 |

Resumo: pior folga das pernas **-27.4 → 15.7 mm**; quadros com folga < 15 mm: **13 → 0**; vértices dentro (pernas): 1498 → 0; membro×corpo: 1500 → 0; braço×perna: 478 → 0 vértices dentro, pior -14.6 → 3.1 mm; torção máx 36.1 → 31.5°; biomecânica fora 0 → 0.

### Saída `xl_remar_sai` (21 quadros)

| q | folga pernas mm (vért. dentro) antes → depois | membro×corpo (vért.) antes → depois | braço×perna mm (vért. dentro) antes → depois | tênis E × shape mm antes → depois | tênis D × shape mm antes → depois | tênis (pior dos dois): dentro do shape / do chão mm antes → depois | tênis D altura mín. (z) mm antes → depois | biomecânica fora | torção máx ° antes → depois |
|---|---|---|---|---|---|---|---|---|---|
| 0 | 0.4 (0) → 39.0 (0) | 1 → 0 | -3.2 (13) → 33.8 (0) | -1.8 → 0.8 | -2.0 → 0.5 | 40.2/0.0 → 0.0/0.0 | 47.2 → 74.8 | 0 → 0 | 14.3 → 12.1 |
| 1 | 7.5 (0) → 19.0 (0) | 0 → 0 | -1.8 (10) → 29.0 (0) | -1.9 → 0.8 | -2.0 → 4.0 | 36.4/0.0 → 0.0/0.0 | 46.8 → 78.3 | 0 → 0 | 15.0 → 14.0 |
| 2 | 16.9 (0) → 20.5 (0) | 0 → 0 | -0.8 (2) → 21.1 (0) | -1.6 → 0.7 | -2.0 → 6.0 | 28.0/0.0 → 0.0/0.0 | 46.2 → 80.3 | 0 → 0 | 15.8 → 15.5 |
| 3 | 27.2 (0) → 22.8 (0) | 0 → 0 | -0.5 (4) → 17.5 (0) | -0.9 → 0.3 | -1.8 → 6.5 | 28.8/0.0 → 0.0/0.0 | 45.5 → 80.8 | 0 → 0 | 16.6 → 16.2 |
| 4 | 38.7 (0) → 41.4 (0) | 0 → 0 | 0.1 (0) → 15.4 (0) | -1.5 → 0.6 | -2.0 → 5.7 | 29.6/0.0 → 0.0/0.0 | 44.6 → 80.0 | 0 → 0 | 17.3 → 16.7 |
| 5 | 52.5 (0) → 63.0 (0) | 0 → 0 | 0.3 (0) → 18.4 (0) | -1.0 → 0.4 | -2.0 → 4.0 | 31.1/0.0 → 0.0/0.0 | 43.2 → 78.2 | 0 → 0 | 17.8 → 16.7 |
| 6 | 70.0 (0) → 91.7 (0) | 0 → 0 | 0.5 (0) → 11.9 (0) | 0.1 → 0.6 | -2.0 → 0.8 | 30.6/0.0 → 0.0/0.0 | 43.6 → 75.0 | 0 → 0 | 18.0 → 16.4 |
| 7 | 84.9 (0) → 107.9 (0) | 0 → 0 | 0.4 (0) → 7.7 (0) | -1.2 → 0.5 | -2.0 → 0.8 | 31.6/0.0 → 0.0/0.0 | 42.6 → 75.0 | 0 → 0 | 18.1 → 17.0 |
| 8 | 86.2 (0) → 105.3 (0) | 0 → 0 | 0.3 (0) → 6.2 (0) | -1.9 → 0.4 | -2.0 → 0.7 | 32.0/0.0 → 0.0/0.0 | 42.3 → 75.0 | 0 → 0 | 17.9 → 17.3 |
| 9 | 71.0 (0) → 93.3 (0) | 0 → 0 | -5.3 (38) → 8.9 (0) | -1.9 → 0.6 | -2.0 → 0.5 | 32.1/0.0 → 0.0/0.0 | 42.0 → 74.7 | 0 → 0 | 17.6 → 16.2 |
| 10 | 61.3 (0) → 79.7 (0) | 0 → 0 | -8.0 (50) → 13.4 (0) | -2.0 → 0.5 | -1.1 → 0.4 | 32.5/0.0 → 0.0/0.0 | 38.3 → 74.6 | 0 → 0 | 17.3 → 12.1 |
| 11 | 54.0 (0) → 62.2 (0) | 0 → 0 | -8.5 (56) → 13.7 (0) | -1.6 → 0.6 | -0.8 → 0.6 | 30.8/0.0 → 0.0/0.0 | 31.3 → 74.6 | 0 → 0 | 16.8 → 10.8 |
| 12 | 51.9 (0) → 55.6 (0) | 0 → 0 | -11.1 (67) → 14.2 (0) | -1.8 → 0.5 | -1.9 → 0.6 | 29.0/0.0 → 0.0/0.0 | 26.8 → 74.1 | 0 → 0 | 15.8 → 12.2 |
| 13 | 48.1 (0) → 52.2 (0) | 0 → 0 | -17.1 (88) → 15.2 (0) | -1.0 → 0.6 | -2.0 → 0.4 | 28.6/0.0 → 0.0/0.0 | 27.1 → 72.4 | 0 → 0 | 15.2 → 12.1 |
| 14 | 70.8 (0) → 62.5 (0) | 0 → 0 | -25.4 (133) → 14.7 (0) | -1.5 → 0.5 | -1.3 → 0.4 | 23.7/0.0 → 0.0/0.0 | 29.3 → 69.9 | 0 → 0 | 14.0 → 11.6 |
| 15 | 126.6 (0) → 115.9 (0) | 0 → 0 | -28.2 (146) → 8.9 (0) | -2.0 → 0.3 | -1.9 → 0.4 | 27.2/0.0 → 0.0/0.0 | 31.4 → 65.4 | 0 → 0 | 12.1 → 10.8 |
| 16 | 165.5 (0) → 154.5 (0) | 0 → 0 | -28.7 (186) → 4.7 (0) | -1.8 → 0.4 | -1.7 → 0.6 | 30.7/0.0 → 0.0/0.0 | 32.8 → 62.8 | 0 → 0 | 10.6 → 9.3 |
| 17 | 162.9 (0) → 155.8 (0) | 0 → 0 | -19.1 (162) → 5.2 (0) | -1.9 → 0.5 | -1.9 → 0.6 | 26.6/0.0 → 0.0/0.0 | 33.6 → 62.1 | 0 → 0 | 10.1 → 8.7 |
| 18 | 157.9 (0) → 153.1 (0) | 0 → 0 | -13.0 (92) → 2.9 (0) | -1.7 → 0.4 | -1.7 → 0.6 | 23.9/0.0 → 0.0/0.0 | 33.8 → 63.4 | 0 → 0 | 9.5 → 10.1 |
| 19 | 157.3 (0) → 150.8 (0) | 2 → 0 | -6.6 (55) → 3.1 (0) | -1.9 → 0.5 | -1.0 → 0.6 | 22.7/0.0 → 0.0/0.0 | 33.8 → 64.9 | 0 → 0 | 9.0 → 11.7 |
| 20 | 157.3 (0) → 151.0 (0) | 3 → 0 | -5.8 (32) → 3.1 (0) | -1.9 → 0.5 | -1.0 → 0.4 | 22.7/0.0 → 0.0/0.0 | 33.8 → 64.6 | 0 → 0 | 9.0 → 11.7 |

Resumo: pior folga das pernas **0.4 → 19.0 mm**; quadros com folga < 15 mm: **2 → 0**; vértices dentro (pernas): 0 → 0; membro×corpo: 6 → 0; braço×perna: 1134 → 0 vértices dentro, pior -28.7 → 2.9 mm; torção máx 18.1 → 17.3°; biomecânica fora 0 → 0.

### Andar `xl_andar` (300 quadros)

| q | folga pernas mm (vért. dentro) antes → depois | membro×corpo (vért.) antes → depois | braço×perna mm (vért. dentro) antes → depois | tênis E × shape mm antes → depois | tênis D × shape mm antes → depois | tênis (pior dos dois): dentro do shape / do chão mm antes → depois | tênis D altura mín. (z) mm antes → depois | biomecânica fora | torção máx ° antes → depois |
|---|---|---|---|---|---|---|---|---|---|
| 0 | 144.2 (0) → 150.8 (0) | 4 → 0 | -13.0 (73) → 3.2 (0) | -1.9 → 0.5 | -1.9 → 0.4 | 28.3/0.0 → 0.0/0.0 | 41.6 → 64.6 | 0 → 0 | 9.0 → 9.1 |
| 1 | 144.3 (0) → 150.9 (0) | 3 → 0 | -13.2 (76) → 3.4 (0) | -1.9 → 0.5 | -1.9 → 0.4 | 28.3/0.0 → 0.0/0.0 | 41.6 → 64.6 | 0 → 0 | 9.0 → 9.1 |
| 2 | 144.5 (0) → 151.1 (0) | 3 → 0 | -12.8 (65) → 4.5 (0) | -1.9 → 0.5 | -1.9 → 0.4 | 28.3/0.0 → 0.0/0.0 | 41.6 → 64.6 | 0 → 0 | 9.1 → 9.2 |
| 3 | 144.8 (0) → 151.4 (0) | 2 → 0 | -11.2 (55) → 5.2 (0) | -1.8 → 0.4 | -1.9 → 0.4 | 28.3/0.0 → 0.0/0.0 | 41.6 → 64.6 | 0 → 0 | 9.1 → 9.2 |
| 4 | 145.0 (0) → 151.7 (0) | 2 → 0 | -8.4 (44) → 6.3 (0) | -1.8 → 0.4 | -2.0 → 0.4 | 28.3/0.0 → 0.0/0.0 | 41.5 → 64.5 | 0 → 0 | 9.2 → 9.3 |
| 5 | 145.3 (0) → 152.0 (0) | 2 → 0 | -5.2 (24) → 7.7 (0) | -2.0 → 0.4 | -2.0 → 0.3 | 28.3/0.0 → 0.0/0.0 | 41.5 → 64.5 | 0 → 0 | 9.2 → 9.3 |
| 6 | 145.6 (0) → 152.3 (0) | 1 → 0 | -2.2 (9) → 9.5 (0) | -1.8 → 0.4 | -1.9 → 0.5 | 28.3/0.0 → 0.0/0.0 | 41.5 → 64.7 | 0 → 0 | 9.3 → 9.4 |
| 7 | 145.8 (0) → 152.5 (0) | 1 → 0 | 0.2 (0) → 11.6 (0) | -2.0 → 0.4 | -1.9 → 0.5 | 28.2/0.0 → 0.0/0.0 | 41.4 → 64.7 | 0 → 0 | 9.4 → 9.5 |
| 8 | 146.1 (0) → 152.7 (0) | 0 → 0 | 1.3 (0) → 10.6 (0) | -1.8 → 0.5 | -1.8 → 0.4 | 28.2/0.0 → 0.0/0.0 | 41.3 → 64.6 | 0 → 0 | 9.4 → 9.6 |
| 9 | 146.3 (0) → 152.5 (0) | 0 → 0 | 1.7 (0) → 9.2 (0) | -2.0 → 0.5 | -1.7 → 0.5 | 28.3/0.0 → 0.0/0.0 | 41.3 → 64.6 | 0 → 0 | 9.5 → 9.7 |
| 10 | 146.5 (0) → 152.3 (0) | 1 → 0 | 1.6 (0) → 7.8 (0) | -2.0 → 0.5 | -1.6 → 0.5 | 28.3/0.0 → 0.0/0.0 | 41.2 → 64.5 | 0 → 0 | 9.6 → 9.8 |
| 11 | 146.8 (0) → 152.7 (0) | 0 → 0 | 1.4 (0) → 6.6 (0) | -1.9 → 0.5 | -1.6 → 0.4 | 28.3/0.0 → 0.0/0.0 | 41.2 → 64.5 | 0 → 0 | 9.6 → 9.8 |
| 12 | 147.0 (0) → 152.9 (0) | 0 → 0 | 1.6 (0) → 5.8 (0) | -2.0 → 0.5 | -1.7 → 0.4 | 28.3/0.0 → 0.0/0.0 | 41.2 → 64.5 | 0 → 0 | 9.7 → 9.9 |
| 13 | 147.1 (0) → 153.0 (0) | 0 → 0 | 2.1 (0) → 5.5 (0) | -2.0 → 0.5 | -1.6 → 0.4 | 28.3/0.0 → 0.0/0.0 | 41.2 → 64.5 | 0 → 0 | 9.7 → 9.9 |
| 14 | 147.2 (0) → 153.1 (0) | 0 → 0 | 2.8 (0) → 5.6 (0) | -1.9 → 0.5 | -1.6 → 0.4 | 28.3/0.0 → 0.0/0.0 | 41.2 → 64.5 | 0 → 0 | 9.8 → 10.0 |
| 15 | 147.3 (0) → 153.1 (0) | 0 → 0 | 3.7 (0) → 5.8 (0) | -1.9 → 0.5 | -1.6 → 0.3 | 28.3/0.0 → 0.0/0.0 | 41.1 → 64.4 | 0 → 0 | 9.8 → 10.0 |
| 16 | 147.3 (0) → 153.1 (0) | 0 → 0 | 4.5 (0) → 5.9 (0) | -1.9 → 0.4 | -1.6 → 0.4 | 28.3/0.0 → 0.0/0.0 | 41.1 → 64.4 | 0 → 0 | 9.8 → 10.0 |
| 17 | 147.4 (0) → 153.0 (0) | 0 → 0 | 5.2 (0) → 5.9 (0) | -1.9 → 0.4 | -1.6 → 0.4 | 28.3/0.0 → 0.0/0.0 | 41.1 → 64.4 | 0 → 0 | 9.8 → 10.0 |
| 18 | 147.4 (0) → 153.0 (0) | 0 → 0 | 5.7 (0) → 6.0 (0) | -2.0 → 0.4 | -1.6 → 0.4 | 28.3/0.0 → 0.0/0.0 | 41.1 → 64.5 | 0 → 0 | 9.8 → 10.0 |
| 19 | 147.5 (0) → 152.9 (0) | 0 → 0 | 6.1 (0) → 6.0 (0) | -2.0 → 0.4 | -1.6 → 0.4 | 28.3/0.0 → 0.0/0.0 | 41.1 → 64.5 | 0 → 0 | 9.8 → 10.1 |
| 20 | 147.5 (0) → 152.8 (0) | 0 → 0 | 6.4 (0) → 6.0 (0) | -2.0 → 0.4 | -1.6 → 0.4 | 28.3/0.0 → 0.0/0.0 | 41.2 → 64.5 | 0 → 0 | 9.8 → 10.1 |
| 21 | 147.6 (0) → 152.8 (0) | 0 → 0 | 6.6 (0) → 5.9 (0) | -2.0 → 0.4 | -1.7 → 0.4 | 28.3/0.0 → 0.0/0.0 | 41.2 → 64.5 | 0 → 0 | 9.8 → 10.1 |
| 22 | 147.6 (0) → 152.8 (0) | 0 → 0 | 6.7 (0) → 5.8 (0) | -2.0 → 0.4 | -1.7 → 0.4 | 28.3/0.0 → 0.0/0.0 | 41.2 → 64.6 | 0 → 0 | 9.9 → 10.1 |
| 23 | 147.7 (0) → 152.7 (0) | 0 → 0 | 6.8 (0) → 5.6 (0) | -2.0 → 0.4 | -1.7 → 0.5 | 28.3/0.0 → 0.0/0.0 | 41.2 → 64.6 | 0 → 0 | 9.9 → 10.2 |
| 24 | 147.7 (0) → 152.7 (0) | 0 → 0 | 7.0 (0) → 5.3 (0) | -2.0 → 0.4 | -1.7 → 0.5 | 28.3/0.0 → 0.0/0.0 | 41.2 → 64.6 | 0 → 0 | 9.9 → 10.2 |
| 25 | 147.8 (0) → 152.7 (0) | 0 → 0 | 7.1 (0) → 5.2 (0) | -2.0 → 0.4 | -1.7 → 0.5 | 28.3/0.0 → 0.0/0.0 | 41.2 → 64.6 | 0 → 0 | 9.9 → 10.2 |
| 26 | 147.9 (0) → 152.7 (0) | 0 → 0 | 7.3 (0) → 5.1 (0) | -2.0 → 0.4 | -1.7 → 0.5 | 28.3/0.0 → 0.0/0.0 | 41.3 → 64.7 | 0 → 0 | 10.0 → 10.3 |
| 27 | 148.1 (0) → 152.6 (0) | 0 → 0 | 7.4 (0) → 5.2 (0) | -2.0 → 0.4 | -1.8 → 0.5 | 28.3/0.0 → 0.0/0.0 | 41.3 → 64.7 | 0 → 0 | 10.0 → 10.3 |
| 28 | 148.2 (0) → 152.6 (0) | 0 → 0 | 7.6 (0) → 5.5 (0) | -2.0 → 0.4 | -1.8 → 0.5 | 28.3/0.0 → 0.0/0.0 | 41.3 → 64.7 | 0 → 0 | 10.0 → 10.3 |
| 29 | 148.3 (0) → 152.6 (0) | 0 → 0 | 7.7 (0) → 5.6 (0) | -2.0 → 0.4 | -1.8 → 0.5 | 28.3/0.0 → 0.0/0.0 | 41.3 → 64.8 | 0 → 0 | 10.0 → 10.3 |
| 30 | 148.4 (0) → 152.6 (0) | 0 → 0 | 7.8 (0) → 5.9 (0) | -2.0 → 0.4 | -1.8 → 0.5 | 28.3/0.0 → 0.0/0.0 | 41.4 → 64.8 | 0 → 0 | 10.0 → 10.4 |
| 31 | 148.5 (0) → 152.7 (0) | 0 → 0 | 7.9 (0) → 6.3 (0) | -2.0 → 0.4 | -1.9 → 0.6 | 28.2/0.0 → 0.0/0.0 | 41.4 → 64.9 | 0 → 0 | 10.1 → 10.4 |
| 32 | 148.6 (0) → 152.7 (0) | 0 → 0 | 8.0 (0) → 6.8 (0) | -2.0 → 0.4 | -1.9 → 0.6 | 28.2/0.0 → 0.0/0.0 | 41.4 → 64.9 | 0 → 0 | 10.1 → 10.4 |
| 33 | 148.7 (0) → 152.7 (0) | 0 → 0 | 8.1 (0) → 6.9 (0) | -1.9 → 0.4 | -1.9 → 0.6 | 28.2/0.0 → 0.0/0.0 | 41.4 → 64.9 | 0 → 0 | 10.1 → 10.5 |
| 34 | 148.8 (0) → 152.7 (0) | 0 → 0 | 8.2 (0) → 6.6 (0) | -2.0 → 0.4 | -2.0 → 0.3 | 28.2/0.0 → 0.0/0.0 | 41.5 → 64.6 | 0 → 0 | 10.1 → 10.5 |
| 35 | 148.9 (0) → 152.8 (0) | 0 → 0 | 8.2 (0) → 6.2 (0) | -2.0 → 0.4 | -1.9 → 0.3 | 28.2/0.0 → 0.0/0.0 | 41.5 → 64.7 | 0 → 0 | 10.1 → 10.5 |
| 36 | 149.0 (0) → 152.8 (0) | 0 → 0 | 8.2 (0) → 6.0 (0) | -2.0 → 0.4 | -1.9 → 0.3 | 28.2/0.0 → 0.0/0.0 | 41.5 → 64.7 | 0 → 0 | 10.2 → 10.6 |
| 37 | 149.1 (0) → 152.9 (0) | 0 → 0 | 8.2 (0) → 5.9 (0) | -2.0 → 0.4 | -2.0 → 0.3 | 28.2/0.0 → 0.0/0.0 | 41.5 → 64.7 | 0 → 0 | 10.2 → 10.6 |
| 38 | 149.1 (0) → 152.9 (0) | 0 → 0 | 8.2 (0) → 5.9 (0) | -2.0 → 0.4 | -2.0 → 0.4 | 28.2/0.0 → 0.0/0.0 | 41.5 → 64.7 | 0 → 0 | 10.2 → 10.6 |
| 39 | 149.0 (0) → 152.9 (0) | 0 → 0 | 8.2 (0) → 6.0 (0) | -1.9 → 0.4 | -1.6 → 0.4 | 28.2/0.0 → 0.0/0.0 | 41.5 → 64.7 | 0 → 0 | 10.2 → 10.7 |
| 40 | 148.9 (0) → 152.8 (0) | 0 → 0 | 8.1 (0) → 6.0 (0) | -1.9 → 0.4 | -1.6 → 0.4 | 28.1/0.0 → 0.0/0.0 | 41.5 → 64.7 | 0 → 0 | 10.2 → 10.7 |
| 41 | 148.8 (0) → 152.7 (0) | 0 → 0 | 8.0 (0) → 6.0 (0) | -2.0 → 0.4 | -1.7 → 0.4 | 28.1/0.0 → 0.0/0.0 | 41.5 → 64.7 | 0 → 0 | 10.2 → 10.7 |
| 42 | 148.7 (0) → 152.6 (0) | 0 → 0 | 7.9 (0) → 6.0 (0) | -2.0 → 0.4 | -1.7 → 0.4 | 28.1/0.0 → 0.0/0.0 | 41.5 → 64.7 | 0 → 0 | 10.2 → 10.7 |
| 43 | 148.6 (0) → 152.5 (0) | 0 → 0 | 7.8 (0) → 6.0 (0) | -2.0 → 0.4 | -1.8 → 0.4 | 28.1/0.0 → 0.0/0.0 | 41.6 → 64.7 | 0 → 0 | 10.2 → 10.7 |
| 44 | 148.5 (0) → 152.4 (0) | 0 → 0 | 7.7 (0) → 5.9 (0) | -2.0 → 0.4 | -1.9 → 0.4 | 28.1/0.0 → 0.0/0.0 | 41.6 → 64.7 | 0 → 0 | 10.2 → 10.7 |
| 45 | 148.4 (0) → 152.3 (0) | 0 → 0 | 7.6 (0) → 5.9 (0) | -2.0 → 0.4 | -1.9 → 0.4 | 28.1/0.0 → 0.0/0.0 | 41.6 → 64.8 | 0 → 0 | 10.2 → 10.7 |
| 46 | 148.3 (0) → 152.3 (0) | 0 → 0 | 7.5 (0) → 5.9 (0) | -2.0 → 0.4 | -2.0 → 0.4 | 28.0/0.0 → 0.0/0.0 | 41.7 → 64.8 | 0 → 0 | 10.2 → 10.7 |
| 47 | 148.2 (0) → 152.0 (0) | 0 → 0 | 7.4 (0) → 5.9 (0) | -2.0 → 0.4 | -1.8 → 0.5 | 28.0/0.0 → 0.0/0.0 | 41.7 → 64.8 | 0 → 0 | 10.2 → 10.7 |
| 48 | 148.2 (0) → 152.2 (0) | 0 → 0 | 7.3 (0) → 5.8 (0) | -2.0 → 0.4 | -1.8 → 0.5 | 28.0/0.0 → 0.0/0.0 | 41.7 → 64.8 | 0 → 0 | 10.2 → 10.7 |
| 49 | 148.2 (0) → 152.3 (0) | 0 → 0 | 7.1 (0) → 5.8 (0) | -2.0 → 0.4 | -1.9 → 0.4 | 28.0/0.0 → 0.0/0.0 | 41.8 → 64.8 | 0 → 0 | 10.2 → 10.7 |
| 50 | 148.1 (0) → 152.3 (0) | 0 → 0 | 7.0 (0) → 5.7 (0) | -2.0 → 0.4 | -1.9 → 0.5 | 28.0/0.0 → 0.0/0.0 | 41.8 → 64.9 | 0 → 0 | 10.2 → 10.7 |
| 51 | 148.1 (0) → 152.3 (0) | 0 → 0 | 6.8 (0) → 5.6 (0) | -2.0 → 0.4 | -1.9 → 0.5 | 28.0/0.0 → 0.0/0.0 | 41.9 → 64.9 | 0 → 0 | 10.2 → 10.7 |
| 52 | 148.1 (0) → 152.3 (0) | 0 → 0 | 6.6 (0) → 5.5 (0) | -2.0 → 0.4 | -2.0 → 0.5 | 28.0/0.0 → 0.0/0.0 | 42.0 → 65.0 | 0 → 0 | 10.2 → 10.7 |
| 53 | 148.1 (0) → 152.3 (0) | 0 → 0 | 6.5 (0) → 5.5 (0) | -2.0 → 0.4 | -2.0 → 0.5 | 28.0/0.0 → 0.0/0.0 | 42.0 → 65.2 | 0 → 0 | 10.2 → 10.7 |
| 54 | 148.0 (0) → 152.2 (0) | 0 → 0 | 6.3 (0) → 5.4 (0) | -2.0 → 0.4 | -2.0 → 0.5 | 28.0/0.0 → 0.0/0.0 | 42.1 → 65.3 | 0 → 0 | 10.1 → 10.6 |
| 55 | 148.0 (0) → 152.2 (0) | 0 → 0 | 6.1 (0) → 5.3 (0) | -2.0 → 0.4 | -1.8 → 0.5 | 28.0/0.0 → 0.0/0.0 | 42.2 → 65.4 | 0 → 0 | 10.1 → 10.6 |
| 56 | 148.0 (0) → 152.2 (0) | 0 → 0 | 6.0 (0) → 5.3 (0) | -2.0 → 0.4 | -1.9 → 0.6 | 28.1/0.0 → 0.0/0.0 | 42.3 → 65.5 | 0 → 0 | 10.1 → 10.6 |
| 57 | 148.0 (0) → 152.2 (0) | 0 → 0 | 5.9 (0) → 5.3 (0) | -1.9 → 0.4 | -2.0 → 0.6 | 28.1/0.0 → 0.0/0.0 | 42.4 → 65.6 | 0 → 0 | 10.1 → 10.6 |
| 58 | 148.0 (0) → 152.2 (0) | 0 → 0 | 5.8 (0) → 5.4 (0) | -1.9 → 0.4 | -1.8 → 0.6 | 28.1/0.0 → 0.0/0.0 | 42.6 → 65.7 | 0 → 0 | 10.1 → 10.6 |
| 59 | 147.9 (0) → 152.3 (0) | 0 → 0 | 5.8 (0) → 5.5 (0) | -2.0 → 0.4 | -1.9 → 0.6 | 28.1/0.0 → 0.0/0.0 | 42.7 → 65.9 | 0 → 0 | 10.1 → 10.6 |
| 60 | 148.0 (0) → 152.3 (0) | 0 → 0 | 5.7 (0) → 5.6 (0) | -2.0 → 0.4 | -1.7 → 0.6 | 28.1/0.0 → 0.0/0.0 | 42.9 → 66.0 | 0 → 0 | 10.1 → 10.6 |
| 61 | 148.2 (0) → 152.5 (0) | 0 → 0 | 5.6 (0) → 5.6 (0) | -2.0 → 0.4 | -1.7 → 0.6 | 28.1/0.0 → 0.0/0.0 | 43.0 → 66.2 | 0 → 0 | 10.0 → 10.5 |
| 62 | 149.7 (0) → 153.1 (0) | 0 → 0 | 4.8 (0) → 4.8 (0) | -1.8 → 0.4 | -1.8 → 0.6 | 28.1/0.0 → 0.0/0.0 | 43.1 → 66.3 | 0 → 0 | 9.6 → 10.0 |
| 63 | 150.7 (0) → 153.9 (0) | 0 → 0 | 4.4 (0) → 4.4 (0) | -2.0 → 0.4 | -1.9 → 0.6 | 28.2/0.0 → 0.0/0.0 | 43.2 → 66.3 | 0 → 0 | 9.4 → 9.7 |
| 64 | 151.0 (0) → 153.8 (0) | 0 → 0 | 4.3 (0) → 4.4 (0) | -2.0 → 0.4 | -1.9 → 0.6 | 28.2/0.0 → 0.0/0.0 | 43.2 → 66.4 | 0 → 0 | 9.3 → 9.6 |
| 65 | 151.0 (0) → 154.0 (0) | 0 → 0 | 4.5 (0) → 4.7 (0) | -2.0 → 0.4 | -1.9 → 0.7 | 28.2/0.0 → 0.0/0.0 | 43.2 → 66.3 | 0 → 0 | 9.2 → 9.6 |
| 66 | 150.8 (0) → 153.9 (0) | 0 → 0 | 4.8 (0) → 5.3 (0) | -2.0 → 0.4 | -1.9 → 0.6 | 28.2/0.0 → 0.0/0.0 | 43.1 → 66.2 | 0 → 0 | 9.3 → 9.6 |
| 67 | 150.4 (0) → 153.8 (0) | 0 → 0 | 5.3 (0) → 6.0 (0) | -2.0 → 0.4 | -1.9 → 0.6 | 28.1/0.0 → 0.0/0.0 | 43.0 → 66.0 | 0 → 0 | 9.4 → 9.7 |
| 68 | 149.9 (0) → 153.6 (0) | 0 → 0 | 5.7 (0) → 6.7 (0) | -2.0 → 0.4 | -1.9 → 0.6 | 28.1/0.0 → 0.0/0.0 | 42.9 → 65.9 | 0 → 0 | 9.5 → 9.8 |
| 69 | 149.4 (0) → 153.3 (0) | 0 → 0 | 6.0 (0) → 7.5 (0) | -2.0 → 0.4 | -1.8 → 0.6 | 28.1/0.0 → 0.0/0.0 | 42.8 → 65.8 | 0 → 0 | 9.6 → 10.0 |
| 70 | 149.2 (0) → 153.1 (0) | 0 → 0 | 5.8 (0) → 7.9 (0) | -2.0 → 0.4 | -1.8 → 0.6 | 28.1/0.0 → 0.0/0.0 | 42.7 → 65.6 | 0 → 0 | 9.6 → 10.0 |
| 71 | 149.3 (0) → 152.8 (0) | 0 → 0 | 4.7 (0) → 7.6 (0) | -1.8 → 0.5 | -1.8 → 0.6 | 28.1/0.0 → 0.0/0.0 | 42.6 → 65.6 | 0 → 0 | 9.5 → 9.9 |
| 72 | 149.7 (0) → 153.3 (0) | 0 → 0 | 3.7 (0) → 7.5 (0) | -1.9 → 0.5 | -1.8 → 0.6 | 28.1/0.0 → 0.0/0.0 | 42.6 → 65.5 | 0 → 0 | 9.4 → 9.8 |
| 73 | 150.2 (0) → 153.8 (0) | 0 → 0 | 2.8 (0) → 7.6 (0) | -1.9 → 0.4 | -1.8 → 0.6 | 28.2/0.0 → 0.0/0.0 | 42.6 → 65.5 | 0 → 0 | 9.3 → 9.6 |
| 74 | 150.4 (0) → 153.9 (0) | 0 → 0 | 2.0 (0) → 7.9 (0) | -1.9 → 0.5 | -1.9 → 0.6 | 28.2/0.0 → 0.0/0.0 | 42.6 → 65.6 | 0 → 0 | 9.2 → 9.6 |
| 75 | 150.5 (0) → 153.9 (0) | 0 → 0 | 1.1 (0) → 8.3 (0) | -2.0 → 0.5 | -1.9 → 0.6 | 28.2/0.0 → 0.0/0.0 | 42.7 → 65.6 | 0 → 0 | 9.2 → 9.5 |
| 76 | 150.4 (0) → 153.8 (0) | 0 → 0 | 0.3 (0) → 8.7 (0) | -2.0 → 0.5 | -2.0 → 0.6 | 28.2/0.0 → 0.0/0.0 | 42.8 → 65.7 | 0 → 0 | 9.2 → 9.5 |
| 77 | 150.3 (0) → 153.7 (0) | 0 → 0 | -0.6 (4) → 9.1 (0) | -2.0 → 0.5 | -2.0 → 0.6 | 28.2/0.0 → 0.0/0.0 | 42.8 → 65.7 | 0 → 0 | 9.2 → 9.5 |
| 78 | 150.1 (0) → 153.5 (0) | 0 → 0 | -1.6 (11) → 9.3 (0) | -2.0 → 0.5 | -1.4 → 0.6 | 28.2/0.0 → 0.0/0.0 | 42.8 → 65.7 | 0 → 0 | 9.2 → 9.5 |
| 79 | 149.9 (0) → 153.4 (0) | 0 → 0 | -2.7 (18) → 9.5 (0) | -2.0 → 0.5 | -1.5 → 0.6 | 28.2/0.0 → 0.0/0.0 | 42.9 → 65.8 | 0 → 0 | 9.3 → 9.6 |
| 80 | 149.7 (0) → 153.4 (0) | 0 → 0 | -3.6 (20) → 9.6 (0) | -2.0 → 0.5 | -1.6 → 0.6 | 28.2/0.0 → 0.0/0.0 | 43.0 → 65.8 | 0 → 0 | 9.3 → 9.6 |
| 81 | 149.4 (0) → 153.3 (0) | 0 → 0 | -4.4 (21) → 9.8 (0) | -2.0 → 0.5 | -1.7 → 0.3 | 28.2/0.0 → 0.0/0.0 | 43.1 → 65.7 | 0 → 0 | 9.4 → 9.7 |
| 82 | 149.2 (0) → 153.5 (0) | 0 → 0 | -5.1 (24) → 9.8 (0) | -2.0 → 0.5 | -1.9 → 0.3 | 28.2/0.0 → 0.0/0.0 | 43.3 → 65.8 | 0 → 0 | 9.5 → 9.8 |
| 83 | 148.9 (0) → 153.3 (0) | 0 → 0 | -5.5 (25) → 9.9 (0) | -1.9 → 0.5 | -1.5 → 0.6 | 28.1/0.0 → 0.0/0.0 | 43.4 → 66.2 | 0 → 0 | 9.5 → 9.9 |
| 84 | 148.5 (0) → 153.0 (0) | 0 → 0 | -5.6 (27) → 10.0 (0) | -1.9 → 0.5 | -1.6 → 0.6 | 28.1/0.0 → 0.0/0.0 | 43.5 → 66.3 | 0 → 0 | 9.6 → 10.0 |
| 85 | 148.2 (0) → 152.9 (0) | 0 → 0 | -5.2 (27) → 10.5 (0) | -1.9 → 0.5 | -1.7 → 0.4 | 28.1/0.0 → 0.0/0.0 | 43.5 → 66.1 | 0 → 0 | 9.6 → 10.0 |
| 86 | 147.9 (0) → 152.8 (0) | 0 → 0 | -4.2 (20) → 11.4 (0) | -1.9 → 0.4 | -1.7 → 0.4 | 28.1/0.0 → 0.0/0.0 | 43.6 → 66.2 | 0 → 0 | 9.7 → 10.1 |
| 87 | 147.6 (0) → 152.7 (0) | 0 → 0 | -2.5 (12) → 12.5 (0) | -1.9 → 0.4 | -1.8 → 0.4 | 28.1/0.0 → 0.0/0.0 | 43.8 → 66.4 | 0 → 0 | 9.7 → 10.2 |
| 88 | 147.4 (0) → 152.6 (0) | 0 → 0 | -1.4 (4) → 13.6 (0) | -1.9 → 0.4 | -1.9 → 0.5 | 28.1/0.0 → 0.0/0.0 | 43.9 → 66.5 | 0 → 0 | 9.8 → 10.2 |
| 89 | 147.2 (0) → 152.5 (0) | 0 → 0 | -0.8 (2) → 14.0 (0) | -1.9 → 0.4 | -2.0 → 0.5 | 28.1/0.0 → 0.0/0.0 | 44.0 → 66.6 | 0 → 0 | 9.8 → 10.3 |
| 90 | 147.1 (0) → 152.5 (0) | 0 → 0 | -1.1 (4) → 13.5 (0) | -2.0 → 0.4 | -2.0 → 0.5 | 28.1/0.0 → 0.0/0.0 | 44.0 → 66.7 | 0 → 0 | 9.8 → 10.3 |
| 91 | 147.1 (0) → 152.7 (0) | 0 → 0 | -2.6 (9) → 12.2 (0) | -2.0 → 0.4 | -1.9 → 0.5 | 28.1/0.0 → 0.0/0.0 | 44.1 → 66.7 | 0 → 0 | 9.9 → 10.3 |
| 92 | 147.1 (0) → 152.7 (0) | 1 → 0 | -4.9 (22) → 10.7 (0) | -2.0 → 0.4 | -1.9 → 0.5 | 28.1/0.0 → 0.0/0.0 | 44.1 → 66.7 | 0 → 0 | 9.8 → 10.3 |
| 93 | 147.1 (0) → 152.8 (0) | 1 → 0 | -6.3 (31) → 9.4 (0) | -2.0 → 0.4 | -1.9 → 0.5 | 28.1/0.0 → 0.0/0.0 | 44.1 → 66.7 | 0 → 0 | 9.8 → 10.3 |
| 94 | 147.2 (0) → 152.8 (0) | 1 → 0 | -8.1 (36) → 8.4 (0) | -2.0 → 0.4 | -1.9 → 0.5 | 28.1/0.0 → 0.0/0.0 | 44.1 → 66.7 | 0 → 0 | 9.8 → 10.3 |
| 95 | 147.3 (0) → 152.8 (0) | 3 → 0 | -9.6 (39) → 7.8 (0) | -2.0 → 0.4 | -1.9 → 0.5 | 28.1/0.0 → 0.0/0.0 | 44.0 → 66.5 | 0 → 0 | 9.8 → 10.2 |
| 96 | 147.3 (0) → 152.9 (0) | 3 → 0 | -10.6 (38) → 7.4 (0) | -1.9 → 0.4 | -1.9 → 0.5 | 28.1/0.0 → 0.0/0.0 | 43.9 → 66.4 | 0 → 0 | 9.7 → 10.2 |
| 97 | 147.3 (0) → 152.9 (0) | 3 → 0 | -11.4 (46) → 7.1 (0) | -2.0 → 0.4 | -1.5 → 0.4 | 28.1/0.0 → 0.0/0.0 | 43.9 → 66.4 | 0 → 0 | 9.7 → 10.2 |
| 98 | 147.3 (0) → 152.9 (0) | 3 → 0 | -12.2 (52) → 6.8 (0) | -2.0 → 0.4 | -1.6 → 0.4 | 28.1/0.0 → 0.0/0.0 | 43.9 → 66.4 | 0 → 0 | 9.7 → 10.1 |
| 99 | 147.2 (0) → 152.8 (0) | 3 → 0 | -13.0 (55) → 6.2 (0) | -2.0 → 0.4 | -1.6 → 0.5 | 28.1/0.0 → 0.0/0.0 | 44.0 → 66.4 | 0 → 0 | 9.7 → 10.1 |
| 100 | 147.0 (0) → 152.7 (0) | 3 → 0 | -13.4 (56) → 5.6 (0) | -2.0 → 0.4 | -1.6 → 0.4 | 28.0/0.0 → 0.0/0.0 | 43.9 → 66.3 | 0 → 0 | 9.7 → 10.1 |
| 101 | 146.8 (0) → 152.6 (0) | 2 → 0 | -13.4 (56) → 5.4 (0) | -2.0 → 0.4 | -1.5 → 0.3 | 28.0/0.0 → 0.0/0.0 | 43.7 → 66.0 | 0 → 0 | 9.7 → 10.2 |
| 102 | 146.5 (0) → 152.5 (0) | 2 → 0 | -12.8 (54) → 5.6 (0) | -2.0 → 0.4 | -1.5 → 0.6 | 28.0/0.0 → 0.0/0.0 | 43.6 → 66.1 | 0 → 0 | 9.8 → 10.2 |
| 103 | 146.2 (0) → 152.4 (0) | 1 → 0 | -11.8 (50) → 6.0 (0) | -2.0 → 0.4 | -1.5 → 0.6 | 28.0/0.0 → 0.0/0.0 | 43.6 → 66.1 | 0 → 0 | 9.8 → 10.3 |
| 104 | 145.7 (0) → 152.1 (0) | 0 → 0 | -10.5 (47) → 6.6 (0) | -2.0 → 0.4 | -1.6 → 0.6 | 28.0/0.0 → 0.0/0.0 | 43.7 → 66.2 | 0 → 0 | 9.9 → 10.4 |
| 105 | 145.3 (0) → 151.8 (0) | 0 → 0 | -9.4 (45) → 7.3 (0) | -2.0 → 0.5 | -1.7 → 0.6 | 27.9/0.0 → 0.0/0.0 | 43.8 → 66.3 | 0 → 0 | 10.0 → 10.5 |
| 106 | 144.9 (0) → 151.4 (0) | 0 → 0 | -9.1 (39) → 7.5 (0) | -2.0 → 0.5 | -1.7 → 0.4 | 27.9/0.0 → 0.0/0.0 | 43.8 → 66.1 | 0 → 0 | 10.0 → 10.6 |
| 107 | 144.6 (0) → 151.1 (0) | 0 → 0 | -9.7 (45) → 7.0 (0) | -2.0 → 0.5 | -1.8 → 0.4 | 27.9/0.0 → 0.0/0.0 | 43.9 → 66.2 | 0 → 0 | 10.1 → 10.7 |
| 108 | 144.3 (0) → 150.6 (0) | 0 → 0 | -10.9 (48) → 6.0 (0) | -2.0 → 0.5 | -1.9 → 0.5 | 27.8/0.0 → 0.0/0.0 | 44.0 → 66.3 | 0 → 0 | 10.1 → 10.7 |
| 109 | 144.1 (0) → 150.4 (0) | 0 → 0 | -12.2 (54) → 5.0 (0) | -2.0 → 0.5 | -1.8 → 0.5 | 27.8/0.0 → 0.0/0.0 | 44.2 → 66.5 | 0 → 0 | 10.2 → 10.8 |
| 110 | 143.9 (0) → 150.0 (0) | 0 → 0 | -13.1 (56) → 4.4 (0) | -2.0 → 0.5 | -1.9 → 0.6 | 27.8/0.0 → 0.0/0.0 | 44.4 → 66.7 | 0 → 0 | 10.3 → 10.9 |
| 111 | 143.9 (0) → 149.9 (0) | 0 → 0 | -13.6 (56) → 4.1 (0) | -2.0 → 0.4 | -1.9 → 0.6 | 27.7/0.0 → 0.0/0.0 | 44.5 → 66.8 | 0 → 0 | 10.3 → 11.0 |
| 112 | 144.0 (0) → 150.0 (0) | 0 → 0 | -13.8 (58) → 4.2 (0) | -1.9 → 0.4 | -1.5 → 0.4 | 27.7/0.0 → 0.0/0.0 | 44.6 → 66.8 | 0 → 0 | 10.3 → 11.0 |
| 113 | 144.2 (0) → 150.2 (0) | 0 → 0 | -13.8 (59) → 4.4 (0) | -2.0 → 0.4 | -1.7 → 0.5 | 27.7/0.0 → 0.0/0.0 | 44.9 → 67.1 | 0 → 0 | 10.2 → 10.9 |
| 114 | 144.4 (0) → 150.6 (0) | 0 → 0 | -13.5 (56) → 4.7 (0) | -2.0 → 0.4 | -1.8 → 0.3 | 27.7/0.0 → 0.0/0.0 | 45.0 → 67.0 | 0 → 0 | 10.2 → 10.8 |
| 115 | 144.6 (0) → 150.9 (0) | 0 → 0 | -13.2 (57) → 5.0 (0) | -1.9 → 0.4 | -1.8 → 0.6 | 27.8/0.0 → 0.0/0.0 | 45.2 → 67.4 | 0 → 0 | 10.1 → 10.7 |
| 116 | 144.9 (0) → 151.3 (0) | 0 → 0 | -12.8 (59) → 5.4 (0) | -2.0 → 0.4 | -1.9 → 0.3 | 27.8/0.0 → 0.0/0.0 | 45.2 → 67.2 | 0 → 0 | 10.0 → 10.6 |
| 117 | 145.2 (0) → 151.8 (0) | 0 → 0 | -11.9 (52) → 5.6 (0) | -1.9 → 0.4 | -1.9 → 0.3 | 27.8/0.0 → 0.0/0.0 | 45.3 → 67.3 | 0 → 0 | 9.9 → 10.5 |
| 118 | 145.5 (0) → 152.2 (0) | 0 → 0 | -10.8 (46) → 5.9 (0) | -2.0 → 0.4 | -1.9 → 0.4 | 27.9/0.0 → 0.0/0.0 | 45.3 → 67.3 | 0 → 0 | 9.9 → 10.4 |
| 119 | 145.7 (0) → 152.4 (0) | 0 → 0 | -9.6 (39) → 6.2 (0) | -2.0 → 0.4 | -1.9 → 0.4 | 27.9/0.0 → 0.0/0.0 | 45.3 → 67.3 | 0 → 0 | 9.8 → 10.4 |
| 120 | 145.8 (0) → 152.6 (0) | 0 → 0 | -8.7 (36) → 6.4 (0) | -2.0 → 0.4 | -1.9 → 0.3 | 27.9/0.0 → 0.0/0.0 | 45.2 → 67.2 | 0 → 0 | 9.8 → 10.3 |
| 121 | 146.1 (0) → 153.1 (0) | 0 → 0 | -8.0 (36) → 6.4 (0) | -1.9 → 0.4 | -1.9 → 0.3 | 27.9/0.0 → 0.0/0.0 | 45.2 → 67.2 | 0 → 0 | 9.8 → 10.3 |
| 122 | 146.4 (0) → 153.5 (0) | 0 → 0 | -7.5 (35) → 6.2 (0) | -1.9 → 0.4 | -1.9 → 0.6 | 27.9/0.0 → 0.0/0.0 | 45.2 → 67.4 | 0 → 0 | 9.8 → 10.3 |
| 123 | 146.7 (0) → 153.9 (0) | 0 → 0 | -7.1 (31) → 6.1 (0) | -1.9 → 0.4 | -1.9 → 0.3 | 27.9/0.0 → 0.0/0.0 | 45.2 → 67.2 | 0 → 0 | 9.8 → 10.3 |
| 124 | 146.8 (0) → 154.0 (0) | 0 → 0 | -6.7 (27) → 6.0 (0) | -1.9 → 0.4 | -1.9 → 0.6 | 27.9/0.0 → 0.0/0.0 | 45.2 → 67.4 | 0 → 0 | 9.8 → 10.3 |
| 125 | 146.8 (0) → 154.0 (0) | 0 → 0 | -6.4 (26) → 5.9 (0) | -1.9 → 0.4 | -1.9 → 0.6 | 27.9/0.0 → 0.0/0.0 | 45.2 → 67.4 | 0 → 0 | 9.8 → 10.2 |
| 126 | 146.4 (0) → 153.8 (0) | 0 → 0 | -5.9 (28) → 6.0 (0) | -1.9 → 0.4 | -2.0 → 0.6 | 27.9/0.0 → 0.0/0.0 | 45.4 → 67.5 | 0 → 0 | 9.7 → 10.2 |
| 127 | 146.1 (0) → 153.4 (0) | 0 → 0 | -5.4 (25) → 6.2 (0) | -1.9 → 0.4 | -2.0 → 0.6 | 27.9/0.0 → 0.0/0.0 | 45.4 → 67.5 | 0 → 0 | 9.7 → 10.1 |
| 128 | 145.9 (0) → 153.2 (0) | 0 → 0 | -4.9 (22) → 6.3 (0) | -2.0 → 0.4 | -2.0 → 0.5 | 27.9/0.0 → 0.0/0.0 | 45.4 → 67.4 | 0 → 0 | 9.6 → 10.1 |
| 129 | 145.8 (0) → 153.2 (0) | 0 → 0 | -4.6 (22) → 6.3 (0) | -2.0 → 0.4 | -1.9 → 0.5 | 27.9/0.0 → 0.0/0.0 | 45.3 → 67.3 | 0 → 0 | 9.6 → 10.0 |
| 130 | 145.9 (0) → 153.3 (0) | 0 → 0 | -4.4 (22) → 6.2 (0) | -2.0 → 0.4 | -1.8 → 0.4 | 27.9/0.0 → 0.0/0.0 | 45.0 → 67.0 | 0 → 0 | 9.5 → 9.9 |
| 131 | 146.1 (0) → 153.4 (0) | 0 → 0 | -4.2 (22) → 6.1 (0) | -1.9 → 0.4 | -1.6 → 0.6 | 28.0/0.0 → 0.0/0.0 | 44.8 → 66.9 | 0 → 0 | 9.5 → 9.9 |
| 132 | 146.6 (0) → 153.6 (0) | 0 → 0 | -4.1 (22) → 5.8 (0) | -1.9 → 0.4 | -2.0 → 0.5 | 28.0/0.0 → 0.0/0.0 | 44.5 → 66.5 | 0 → 0 | 9.5 → 9.8 |
| 133 | 147.3 (0) → 153.9 (0) | 0 → 0 | -3.9 (22) → 5.6 (0) | -1.9 → 0.4 | -1.9 → 0.4 | 28.0/0.0 → 0.0/0.0 | 44.3 → 66.1 | 0 → 0 | 9.5 → 9.8 |
| 134 | 148.0 (0) → 154.6 (0) | 0 → 0 | -3.6 (19) → 5.6 (0) | -2.0 → 0.4 | -2.0 → 0.6 | 28.0/0.0 → 0.0/0.0 | 44.1 → 65.9 | 0 → 0 | 9.5 → 9.8 |
| 135 | 148.5 (0) → 155.0 (0) | 0 → 0 | -3.0 (17) → 5.0 (0) | -1.9 → 0.4 | -1.8 → 0.6 | 28.1/0.0 → 0.0/0.0 | 44.0 → 65.9 | 0 → 0 | 9.5 → 9.9 |
| 136 | 148.8 (0) → 155.1 (0) | 0 → 0 | -2.4 (13) → 4.4 (0) | -1.9 → 0.4 | -1.7 → 0.6 | 28.1/0.0 → 0.0/0.0 | 43.9 → 65.9 | 0 → 0 | 9.5 → 9.9 |
| 137 | 148.6 (0) → 155.0 (0) | 0 → 0 | -1.9 (10) → 4.1 (0) | -2.0 → 0.4 | -1.6 → 0.6 | 28.1/0.0 → 0.0/0.0 | 44.0 → 66.0 | 0 → 0 | 9.5 → 9.8 |
| 138 | 148.2 (0) → 154.8 (0) | 0 → 0 | -1.4 (8) → 3.9 (0) | -1.9 → 0.4 | -1.6 → 0.6 | 28.1/0.0 → 0.0/0.0 | 44.0 → 66.1 | 0 → 0 | 9.5 → 9.8 |
| 139 | 147.7 (0) → 154.6 (0) | 0 → 0 | -1.1 (6) → 3.9 (0) | -1.8 → 0.4 | -1.9 → 0.6 | 28.1/0.0 → 0.0/0.0 | 44.1 → 66.2 | 0 → 0 | 9.5 → 9.8 |
| 140 | 147.2 (0) → 154.6 (0) | 0 → 0 | -0.9 (6) → 3.9 (0) | -2.0 → 0.4 | -2.0 → 0.6 | 28.1/0.0 → 0.0/0.0 | 44.2 → 66.3 | 0 → 0 | 9.4 → 9.7 |
| 141 | 146.6 (0) → 153.9 (0) | 0 → 0 | -0.8 (6) → 4.2 (0) | -2.0 → 0.4 | -1.8 → 0.6 | 28.1/0.0 → 0.0/0.0 | 44.1 → 66.2 | 0 → 0 | 9.4 → 9.6 |
| 142 | 145.9 (0) → 153.1 (0) | 0 → 0 | -0.7 (2) → 4.5 (0) | -2.0 → 0.4 | -1.8 → 0.6 | 28.1/0.0 → 0.0/0.0 | 43.9 → 66.1 | 0 → 0 | 9.3 → 9.6 |
| 143 | 145.3 (0) → 152.3 (0) | 0 → 0 | -0.5 (2) → 5.0 (0) | -2.0 → 0.4 | -1.7 → 0.6 | 28.2/0.0 → 0.0/0.0 | 43.8 → 66.1 | 0 → 0 | 9.3 → 9.6 |
| 144 | 144.9 (0) → 151.8 (0) | 0 → 0 | -0.4 (2) → 5.5 (0) | -2.0 → 0.4 | -1.7 → 0.6 | 28.2/0.0 → 0.0/0.0 | 43.8 → 66.0 | 0 → 0 | 9.3 → 9.6 |
| 145 | 144.7 (0) → 151.6 (0) | 0 → 0 | 0.1 (0) → 6.0 (0) | -1.9 → 0.4 | -1.9 → 0.6 | 28.2/0.0 → 0.0/0.0 | 43.6 → 66.1 | 0 → 0 | 9.3 → 9.6 |
| 146 | 144.6 (0) → 151.6 (0) | 0 → 0 | 0.2 (0) → 6.1 (0) | -2.0 → 0.4 | -1.6 → 0.6 | 28.2/0.0 → 0.0/0.0 | 43.4 → 66.0 | 0 → 0 | 9.3 → 9.6 |
| 147 | 144.7 (0) → 151.7 (0) | 0 → 0 | 0.5 (0) → 6.2 (0) | -2.0 → 0.4 | -1.3 → 0.6 | 28.2/0.0 → 0.0/0.0 | 43.2 → 65.9 | 0 → 0 | 9.3 → 9.6 |
| 148 | 145.0 (0) → 151.9 (0) | 0 → 0 | 0.8 (0) → 6.4 (0) | -1.9 → 0.4 | -1.9 → 0.6 | 28.2/0.0 → 0.0/0.0 | 43.1 → 65.8 | 0 → 0 | 9.3 → 9.6 |
| 149 | 145.2 (0) → 152.1 (0) | 0 → 0 | 0.7 (0) → 6.4 (0) | -2.0 → 0.4 | -1.9 → 0.6 | 28.2/0.0 → 0.0/0.0 | 43.0 → 65.7 | 0 → 0 | 9.3 → 9.6 |
| 150 | 145.4 (0) → 152.4 (0) | 0 → 0 | 0.6 (0) → 6.4 (0) | -2.0 → 0.4 | -1.7 → 0.6 | 28.2/0.0 → 0.0/0.0 | 42.9 → 65.6 | 0 → 0 | 9.3 → 9.6 |
| 151 | 145.6 (0) → 152.5 (0) | 0 → 0 | 0.3 (0) → 6.4 (0) | -1.9 → 0.4 | -1.7 → 0.6 | 28.2/0.0 → 0.0/0.0 | 42.8 → 65.6 | 0 → 0 | 9.3 → 9.5 |
| 152 | 145.7 (0) → 152.6 (0) | 0 → 0 | 0.1 (0) → 6.2 (0) | -2.0 → 0.4 | -1.9 → 0.6 | 28.2/0.0 → 0.0/0.0 | 42.8 → 65.5 | 0 → 0 | 9.3 → 9.5 |
| 153 | 145.6 (0) → 152.4 (0) | 0 → 0 | 0.2 (0) → 6.0 (0) | -1.9 → 0.5 | -1.9 → 0.6 | 28.2/0.0 → 0.0/0.0 | 42.7 → 65.4 | 0 → 0 | 9.3 → 9.5 |
| 154 | 145.4 (0) → 152.2 (0) | 0 → 0 | 0.0 (0) → 5.7 (0) | -2.0 → 0.5 | -2.0 → 0.6 | 28.2/0.0 → 0.0/0.0 | 42.6 → 65.3 | 0 → 0 | 9.3 → 9.5 |
| 155 | 145.2 (0) → 151.9 (0) | 0 → 0 | -0.7 (4) → 5.4 (0) | -2.0 → 0.5 | -1.9 → 0.6 | 28.2/0.0 → 0.0/0.0 | 42.4 → 65.2 | 0 → 0 | 9.3 → 9.5 |
| 156 | 145.0 (0) → 151.6 (0) | 0 → 0 | -1.2 (6) → 5.2 (0) | -2.0 → 0.5 | -1.9 → 0.6 | 28.2/0.0 → 0.0/0.0 | 42.4 → 65.2 | 0 → 0 | 9.3 → 9.5 |
| 157 | 144.7 (0) → 151.1 (0) | 0 → 0 | -1.5 (8) → 5.0 (0) | -2.0 → 0.5 | -1.9 → 0.6 | 28.2/0.0 → 0.0/0.0 | 42.4 → 65.2 | 0 → 0 | 9.3 → 9.5 |
| 158 | 144.3 (0) → 150.6 (0) | 0 → 0 | -2.2 (12) → 5.0 (0) | -2.0 → 0.5 | -1.9 → 0.6 | 28.2/0.0 → 0.0/0.0 | 42.4 → 65.1 | 0 → 0 | 9.3 → 9.5 |
| 159 | 143.8 (0) → 150.0 (0) | 0 → 0 | -3.0 (14) → 5.0 (0) | -1.9 → 0.5 | -1.9 → 0.6 | 28.2/0.0 → 0.0/0.0 | 42.3 → 65.1 | 0 → 0 | 9.2 → 9.5 |
| 160 | 143.2 (0) → 149.3 (0) | 0 → 0 | -3.7 (15) → 5.1 (0) | -1.9 → 0.5 | -1.9 → 0.6 | 28.2/0.0 → 0.0/0.0 | 42.3 → 65.1 | 0 → 0 | 9.2 → 9.5 |
| 161 | 142.6 (0) → 148.7 (0) | 0 → 0 | -4.4 (16) → 5.2 (0) | -1.9 → 0.5 | -1.9 → 0.6 | 28.1/0.0 → 0.0/0.0 | 42.3 → 65.1 | 0 → 0 | 9.1 → 9.4 |
| 162 | 142.1 (0) → 148.2 (0) | 0 → 0 | -5.0 (19) → 5.4 (0) | -1.9 → 0.6 | -1.9 → 0.6 | 28.1/0.0 → 0.0/0.0 | 42.3 → 65.2 | 0 → 0 | 9.1 → 9.3 |
| 163 | 141.7 (0) → 147.7 (0) | 0 → 0 | -3.4 (20) → 5.5 (0) | -2.0 → 0.6 | -1.9 → 0.6 | 28.1/0.0 → 0.0/0.0 | 42.4 → 65.3 | 0 → 0 | 9.0 → 9.2 |
| 164 | 141.4 (0) → 147.4 (0) | 0 → 0 | -3.8 (24) → 5.5 (0) | -2.0 → 0.6 | -1.9 → 0.6 | 28.1/0.0 → 0.0/0.0 | 42.4 → 65.3 | 0 → 0 | 8.9 → 9.2 |
| 165 | 141.0 (0) → 147.0 (0) | 0 → 0 | -3.8 (27) → 5.4 (0) | -1.8 → 0.6 | -1.9 → 0.6 | 28.1/0.0 → 0.0/0.0 | 42.4 → 65.4 | 0 → 0 | 8.9 → 9.1 |
| 166 | 140.8 (0) → 146.7 (0) | 0 → 0 | -4.1 (29) → 5.1 (0) | -1.8 → 0.6 | -1.9 → 0.7 | 28.1/0.0 → 0.0/0.0 | 42.4 → 65.4 | 0 → 0 | 8.8 → 9.1 |
| 167 | 140.5 (0) → 146.4 (0) | 1 → 0 | -4.6 (28) → 4.9 (0) | -1.8 → 0.6 | -1.9 → 0.7 | 28.1/0.0 → 0.0/0.0 | 42.4 → 65.4 | 0 → 0 | 8.8 → 9.1 |
| 168 | 140.2 (0) → 146.0 (0) | 1 → 0 | -5.1 (31) → 4.9 (0) | -1.9 → 0.6 | -1.9 → 0.7 | 28.1/0.0 → 0.0/0.0 | 42.4 → 65.5 | 0 → 0 | 8.8 → 9.1 |
| 169 | 139.9 (0) → 145.7 (0) | 1 → 0 | -4.3 (29) → 5.3 (0) | -1.9 → 0.6 | -2.0 → 0.7 | 28.1/0.0 → 0.0/0.0 | 42.5 → 65.5 | 0 → 0 | 8.8 → 9.1 |
| 170 | 139.6 (0) → 145.2 (0) | 1 → 0 | -4.8 (26) → 5.6 (0) | -1.9 → 0.6 | -1.9 → 0.3 | 28.1/0.0 → 0.0/0.0 | 42.6 → 65.3 | 0 → 0 | 8.8 → 9.0 |
| 171 | 139.3 (0) → 144.7 (0) | 0 → 0 | -5.3 (27) → 5.4 (0) | -1.9 → 0.6 | -2.0 → 0.4 | 28.1/0.0 → 0.0/0.0 | 42.6 → 65.3 | 0 → 0 | 8.8 → 9.0 |
| 172 | 138.8 (0) → 144.2 (0) | 0 → 0 | -5.6 (19) → 5.3 (0) | -1.9 → 0.6 | -2.0 → 0.5 | 28.1/0.0 → 0.0/0.0 | 42.6 → 65.4 | 0 → 0 | 8.8 → 9.0 |
| 173 | 138.4 (0) → 143.6 (0) | 0 → 0 | -5.7 (16) → 5.2 (0) | -1.9 → 0.6 | -2.0 → 0.5 | 28.1/0.0 → 0.0/0.0 | 42.6 → 65.5 | 0 → 0 | 8.8 → 9.0 |
| 174 | 138.0 (0) → 143.1 (0) | 0 → 0 | -5.6 (18) → 5.3 (0) | -1.9 → 0.6 | -2.0 → 0.3 | 28.1/0.0 → 0.0/0.0 | 42.6 → 65.3 | 0 → 0 | 8.8 → 9.0 |
| 175 | 137.6 (0) → 142.6 (0) | 0 → 0 | -5.3 (33) → 5.5 (0) | -1.9 → 0.6 | -2.0 → 0.4 | 28.1/0.0 → 0.0/0.0 | 42.6 → 65.3 | 0 → 0 | 8.8 → 9.1 |
| 176 | 137.3 (0) → 142.2 (0) | 2 → 0 | -5.7 (42) → 5.7 (0) | -1.8 → 0.6 | -2.0 → 0.6 | 28.1/0.0 → 0.0/0.0 | 42.6 → 65.6 | 0 → 0 | 8.8 → 9.1 |
| 177 | 137.1 (0) → 142.0 (0) | 2 → 0 | -8.4 (63) → 5.8 (0) | -1.8 → 0.6 | -1.9 → 0.3 | 28.1/0.0 → 0.0/0.0 | 42.6 → 65.4 | 0 → 0 | 8.8 → 9.1 |
| 178 | 137.0 (0) → 141.8 (0) | 2 → 0 | -9.7 (66) → 5.8 (0) | -2.0 → 0.6 | -2.0 → 0.4 | 28.1/0.0 → 0.0/0.0 | 42.6 → 65.4 | 0 → 0 | 8.9 → 9.1 |
| 179 | 136.8 (0) → 141.6 (0) | 2 → 0 | -8.9 (61) → 5.8 (0) | -2.0 → 0.6 | -1.9 → 0.3 | 28.2/0.0 → 0.0/0.0 | 42.5 → 65.4 | 0 → 0 | 8.9 → 9.2 |
| 180 | 136.9 (0) → 141.7 (0) | 2 → 0 | -5.8 (45) → 5.7 (0) | -1.9 → 0.6 | -1.8 → 0.3 | 28.2/0.0 → 0.0/0.0 | 42.4 → 65.3 | 0 → 0 | 8.9 → 9.2 |
| 181 | 137.0 (0) → 141.8 (0) | 1 → 0 | -5.2 (27) → 5.6 (0) | -1.9 → 0.6 | -2.0 → 0.3 | 28.2/0.0 → 0.0/0.0 | 42.4 → 65.2 | 0 → 0 | 8.9 → 9.2 |
| 182 | 137.2 (0) → 142.0 (0) | 0 → 0 | -5.0 (21) → 5.4 (0) | -1.9 → 0.6 | -1.9 → 0.7 | 28.2/0.0 → 0.0/0.0 | 42.3 → 65.6 | 0 → 0 | 9.0 → 9.2 |
| 183 | 137.3 (0) → 142.2 (0) | 0 → 0 | -4.8 (18) → 5.4 (0) | -1.9 → 0.6 | -2.0 → 0.6 | 28.2/0.0 → 0.0/0.0 | 42.3 → 65.6 | 0 → 0 | 9.0 → 9.3 |
| 184 | 137.5 (0) → 142.4 (0) | 0 → 0 | -4.4 (15) → 5.4 (0) | -2.0 → 0.6 | -1.9 → 0.6 | 28.2/0.0 → 0.0/0.0 | 42.2 → 65.5 | 0 → 0 | 9.0 → 9.3 |
| 185 | 137.7 (0) → 142.6 (0) | 0 → 0 | -3.9 (13) → 5.5 (0) | -2.0 → 0.6 | -1.9 → 0.6 | 28.2/0.0 → 0.0/0.0 | 42.2 → 65.5 | 0 → 0 | 9.0 → 9.3 |
| 186 | 137.8 (0) → 142.7 (0) | 0 → 0 | -5.0 (11) → 5.6 (0) | -1.9 → 0.6 | -2.0 → 0.6 | 28.2/0.0 → 0.0/0.0 | 42.1 → 65.5 | 0 → 0 | 9.1 → 9.4 |
| 187 | 137.9 (0) → 142.8 (0) | 0 → 0 | -4.5 (12) → 5.7 (0) | -2.0 → 0.6 | -1.9 → 0.6 | 28.2/0.0 → 0.0/0.0 | 42.1 → 65.4 | 0 → 0 | 9.1 → 9.4 |
| 188 | 138.2 (0) → 143.1 (0) | 0 → 0 | -4.1 (14) → 5.7 (0) | -2.0 → 0.6 | -1.9 → 0.6 | 28.2/0.0 → 0.0/0.0 | 42.0 → 65.3 | 0 → 0 | 9.2 → 9.5 |
| 189 | 137.9 (0) → 142.8 (0) | 0 → 0 | -4.1 (14) → 5.8 (0) | -2.0 → 0.6 | -1.9 → 0.6 | 28.2/0.0 → 0.0/0.0 | 42.0 → 65.3 | 0 → 0 | 9.2 → 9.5 |
| 190 | 138.0 (0) → 142.8 (0) | 0 → 0 | -3.6 (14) → 5.8 (0) | -1.9 → 0.6 | -2.0 → 0.6 | 28.2/0.0 → 0.0/0.0 | 42.0 → 65.3 | 0 → 0 | 9.2 → 9.5 |
| 191 | 138.0 (0) → 142.9 (0) | 0 → 0 | -3.1 (11) → 5.8 (0) | -1.9 → 0.5 | -2.0 → 0.6 | 28.2/0.0 → 0.0/0.0 | 42.0 → 65.3 | 0 → 0 | 9.2 → 9.5 |
| 192 | 138.1 (0) → 143.0 (0) | 0 → 0 | -2.6 (7) → 5.8 (0) | -1.8 → 0.5 | -1.9 → 0.6 | 28.2/0.0 → 0.0/0.0 | 41.9 → 65.3 | 0 → 0 | 9.2 → 9.5 |
| 193 | 138.2 (0) → 143.1 (0) | 0 → 0 | -2.1 (6) → 5.8 (0) | -2.0 → 0.5 | -1.9 → 0.6 | 28.2/0.0 → 0.0/0.0 | 41.9 → 65.3 | 0 → 0 | 9.2 → 9.5 |
| 194 | 138.3 (0) → 143.2 (0) | 0 → 0 | -1.5 (4) → 5.8 (0) | -2.0 → 0.5 | -1.8 → 0.6 | 28.2/0.0 → 0.0/0.0 | 41.8 → 65.2 | 0 → 0 | 9.2 → 9.5 |
| 195 | 138.5 (0) → 143.4 (0) | 0 → 0 | -0.9 (2) → 5.9 (0) | -1.9 → 0.5 | -1.8 → 0.6 | 28.2/0.0 → 0.0/0.0 | 41.8 → 65.2 | 0 → 0 | 9.3 → 9.6 |
| 196 | 138.7 (0) → 143.6 (0) | 0 → 0 | 0.0 (0) → 5.8 (0) | -2.0 → 0.5 | -1.7 → 0.6 | 28.2/0.0 → 0.0/0.0 | 41.7 → 65.1 | 0 → 0 | 9.3 → 9.6 |
| 197 | 138.8 (0) → 143.7 (0) | 0 → 0 | 0.2 (0) → 5.8 (0) | -2.0 → 0.5 | -2.0 → 0.6 | 28.2/0.0 → 0.0/0.0 | 41.7 → 65.1 | 0 → 0 | 9.3 → 9.6 |
| 198 | 138.9 (0) → 143.8 (0) | 0 → 0 | -2.4 (1) → 5.7 (0) | -1.9 → 0.5 | -1.9 → 0.6 | 28.3/0.0 → 0.0/0.0 | 41.7 → 65.0 | 0 → 0 | 9.4 → 9.6 |
| 199 | 139.0 (0) → 143.8 (0) | 0 → 0 | -2.5 (1) → 5.5 (0) | -2.0 → 0.5 | -1.8 → 0.6 | 28.3/0.0 → 0.0/0.0 | 41.6 → 64.9 | 0 → 0 | 9.4 → 9.7 |
| 200 | 139.1 (0) → 144.0 (0) | 0 → 0 | -2.5 (1) → 5.3 (0) | -1.9 → 0.5 | -2.0 → 0.6 | 28.3/0.0 → 0.0/0.0 | 41.6 → 64.9 | 0 → 0 | 9.4 → 9.7 |
| 201 | 139.2 (0) → 144.1 (0) | 0 → 0 | -2.6 (1) → 5.3 (0) | -1.9 → 0.5 | -1.9 → 0.6 | 28.3/0.0 → 0.0/0.0 | 41.6 → 64.9 | 0 → 0 | 9.5 → 9.7 |
| 202 | 139.4 (0) → 144.3 (0) | 0 → 0 | -2.6 (1) → 5.3 (0) | -1.8 → 0.5 | -1.9 → 0.5 | 28.3/0.0 → 0.0/0.0 | 41.5 → 64.9 | 0 → 0 | 9.5 → 9.8 |
| 203 | 139.5 (0) → 144.4 (0) | 0 → 0 | -2.6 (1) → 5.4 (0) | -1.7 → 0.5 | -1.8 → 0.5 | 28.3/0.0 → 0.0/0.0 | 41.5 → 64.9 | 0 → 0 | 9.5 → 9.8 |
| 204 | 139.7 (0) → 144.6 (0) | 0 → 0 | -2.5 (1) → 5.7 (0) | -2.0 → 0.4 | -1.8 → 0.5 | 28.3/0.0 → 0.0/0.0 | 41.4 → 64.8 | 0 → 0 | 9.6 → 9.8 |
| 205 | 139.9 (0) → 144.9 (0) | 0 → 0 | -2.3 (1) → 5.9 (0) | -2.0 → 0.4 | -1.7 → 0.5 | 28.3/0.0 → 0.0/0.0 | 41.4 → 64.8 | 0 → 0 | 9.6 → 9.8 |
| 206 | 140.0 (0) → 145.0 (0) | 0 → 0 | -2.1 (1) → 6.0 (0) | -2.0 → 0.4 | -1.7 → 0.5 | 28.3/0.0 → 0.0/0.0 | 41.4 → 64.8 | 0 → 0 | 9.6 → 9.8 |
| 207 | 140.2 (0) → 145.2 (0) | 0 → 0 | -1.9 (1) → 5.9 (0) | -2.0 → 0.4 | -1.8 → 0.5 | 28.3/0.0 → 0.0/0.0 | 41.5 → 64.9 | 0 → 0 | 9.6 → 9.8 |
| 208 | 140.2 (0) → 145.3 (0) | 0 → 0 | -1.7 (1) → 5.8 (0) | -2.0 → 0.4 | -1.8 → 0.5 | 28.3/0.0 → 0.0/0.0 | 41.5 → 65.0 | 0 → 0 | 9.6 → 9.8 |
| 209 | 140.4 (0) → 145.5 (0) | 0 → 0 | -1.6 (1) → 5.7 (0) | -2.0 → 0.4 | -1.8 → 0.5 | 28.3/0.0 → 0.0/0.0 | 41.5 → 64.9 | 0 → 0 | 9.6 → 9.8 |
| 210 | 140.5 (0) → 145.6 (0) | 0 → 0 | -1.4 (1) → 5.6 (0) | -1.9 → 0.4 | -1.8 → 0.5 | 28.3/0.0 → 0.0/0.0 | 41.4 → 64.8 | 0 → 0 | 9.6 → 9.8 |
| 211 | 140.6 (0) → 145.8 (0) | 0 → 0 | -1.2 (1) → 5.6 (0) | -1.9 → 0.4 | -1.8 → 0.6 | 28.3/0.0 → 0.0/0.0 | 41.4 → 64.7 | 0 → 0 | 9.6 → 9.8 |
| 212 | 140.8 (0) → 145.9 (0) | 0 → 0 | -1.0 (1) → 5.5 (0) | -1.9 → 0.4 | -1.8 → 0.6 | 28.3/0.0 → 0.0/0.0 | 41.4 → 64.7 | 0 → 0 | 9.6 → 9.8 |
| 213 | 140.9 (0) → 146.2 (0) | 0 → 0 | -0.8 (1) → 5.5 (0) | -1.9 → 0.4 | -1.8 → 0.5 | 28.3/0.0 → 0.0/0.0 | 41.4 → 64.7 | 0 → 0 | 9.6 → 9.8 |
| 214 | 141.1 (0) → 146.3 (0) | 0 → 0 | -1.6 (8) → 5.4 (0) | -1.9 → 0.4 | -1.9 → 0.5 | 28.3/0.0 → 0.0/0.0 | 41.4 → 64.7 | 0 → 0 | 9.6 → 9.8 |
| 215 | 141.3 (0) → 146.6 (0) | 1 → 0 | -4.9 (24) → 5.4 (0) | -1.9 → 0.4 | -1.9 → 0.5 | 28.3/0.0 → 0.0/0.0 | 41.5 → 64.7 | 0 → 0 | 9.6 → 9.8 |
| 216 | 141.5 (0) → 146.8 (0) | 1 → 0 | -6.1 (26) → 5.3 (0) | -1.9 → 0.4 | -2.0 → 0.5 | 28.3/0.0 → 0.0/0.0 | 41.5 → 64.7 | 0 → 0 | 9.6 → 9.9 |
| 217 | 141.7 (0) → 147.0 (0) | 1 → 0 | -5.2 (22) → 5.2 (0) | -2.0 → 0.4 | -1.9 → 0.5 | 28.3/0.0 → 0.0/0.0 | 41.5 → 64.7 | 0 → 0 | 9.6 → 9.9 |
| 218 | 141.8 (0) → 147.1 (0) | 1 → 0 | -3.4 (14) → 5.2 (0) | -2.0 → 0.4 | -2.0 → 0.5 | 28.3/0.0 → 0.0/0.0 | 41.6 → 64.7 | 0 → 0 | 9.7 → 9.9 |
| 219 | 141.9 (0) → 147.3 (0) | 0 → 0 | -1.8 (6) → 5.3 (0) | -2.0 → 0.4 | -1.7 → 0.5 | 28.3/0.0 → 0.0/0.0 | 41.7 → 64.8 | 0 → 0 | 9.7 → 9.9 |
| 220 | 142.0 (0) → 147.3 (0) | 0 → 0 | -0.6 (2) → 5.5 (0) | -2.0 → 0.4 | -1.7 → 0.5 | 28.3/0.0 → 0.0/0.0 | 41.7 → 64.9 | 0 → 0 | 9.7 → 9.9 |
| 221 | 142.1 (0) → 147.4 (0) | 0 → 0 | 0.1 (0) → 5.8 (0) | -1.9 → 0.4 | -1.8 → 0.5 | 28.3/0.0 → 0.0/0.0 | 41.8 → 65.0 | 0 → 0 | 9.7 → 9.9 |
| 222 | 142.1 (0) → 147.4 (0) | 0 → 0 | 0.0 (0) → 6.2 (0) | -1.9 → 0.4 | -1.8 → 0.5 | 28.3/0.0 → 0.0/0.0 | 41.8 → 65.0 | 0 → 0 | 9.7 → 9.9 |
| 223 | 142.1 (0) → 147.4 (0) | 0 → 0 | 0.1 (0) → 6.6 (0) | -1.9 → 0.4 | -1.8 → 0.5 | 28.3/0.0 → 0.0/0.0 | 41.8 → 65.0 | 0 → 0 | 9.7 → 9.9 |
| 224 | 142.2 (0) → 147.5 (0) | 1 → 0 | 0.1 (0) → 7.2 (0) | -1.8 → 0.4 | -1.8 → 0.5 | 28.3/0.0 → 0.0/0.0 | 41.8 → 65.0 | 0 → 0 | 9.7 → 9.9 |
| 225 | 142.3 (0) → 147.6 (0) | 1 → 0 | 0.7 (0) → 7.8 (0) | -1.8 → 0.4 | -1.8 → 0.5 | 28.3/0.0 → 0.0/0.0 | 41.7 → 64.9 | 0 → 0 | 9.7 → 9.9 |
| 226 | 142.4 (0) → 147.7 (0) | 0 → 0 | 1.7 (0) → 8.6 (0) | -1.7 → 0.4 | -1.7 → 0.5 | 28.3/0.0 → 0.0/0.0 | 41.6 → 64.8 | 0 → 0 | 9.7 → 9.9 |
| 227 | 142.5 (0) → 147.8 (0) | 0 → 0 | 2.8 (0) → 9.4 (0) | -1.6 → 0.4 | -1.9 → 0.5 | 28.3/0.0 → 0.0/0.0 | 41.5 → 64.6 | 0 → 0 | 9.8 → 10.0 |
| 228 | 142.7 (0) → 148.0 (0) | 0 → 0 | 4.0 (0) → 10.5 (0) | -2.0 → 0.3 | -1.9 → 0.5 | 28.3/0.0 → 0.0/0.0 | 41.4 → 64.5 | 0 → 0 | 9.8 → 10.0 |
| 229 | 142.9 (0) → 148.2 (0) | 0 → 0 | 5.2 (0) → 11.6 (0) | -1.9 → 0.3 | -1.9 → 0.4 | 28.3/0.0 → 0.0/0.0 | 41.3 → 64.5 | 0 → 0 | 9.9 → 10.1 |
| 230 | 143.1 (0) → 148.5 (0) | 0 → 0 | 6.6 (0) → 12.8 (0) | -2.0 → 0.4 | -1.8 → 0.4 | 28.3/0.0 → 0.0/0.0 | 41.3 → 64.5 | 0 → 0 | 9.9 → 10.1 |
| 231 | 143.3 (0) → 148.7 (0) | 0 → 0 | 8.0 (0) → 12.9 (0) | -2.0 → 0.4 | -1.8 → 0.4 | 28.3/0.0 → 0.0/0.0 | 41.3 → 64.5 | 0 → 0 | 10.0 → 10.2 |
| 232 | 143.4 (0) → 149.0 (0) | 0 → 0 | 9.4 (0) → 13.1 (0) | -2.0 → 0.4 | -1.8 → 0.4 | 28.3/0.0 → 0.0/0.0 | 41.3 → 64.5 | 0 → 0 | 10.0 → 10.2 |
| 233 | 143.6 (0) → 149.2 (0) | 0 → 0 | 10.9 (0) → 13.4 (0) | -2.0 → 0.4 | -1.8 → 0.4 | 28.3/0.0 → 0.0/0.0 | 41.3 → 64.6 | 0 → 0 | 10.0 → 10.2 |
| 234 | 143.8 (0) → 149.5 (0) | 0 → 0 | 12.2 (0) → 13.8 (0) | -2.0 → 0.4 | -1.8 → 0.4 | 28.3/0.0 → 0.0/0.0 | 41.3 → 64.6 | 0 → 0 | 10.0 → 10.2 |
| 235 | 144.1 (0) → 149.8 (0) | 0 → 0 | 13.6 (0) → 14.3 (0) | -2.0 → 0.4 | -1.8 → 0.4 | 28.3/0.0 → 0.0/0.0 | 41.4 → 64.6 | 0 → 0 | 10.0 → 10.2 |
| 236 | 144.3 (0) → 150.1 (0) | 0 → 0 | 14.9 (0) → 14.9 (0) | -2.0 → 0.4 | -1.8 → 0.4 | 28.3/0.0 → 0.0/0.0 | 41.4 → 64.6 | 0 → 0 | 10.0 → 10.2 |
| 237 | 144.6 (0) → 150.4 (0) | 0 → 0 | 16.3 (0) → 15.7 (0) | -2.0 → 0.4 | -1.8 → 0.4 | 28.3/0.0 → 0.0/0.0 | 41.4 → 64.6 | 0 → 0 | 10.0 → 10.2 |
| 238 | 144.9 (0) → 150.7 (0) | 0 → 0 | 17.7 (0) → 16.5 (0) | -2.0 → 0.4 | -1.7 → 0.3 | 28.3/0.0 → 0.0/0.0 | 41.3 → 64.6 | 0 → 0 | 10.0 → 10.2 |
| 239 | 145.2 (0) → 151.1 (0) | 0 → 0 | 19.0 (0) → 17.4 (0) | -1.9 → 0.4 | -1.7 → 0.3 | 28.3/0.0 → 0.0/0.0 | 41.3 → 64.5 | 0 → 0 | 10.0 → 10.2 |
| 240 | 145.9 (0) → 151.9 (0) | 0 → 0 | 20.3 (0) → 18.3 (0) | -1.9 → 0.4 | -1.6 → 0.6 | 28.3/0.0 → 0.0/0.0 | 41.2 → 64.8 | 0 → 0 | 10.0 → 10.2 |
| 241 | 146.7 (0) → 152.7 (0) | 0 → 0 | 21.6 (0) → 19.1 (0) | -2.0 → 0.4 | -1.6 → 0.6 | 28.3/0.0 → 0.0/0.0 | 41.2 → 64.7 | 0 → 0 | 10.0 → 10.2 |
| 242 | 146.8 (0) → 152.8 (0) | 0 → 0 | 22.8 (0) → 19.9 (0) | -2.0 → 0.4 | -1.6 → 0.6 | 28.3/0.0 → 0.0/0.0 | 41.2 → 64.7 | 0 → 0 | 10.0 → 10.2 |
| 243 | 146.7 (0) → 152.8 (0) | 0 → 0 | 24.0 (0) → 20.7 (0) | -2.0 → 0.4 | -1.6 → 0.6 | 28.3/0.0 → 0.0/0.0 | 41.2 → 64.8 | 0 → 0 | 10.0 → 10.2 |
| 244 | 146.7 (0) → 152.8 (0) | 0 → 0 | 25.1 (0) → 21.5 (0) | -2.0 → 0.4 | -1.6 → 0.6 | 28.3/0.0 → 0.0/0.0 | 41.2 → 64.8 | 0 → 0 | 10.0 → 10.2 |
| 245 | 146.7 (0) → 152.8 (0) | 0 → 0 | 26.1 (0) → 22.2 (0) | -2.0 → 0.4 | -1.7 → 0.6 | 28.3/0.0 → 0.0/0.0 | 41.3 → 64.8 | 0 → 0 | 10.0 → 10.2 |
| 246 | 146.7 (0) → 152.8 (0) | 0 → 0 | 27.0 (0) → 22.9 (0) | -2.0 → 0.3 | -1.7 → 0.3 | 28.3/0.0 → 0.0/0.0 | 41.3 → 64.5 | 0 → 0 | 10.0 → 10.1 |
| 247 | 146.7 (0) → 152.8 (0) | 0 → 0 | 27.9 (0) → 23.5 (0) | -2.0 → 0.3 | -1.8 → 0.3 | 28.3/0.0 → 0.0/0.0 | 41.3 → 64.5 | 0 → 0 | 9.9 → 10.1 |
| 248 | 146.7 (0) → 152.9 (0) | 0 → 0 | 28.6 (0) → 24.1 (0) | -2.0 → 0.3 | -1.8 → 0.3 | 28.3/0.0 → 0.0/0.0 | 41.3 → 64.5 | 0 → 0 | 9.9 → 10.1 |
| 249 | 146.7 (0) → 152.9 (0) | 0 → 0 | 29.4 (0) → 24.7 (0) | -2.0 → 0.3 | -1.8 → 0.3 | 28.3/0.0 → 0.0/0.0 | 41.4 → 64.5 | 0 → 0 | 9.9 → 10.1 |
| 250 | 146.7 (0) → 152.9 (0) | 0 → 0 | 30.0 (0) → 25.2 (0) | -2.0 → 0.3 | -1.8 → 0.3 | 28.3/0.0 → 0.0/0.0 | 41.4 → 64.5 | 0 → 0 | 9.9 → 10.0 |
| 251 | 146.7 (0) → 152.9 (0) | 0 → 0 | 30.6 (0) → 25.7 (0) | -2.0 → 0.3 | -1.8 → 0.3 | 28.3/0.0 → 0.0/0.0 | 41.4 → 64.5 | 0 → 0 | 9.9 → 10.0 |
| 252 | 146.7 (0) → 152.9 (0) | 0 → 0 | 31.1 (0) → 26.1 (0) | -2.0 → 0.3 | -1.8 → 0.3 | 28.3/0.0 → 0.0/0.0 | 41.4 → 64.5 | 0 → 0 | 9.8 → 10.0 |
| 253 | 146.7 (0) → 152.9 (0) | 0 → 0 | 31.5 (0) → 26.5 (0) | -2.0 → 0.3 | -1.8 → 0.3 | 28.3/0.0 → 0.0/0.0 | 41.4 → 64.5 | 0 → 0 | 9.8 → 10.0 |
| 254 | 146.7 (0) → 152.9 (0) | 0 → 0 | 31.7 (0) → 26.7 (0) | -2.0 → 0.3 | -1.8 → 0.3 | 28.3/0.0 → 0.0/0.0 | 41.4 → 64.5 | 0 → 0 | 9.8 → 9.9 |
| 255 | 146.7 (0) → 152.9 (0) | 0 → 0 | 31.9 (0) → 26.8 (0) | -2.0 → 0.3 | -1.9 → 0.4 | 28.3/0.0 → 0.0/0.0 | 41.4 → 64.6 | 0 → 0 | 9.8 → 9.9 |
| 256 | 146.7 (0) → 152.9 (0) | 0 → 0 | 32.0 (0) → 26.8 (0) | -2.0 → 0.3 | -1.9 → 0.4 | 28.3/0.0 → 0.0/0.0 | 41.4 → 64.6 | 0 → 0 | 9.8 → 9.9 |
| 257 | 146.6 (0) → 152.9 (0) | 0 → 0 | 31.9 (0) → 26.7 (0) | -1.6 → 0.3 | -1.9 → 0.4 | 28.3/0.0 → 0.0/0.0 | 41.5 → 64.6 | 0 → 0 | 9.7 → 9.9 |
| 258 | 146.6 (0) → 152.9 (0) | 0 → 0 | 31.7 (0) → 26.5 (0) | -1.6 → 0.3 | -1.9 → 0.4 | 28.3/0.0 → 0.0/0.0 | 41.5 → 64.6 | 0 → 0 | 9.7 → 9.9 |
| 259 | 146.6 (0) → 152.8 (0) | 0 → 0 | 31.4 (0) → 26.2 (0) | -1.7 → 0.3 | -1.9 → 0.4 | 28.3/0.0 → 0.0/0.0 | 41.5 → 64.6 | 0 → 0 | 9.7 → 9.8 |
| 260 | 146.6 (0) → 152.9 (0) | 0 → 0 | 30.9 (0) → 25.7 (0) | -1.7 → 0.3 | -2.0 → 0.4 | 28.3/0.0 → 0.0/0.0 | 41.5 → 64.6 | 0 → 0 | 9.7 → 9.8 |
| 261 | 146.5 (0) → 152.8 (0) | 0 → 0 | 30.3 (0) → 25.1 (0) | -1.7 → 0.3 | -2.0 → 0.4 | 28.3/0.0 → 0.0/0.0 | 41.5 → 64.6 | 0 → 0 | 9.7 → 9.8 |
| 262 | 146.5 (0) → 152.8 (0) | 0 → 0 | 29.6 (0) → 24.3 (0) | -1.7 → 0.3 | -2.0 → 0.4 | 28.3/0.0 → 0.0/0.0 | 41.5 → 64.6 | 0 → 0 | 9.6 → 9.8 |
| 263 | 146.5 (0) → 152.8 (0) | 0 → 0 | 28.7 (0) → 23.5 (0) | -1.7 → 0.3 | -1.9 → 0.4 | 28.3/0.0 → 0.0/0.0 | 41.6 → 64.6 | 0 → 0 | 9.6 → 9.7 |
| 264 | 146.4 (0) → 152.7 (0) | 0 → 0 | 27.7 (0) → 22.6 (0) | -1.7 → 0.3 | -1.9 → 0.4 | 28.3/0.0 → 0.0/0.0 | 41.6 → 64.6 | 0 → 0 | 9.6 → 9.7 |
| 265 | 146.4 (0) → 152.7 (0) | 0 → 0 | 26.7 (0) → 21.6 (0) | -1.8 → 0.3 | -1.9 → 0.4 | 28.3/0.0 → 0.0/0.0 | 41.6 → 64.6 | 0 → 0 | 9.6 → 9.7 |
| 266 | 146.4 (0) → 152.7 (0) | 0 → 0 | 25.6 (0) → 20.5 (0) | -1.8 → 0.3 | -2.0 → 0.4 | 28.3/0.0 → 0.0/0.0 | 41.6 → 64.7 | 0 → 0 | 9.6 → 9.7 |
| 267 | 146.3 (0) → 152.6 (0) | 0 → 0 | 24.3 (0) → 19.3 (0) | -1.8 → 0.3 | -1.7 → 0.4 | 28.3/0.0 → 0.0/0.0 | 41.6 → 64.7 | 0 → 0 | 9.5 → 9.6 |
| 268 | 146.3 (0) → 152.6 (0) | 0 → 0 | 23.0 (0) → 18.1 (0) | -1.8 → 0.3 | -1.7 → 0.4 | 28.3/0.0 → 0.0/0.0 | 41.7 → 64.7 | 0 → 0 | 9.5 → 9.6 |
| 269 | 146.2 (0) → 152.6 (0) | 0 → 0 | 21.7 (0) → 16.8 (0) | -1.9 → 0.3 | -1.7 → 0.4 | 28.3/0.0 → 0.0/0.0 | 41.7 → 64.7 | 0 → 0 | 9.5 → 9.6 |
| 270 | 146.2 (0) → 152.5 (0) | 0 → 0 | 20.3 (0) → 15.5 (0) | -1.9 → 0.3 | -1.7 → 0.4 | 28.3/0.0 → 0.0/0.0 | 41.7 → 64.7 | 0 → 0 | 9.5 → 9.6 |
| 271 | 146.1 (0) → 152.5 (0) | 0 → 0 | 18.8 (0) → 14.3 (0) | -1.9 → 0.3 | -1.8 → 0.4 | 28.3/0.0 → 0.0/0.0 | 41.7 → 64.7 | 0 → 0 | 9.4 → 9.6 |
| 272 | 146.0 (0) → 152.4 (0) | 0 → 0 | 17.3 (0) → 13.1 (0) | -1.9 → 0.3 | -1.8 → 0.4 | 28.3/0.0 → 0.0/0.0 | 41.7 → 64.7 | 0 → 0 | 9.4 → 9.5 |
| 273 | 145.9 (0) → 152.3 (0) | 0 → 0 | 15.8 (0) → 12.1 (0) | -2.0 → 0.3 | -1.8 → 0.4 | 28.3/0.0 → 0.0/0.0 | 41.8 → 64.7 | 0 → 0 | 9.4 → 9.5 |
| 274 | 145.9 (0) → 152.3 (0) | 0 → 0 | 14.3 (0) → 11.2 (0) | -2.0 → 0.3 | -1.8 → 0.4 | 28.3/0.0 → 0.0/0.0 | 41.8 → 64.7 | 0 → 0 | 9.4 → 9.5 |
| 275 | 145.8 (0) → 152.1 (0) | 0 → 0 | 12.7 (0) → 10.6 (0) | -2.0 → 0.3 | -1.9 → 0.4 | 28.3/0.0 → 0.0/0.0 | 41.8 → 64.7 | 0 → 0 | 9.4 → 9.5 |
| 276 | 145.7 (0) → 152.1 (0) | 0 → 0 | 11.2 (0) → 10.1 (0) | -2.0 → 0.3 | -1.9 → 0.5 | 28.3/0.0 → 0.0/0.0 | 41.8 → 64.7 | 0 → 0 | 9.3 → 9.5 |
| 277 | 145.7 (0) → 152.0 (0) | 0 → 0 | 9.6 (0) → 9.8 (0) | -1.9 → 0.3 | -1.9 → 0.5 | 28.3/0.0 → 0.0/0.0 | 41.8 → 64.8 | 0 → 0 | 9.3 → 9.5 |
| 278 | 145.6 (0) → 152.0 (0) | 0 → 0 | 8.1 (0) → 9.7 (0) | -1.9 → 0.3 | -1.9 → 0.5 | 28.3/0.0 → 0.0/0.0 | 41.9 → 64.8 | 0 → 0 | 9.3 → 9.4 |
| 279 | 145.6 (0) → 151.9 (0) | 0 → 0 | 6.7 (0) → 9.7 (0) | -2.0 → 0.3 | -1.9 → 0.5 | 28.3/0.0 → 0.0/0.0 | 41.9 → 64.9 | 0 → 0 | 9.3 → 9.4 |
| 280 | 145.5 (0) → 151.8 (0) | 0 → 0 | 5.4 (0) → 9.9 (0) | -2.0 → 0.3 | -1.9 → 0.5 | 28.3/0.0 → 0.0/0.0 | 41.9 → 64.9 | 0 → 0 | 9.3 → 9.4 |
| 281 | 145.4 (0) → 151.7 (0) | 1 → 0 | 4.5 (0) → 10.4 (0) | -2.0 → 0.3 | -1.9 → 0.5 | 28.3/0.0 → 0.0/0.0 | 41.9 → 64.9 | 0 → 0 | 9.3 → 9.4 |
| 282 | 145.4 (0) → 151.7 (0) | 1 → 0 | 4.1 (0) → 9.7 (0) | -1.9 → 0.4 | -1.9 → 0.5 | 28.3/0.0 → 0.0/0.0 | 41.9 → 64.8 | 0 → 0 | 9.3 → 9.4 |
| 283 | 145.3 (0) → 151.7 (0) | 1 → 0 | 3.8 (0) → 8.6 (0) | -2.0 → 0.4 | -1.9 → 0.5 | 28.3/0.0 → 0.0/0.0 | 41.9 → 64.8 | 0 → 0 | 9.3 → 9.4 |
| 284 | 145.3 (0) → 151.6 (0) | 0 → 0 | 3.4 (0) → 7.7 (0) | -1.9 → 0.4 | -1.9 → 0.5 | 28.3/0.0 → 0.0/0.0 | 41.8 → 64.8 | 0 → 0 | 9.2 → 9.4 |
| 285 | 145.2 (0) → 151.6 (0) | 1 → 0 | 2.7 (0) → 6.9 (0) | -2.0 → 0.4 | -1.9 → 0.5 | 28.3/0.0 → 0.0/0.0 | 41.8 → 64.8 | 0 → 0 | 9.2 → 9.3 |
| 286 | 145.2 (0) → 151.6 (0) | 1 → 0 | 1.6 (0) → 6.2 (0) | -1.7 → 0.4 | -1.8 → 0.4 | 28.3/0.0 → 0.0/0.0 | 41.8 → 64.7 | 0 → 0 | 9.2 → 9.3 |
| 287 | 145.1 (0) → 151.5 (0) | 1 → 0 | 0.2 (0) → 5.8 (0) | -1.8 → 0.4 | -1.8 → 0.4 | 28.3/0.0 → 0.0/0.0 | 41.7 → 64.6 | 0 → 0 | 9.2 → 9.3 |
| 288 | 144.9 (0) → 151.3 (0) | 1 → 0 | -1.0 (4) → 5.5 (0) | -1.8 → 0.4 | -1.7 → 0.4 | 28.3/0.0 → 0.0/0.0 | 41.7 → 64.6 | 0 → 0 | 9.2 → 9.3 |
| 289 | 144.8 (0) → 151.3 (0) | 1 → 0 | -1.9 (9) → 5.3 (0) | -1.9 → 0.4 | -1.7 → 0.4 | 28.3/0.0 → 0.0/0.0 | 41.7 → 64.6 | 0 → 0 | 9.1 → 9.2 |
| 290 | 144.7 (0) → 151.2 (0) | 1 → 0 | -2.8 (13) → 5.1 (0) | -2.0 → 0.4 | -1.7 → 0.4 | 28.3/0.0 → 0.0/0.0 | 41.6 → 64.6 | 0 → 0 | 9.1 → 9.2 |
| 291 | 144.5 (0) → 151.1 (0) | 0 → 0 | -4.0 (23) → 5.0 (0) | -2.0 → 0.4 | -1.9 → 0.4 | 28.3/0.0 → 0.0/0.0 | 41.6 → 64.5 | 0 → 0 | 9.1 → 9.2 |
| 292 | 144.4 (0) → 151.0 (0) | 2 → 0 | -5.6 (24) → 5.0 (0) | -2.0 → 0.4 | -2.0 → 0.4 | 28.3/0.0 → 0.0/0.0 | 41.5 → 64.5 | 0 → 0 | 9.1 → 9.2 |
| 293 | 144.3 (0) → 150.9 (0) | 1 → 0 | -7.4 (34) → 5.0 (0) | -1.9 → 0.4 | -2.0 → 0.4 | 28.3/0.0 → 0.0/0.0 | 41.5 → 64.5 | 0 → 0 | 9.1 → 9.2 |
| 294 | 144.2 (0) → 150.8 (0) | 2 → 0 | -8.7 (39) → 4.5 (0) | -1.9 → 0.5 | -1.9 → 0.4 | 28.3/0.0 → 0.0/0.0 | 41.5 → 64.5 | 0 → 0 | 9.1 → 9.2 |
| 295 | 144.1 (0) → 150.7 (0) | 2 → 0 | -8.1 (43) → 3.9 (0) | -2.0 → 0.5 | -1.9 → 0.4 | 28.3/0.0 → 0.0/0.0 | 41.5 → 64.5 | 0 → 0 | 9.1 → 9.1 |
| 296 | 144.2 (0) → 150.8 (0) | 2 → 0 | -8.9 (53) → 3.6 (0) | -1.8 → 0.5 | -1.9 → 0.4 | 28.3/0.0 → 0.0/0.0 | 41.5 → 64.5 | 0 → 0 | 9.0 → 9.1 |
| 297 | 144.2 (0) → 150.8 (0) | 2 → 0 | -11.3 (60) → 3.7 (0) | -1.8 → 0.5 | -1.9 → 0.4 | 28.3/0.0 → 0.0/0.0 | 41.6 → 64.5 | 0 → 0 | 9.0 → 9.1 |
| 298 | 144.2 (0) → 150.8 (0) | 2 → 0 | -11.9 (68) → 3.2 (0) | -1.8 → 0.5 | -1.9 → 0.4 | 28.3/0.0 → 0.0/0.0 | 41.6 → 64.5 | 0 → 0 | 9.0 → 9.1 |
| 299 | 144.2 (0) → 150.8 (0) | 4 → 0 | -13.0 (73) → 3.2 (0) | -1.9 → 0.5 | -1.9 → 0.4 | 28.3/0.0 → 0.0/0.0 | 41.6 → 64.6 | 0 → 0 | 9.0 → 9.1 |

Resumo: pior folga das pernas **136.8 → 141.6 mm**; quadros com folga < 15 mm: **0 → 0**; vértices dentro (pernas): 0 → 0; membro×corpo: 92 → 0; braço×perna: 3840 → 0 vértices dentro, pior -13.8 → 3.2 mm; torção máx 10.3 → 11.0°; biomecânica fora 0 → 0.

## 15. Pente fino — lista completa (avatar calçado)

### Ações `_APROVADA` com vértice dentro (20 de 38 medidas)

| Ação | quadros | par: nº de quadros, pior penetração (quadro, vértices) |
|---|---|---|
| `vm_bigspin_APROVADA` | 22 | braço E × tronco: 1 q, pior 1,7 mm (q21, 1 vért.); braço E × pernas: 1 q, pior 1,0 mm (q21, 2 vért.) |
| `vm_bs_180_APROVADA` | 22 | braço E × tronco: 1 q, pior 1,7 mm (q21, 1 vért.) |
| `vm_double_kickflip_APROVADA` | 22 | braço E × tronco: 1 q, pior 1,7 mm (q21, 1 vért.) |
| `vm_fs_180_APROVADA` | 22 | braço E × tronco: 1 q, pior 1,5 mm (q21, 1 vért.); braço E × pernas: 1 q, pior 11,1 mm (q21, 53 vért.) |
| `vm_hardflip_APROVADA` | 22 | braço E × tronco: 1 q, pior 1,7 mm (q21, 1 vért.) |
| `vm_heelflip_APROVADA` | 22 | braço E × tronco: 1 q, pior 1,7 mm (q21, 1 vért.) |
| `vm_impossible_APROVADA` | 22 | braço E × tronco: 1 q, pior 1,7 mm (q21, 1 vért.) |
| `vm_inward_heelflip_APROVADA` | 22 | braço E × tronco: 1 q, pior 1,7 mm (q21, 1 vért.) |
| `vm_kickflip_APROVADA` | 22 | braço E × tronco: 1 q, pior 1,7 mm (q21, 1 vért.) |
| `vm_laser_flip_APROVADA` | 22 | braço E × tronco: 1 q, pior 1,7 mm (q21, 1 vért.) |
| `vm_nollie_APROVADA` | 22 | braço E × tronco: 1 q, pior 1,7 mm (q21, 1 vért.) |
| `vm_pop_shove_it_APROVADA` | 22 | braço E × tronco: 1 q, pior 1,7 mm (q21, 1 vért.) |
| `vm_shove_360_APROVADA` | 22 | braço E × tronco: 1 q, pior 1,7 mm (q21, 1 vért.) |
| `vm_tre_flip_APROVADA` | 22 | braço E × tronco: 1 q, pior 1,7 mm (q21, 1 vért.) |
| `vm_varial_heelflip_APROVADA` | 22 | braço E × tronco: 1 q, pior 1,7 mm (q21, 1 vért.) |
| `vm_varial_kickflip_APROVADA` | 22 | braço E × tronco: 1 q, pior 1,7 mm (q21, 1 vért.) |
| `xl_curva_dir_APROVADA` | 76 | braço E × pernas: 10 q, pior 6,1 mm (q23, 30 vért.) |
| `xl_frear_APROVADA` | 75 | braço D × pernas: 15 q, pior 5,5 mm (q41, 25 vért.); perna E × outro membro: 22 q, pior 11,3 mm (q63, 22 vért.); perna D × outro membro: 30 q, pior 9,9 mm (q64, 64 vért.); braço D × tronco: 20 q, pior 3,3 mm (q31, 4 vért.) |
| `xl_ollie_ar_APROVADA` | 13 | perna E × tronco: 1 q, pior 1,2 mm (q5, 2 vért.); braço D × pernas: 1 q, pior 3,4 mm (q5, 1 vért.) |
| `xl_ollie_pop_APROVADA` | 15 | perna E × tronco: 3 q, pior 0,8 mm (q14, 2 vért.) |

Ações `_APROVADA` limpas (18): `sk_carregar_APROVADA`, `sk_largar_APROVADA`, `sk_pegar_APROVADA`, `vm_boardslide_APROVADA`, `vm_casper_APROVADA`, `vm_crooked_APROVADA`, `vm_darkslide_APROVADA`, `vm_feeble_APROVADA`, `vm_grind_50_50_APROVADA`, `vm_grind_5_0_APROVADA`, `vm_lipslide_APROVADA`, `vm_manual_APROVADA`, `vm_nose_manual_APROVADA`, `vm_nosegrind_APROVADA`, `vm_smith_APROVADA`, `vm_tailslide_APROVADA`, `xl_curva_esq_APROVADA`, `xl_ollie_APROVADA`

### Outras ações de skate do arquivo (cópias de trabalho, trechos `mn_*`, `sk_*`, `xl_t_*`, demo) com vértice dentro (105 de 164)

| Ação | quadros | par: nº de quadros, pior penetração (quadro, vértices) |
|---|---|---|
| `mn_5050_XL` | 91 | perna E × outro membro: 2 q, pior 2,4 mm (q60, 4 vért.) |
| `mn_5_0_XL` | 91 | perna E × outro membro: 16 q, pior 3,1 mm (q54, 5 vért.); perna D × outro membro: 24 q, pior 4,3 mm (q16, 4 vért.); braço E × pernas: 7 q, pior 46,4 mm (q24, 410 vért.) |
| `mn_bs180_extend` | 13 | perna D × tronco: 1 q, pior 0,3 mm (q0, 1 vért.); braço E × pernas: 1 q, pior 19,6 mm (q0, 12 vért.); perna E × tronco: 3 q, pior 2,8 mm (q1, 1 vért.) |
| `mn_bs180_pop` | 15 | perna E × tronco: 3 q, pior 2,4 mm (q13, 2 vért.); perna D × tronco: 1 q, pior 5,3 mm (q12, 2 vért.); braço E × pernas: 3 q, pior 8,4 mm (q12, 6 vért.) |
| `mn_bs360shuv_loop` | 8 | perna E × tronco: 5 q, pior 1,7 mm (q3, 2 vért.) |
| `mn_bs360shuv_release` | 9 | perna E × outro membro: 3 q, pior 25,8 mm (q4, 52 vért.); perna D × outro membro: 3 q, pior 10,5 mm (q3, 12 vért.); perna E × tronco: 2 q, pior 0,8 mm (q6, 2 vért.) |
| `mn_bsflip_extend` | 13 | braço E × pernas: 1 q, pior 2,4 mm (q0, 1 vért.); perna E × tronco: 1 q, pior 0,7 mm (q1, 1 vért.); perna D × tronco: 2 q, pior 1,3 mm (q1, 2 vért.) |
| `mn_bsflip_loop` | 8 | perna E × tronco: 8 q, pior 9,5 mm (q0, 2 vért.); perna D × tronco: 8 q, pior 9,8 mm (q0, 5 vért.); braço E × pernas: 4 q, pior 21,8 mm (q7, 8 vért.) |
| `mn_bsflip_release` | 9 | perna E × tronco: 4 q, pior 6,7 mm (q6, 2 vért.); perna D × tronco: 4 q, pior 14,9 mm (q7, 10 vért.) |
| `mn_bsshuv_loop` | 8 | perna E × tronco: 8 q, pior 2,9 mm (q2, 2 vért.) |
| `mn_bsshuv_release` | 9 | perna E × tronco: 5 q, pior 2,7 mm (q4, 3 vért.) |
| `mn_casper_base` | 32 | perna D × tronco: 22 q, pior 24,2 mm (q25, 11 vért.) |
| `mn_crooked_XL` | 91 | perna E × outro membro: 27 q, pior 3,4 mm (q33, 6 vért.); perna D × outro membro: 16 q, pior 3,5 mm (q67, 7 vért.); braço E × pernas: 7 q, pior 46,4 mm (q66, 383 vért.) |
| `mn_fakie` | 60 | braço D × pernas: 60 q, pior 32,5 mm (q13, 47 vért.); perna D × outro membro: 3 q, pior 0,8 mm (q53, 1 vért.) |
| `mn_feeble_XL` | 91 | perna D × tronco: 46 q, pior 9,0 mm (q52, 7 vért.); perna E × outro membro: 20 q, pior 7,9 mm (q16, 4 vért.); perna D × outro membro: 14 q, pior 5,3 mm (q8, 6 vért.); perna E × tronco: 7 q, pior 3,8 mm (q12, 2 vért.) |
| `mn_fs180_pop` | 15 | perna E × tronco: 5 q, pior 4,5 mm (q13, 2 vért.) |
| `mn_fsheel_extend` | 13 | perna E × tronco: 4 q, pior 17,7 mm (q3, 14 vért.); perna E × outro membro: 5 q, pior 47,2 mm (q4, 49 vért.); perna D × tronco: 5 q, pior 21,7 mm (q1, 10 vért.); perna D × outro membro: 5 q, pior 49,2 mm (q3, 48 vért.); braço E × pernas: 2 q, pior 11,3 mm (q1, 7 vért.) |
| `mn_fsheel_loop` | 8 | perna E × tronco: 8 q, pior 7,4 mm (q7, 4 vért.); perna D × tronco: 8 q, pior 11,6 mm (q7, 8 vért.); perna D × outro membro: 6 q, pior 3,4 mm (q5, 3 vért.); braço E × pernas: 8 q, pior 18,5 mm (q5, 7 vért.) |
| `mn_fsheel_pop` | 7 | perna E × tronco: 1 q, pior 1,2 mm (q0, 1 vért.); perna E × outro membro: 1 q, pior 5,2 mm (q0, 2 vért.) |
| `mn_fsheel_release` | 9 | perna E × tronco: 3 q, pior 5,7 mm (q8, 4 vért.); perna D × tronco: 2 q, pior 3,5 mm (q8, 6 vért.); perna D × outro membro: 1 q, pior 4,2 mm (q8, 5 vért.) |
| `mn_fsshuv_extend` | 13 | perna D × tronco: 2 q, pior 1,7 mm (q0, 1 vért.) |
| `mn_fsshuv_loop` | 8 | perna E × tronco: 2 q, pior 5,2 mm (q7, 3 vért.); perna D × tronco: 2 q, pior 4,4 mm (q7, 4 vért.) |
| `mn_fsshuv_release` | 9 | perna E × tronco: 4 q, pior 5,5 mm (q4, 5 vért.); perna D × tronco: 2 q, pior 3,5 mm (q7, 2 vért.) |
| `mn_hardflip_extend` | 13 | perna E × tronco: 1 q, pior 0,6 mm (q3, 4 vért.) |
| `mn_hardflip_loop` | 8 | perna D × tronco: 2 q, pior 5,3 mm (q7, 2 vért.) |
| `mn_hardflip_release` | 9 | perna D × tronco: 2 q, pior 5,9 mm (q6, 2 vért.) |
| `mn_heelflip_extend` | 13 | perna E × tronco: 5 q, pior 2,3 mm (q6, 1 vért.); perna E × outro membro: 5 q, pior 50,4 mm (q6, 53 vért.); perna D × tronco: 5 q, pior 29,9 mm (q6, 17 vért.); perna D × outro membro: 4 q, pior 50,2 mm (q6, 42 vért.) |
| `mn_heelflip_loop` | 8 | perna E × tronco: 6 q, pior 4,5 mm (q6, 3 vért.); perna D × tronco: 4 q, pior 3,7 mm (q7, 3 vért.) |
| `mn_heelflip_pop` | 7 | perna E × tronco: 2 q, pior 8,4 mm (q5, 4 vért.) |
| `mn_heelflip_release` | 9 | perna E × tronco: 3 q, pior 9,6 mm (q0, 7 vért.); perna E × outro membro: 2 q, pior 5,0 mm (q3, 4 vért.); perna D × tronco: 2 q, pior 0,7 mm (q6, 1 vért.); perna D × outro membro: 1 q, pior 9,7 mm (q3, 6 vért.) |
| `mn_inwardheel_extend` | 13 | perna D × tronco: 4 q, pior 29,9 mm (q0, 17 vért.); perna D × outro membro: 3 q, pior 1,2 mm (q2, 1 vért.) |
| `mn_inwardheel_loop` | 8 | perna E × tronco: 6 q, pior 3,9 mm (q6, 2 vért.); perna D × tronco: 8 q, pior 24,7 mm (q6, 12 vért.); perna D × outro membro: 2 q, pior 2,6 mm (q7, 2 vért.) |
| `mn_inwardheel_pop` | 7 | perna E × tronco: 1 q, pior 0,8 mm (q4, 1 vért.) |
| `mn_inwardheel_release` | 9 | perna E × tronco: 4 q, pior 7,5 mm (q4, 6 vért.); perna D × tronco: 2 q, pior 28,9 mm (q8, 17 vért.) |
| `mn_kickflip_extend` | 13 | perna E × tronco: 4 q, pior 5,8 mm (q7, 5 vért.) |
| `mn_kickflip_impact` | 16 | perna D × outro membro: 4 q, pior 22,6 mm (q15, 48 vért.); perna E × tronco: 15 q, pior 69,0 mm (q1, 98 vért.); perna D × tronco: 15 q, pior 66,3 mm (q1, 117 vért.); perna E × outro membro: 3 q, pior 10,5 mm (q15, 7 vért.); braço E × pernas: 9 q, pior 44,3 mm (q5, 56 vért.); braço D × pernas: 6 q, pior 7,2 mm (q7, 20 vért.) |
| `mn_kickflip_pop` | 7 | perna E × outro membro: 1 q, pior 0,5 mm (q1, 1 vért.) |
| `mn_kickflip_release` | 9 | perna E × tronco: 3 q, pior 5,2 mm (q1, 4 vért.) |
| `mn_laserflip_extend` | 13 | perna E × tronco: 4 q, pior 7,1 mm (q3, 6 vért.); perna D × tronco: 4 q, pior 5,9 mm (q1, 5 vért.) |
| `mn_laserflip_loop` | 8 | perna E × tronco: 8 q, pior 6,0 mm (q4, 4 vért.); perna D × tronco: 8 q, pior 8,2 mm (q0, 4 vért.); braço E × pernas: 2 q, pior 6,6 mm (q0, 2 vért.); braço D × pernas: 6 q, pior 13,9 mm (q0, 7 vért.) |
| `mn_laserflip_release` | 9 | perna D × tronco: 2 q, pior 5,7 mm (q8, 4 vért.); perna E × tronco: 1 q, pior 3,2 mm (q8, 1 vért.) |
| `mn_nollie_extend` | 13 | perna E × tronco: 4 q, pior 1,9 mm (q5, 1 vért.) |
| `mn_nollie_pop` | 15 | perna E × tronco: 1 q, pior 9,2 mm (q14, 1 vért.) |
| `mn_nosegrind_XL` | 91 | braço E × pernas: 6 q, pior 45,9 mm (q66, 418 vért.) |
| `mn_salad_XL` | 52 | braço E × tronco: 1 q, pior 0,6 mm (q15, 1 vért.) |
| `mn_treflip_extend` | 13 | braço D × pernas: 4 q, pior 11,2 mm (q1, 10 vért.); perna D × tronco: 2 q, pior 1,5 mm (q3, 1 vért.) |
| `mn_treflip_loop` | 8 | braço D × pernas: 8 q, pior 16,5 mm (q3, 12 vért.); perna D × tronco: 2 q, pior 5,9 mm (q2, 1 vért.) |
| `mn_treflip_release` | 9 | perna D × tronco: 3 q, pior 5,7 mm (q8, 1 vért.); braço D × pernas: 1 q, pior 3,6 mm (q8, 1 vért.) |
| `sk_ollie` | 45 | braço D × pernas: 1 q, pior 3,1 mm (q8, 9 vért.) |
| `sk_trick_bigspin` | 22 | braço E × tronco: 1 q, pior 1,5 mm (q21, 1 vért.); braço E × pernas: 1 q, pior 2,0 mm (q21, 9 vért.) |
| `sk_trick_bs_180` | 22 | braço E × tronco: 1 q, pior 1,5 mm (q21, 1 vért.); braço E × pernas: 1 q, pior 2,0 mm (q21, 9 vért.) |
| `sk_trick_double_kickflip` | 22 | braço E × tronco: 1 q, pior 1,5 mm (q21, 1 vért.); braço E × pernas: 1 q, pior 2,0 mm (q21, 9 vért.) |
| `sk_trick_fs_180` | 22 | braço E × tronco: 1 q, pior 1,5 mm (q21, 1 vért.); braço E × pernas: 1 q, pior 2,0 mm (q21, 9 vért.) |
| `sk_trick_hardflip` | 22 | braço E × tronco: 1 q, pior 1,5 mm (q21, 1 vért.); braço E × pernas: 1 q, pior 2,0 mm (q21, 9 vért.) |
| `sk_trick_heelflip` | 22 | perna D × outro membro: 2 q, pior 2,5 mm (q11, 2 vért.); perna D × tronco: 1 q, pior 2,0 mm (q12, 1 vért.); braço E × tronco: 1 q, pior 1,5 mm (q21, 1 vért.); braço E × pernas: 1 q, pior 2,0 mm (q21, 9 vért.) |
| `sk_trick_impossible` | 22 | braço E × tronco: 1 q, pior 1,5 mm (q21, 1 vért.); braço E × pernas: 1 q, pior 2,0 mm (q21, 9 vért.) |
| `sk_trick_inward_heelflip` | 22 | perna D × tronco: 3 q, pior 2,5 mm (q7, 1 vért.); braço E × tronco: 1 q, pior 1,5 mm (q21, 1 vért.); braço E × pernas: 1 q, pior 2,0 mm (q21, 9 vért.) |
| `sk_trick_kickflip` | 22 | braço E × tronco: 1 q, pior 1,5 mm (q21, 1 vért.); braço E × pernas: 1 q, pior 2,0 mm (q21, 9 vért.) |
| `sk_trick_laser_flip` | 22 | braço E × tronco: 1 q, pior 1,5 mm (q21, 1 vért.); braço E × pernas: 1 q, pior 2,0 mm (q21, 9 vért.) |
| `sk_trick_nollie` | 22 | braço E × tronco: 1 q, pior 1,5 mm (q21, 1 vért.); braço E × pernas: 1 q, pior 2,0 mm (q21, 9 vért.) |
| `sk_trick_pop_shove_it` | 22 | braço E × tronco: 1 q, pior 1,5 mm (q21, 1 vért.); braço E × pernas: 1 q, pior 2,0 mm (q21, 9 vért.) |
| `sk_trick_shove_360` | 22 | braço E × tronco: 1 q, pior 1,5 mm (q21, 1 vért.); braço E × pernas: 1 q, pior 2,0 mm (q21, 9 vért.) |
| `sk_trick_tre_flip` | 22 | braço E × tronco: 1 q, pior 1,5 mm (q21, 1 vért.); braço E × pernas: 1 q, pior 2,0 mm (q21, 9 vért.) |
| `sk_trick_varial_heelflip` | 22 | perna D × tronco: 3 q, pior 3,0 mm (q7, 1 vért.); braço E × tronco: 1 q, pior 1,5 mm (q21, 1 vért.); braço E × pernas: 1 q, pior 2,0 mm (q21, 9 vért.) |
| `sk_trick_varial_kickflip` | 22 | perna E × tronco: 2 q, pior 2,4 mm (q8, 3 vért.); braço E × tronco: 1 q, pior 1,5 mm (q21, 1 vért.); braço E × pernas: 1 q, pior 2,0 mm (q21, 9 vért.) |
| `vm_bigspin` | 22 | braço E × tronco: 1 q, pior 1,7 mm (q21, 1 vért.); braço E × pernas: 1 q, pior 1,0 mm (q21, 2 vért.) |
| `vm_bs_180` | 22 | braço E × tronco: 1 q, pior 1,7 mm (q21, 1 vért.) |
| `vm_double_kickflip` | 22 | braço E × tronco: 1 q, pior 1,7 mm (q21, 1 vért.) |
| `vm_fs_180` | 22 | braço E × tronco: 1 q, pior 1,5 mm (q21, 1 vért.); braço E × pernas: 1 q, pior 11,1 mm (q21, 53 vért.) |
| `vm_hardflip` | 22 | braço E × tronco: 1 q, pior 1,7 mm (q21, 1 vért.) |
| `vm_heelflip` | 22 | braço E × tronco: 1 q, pior 1,7 mm (q21, 1 vért.) |
| `vm_impossible` | 22 | braço E × tronco: 1 q, pior 1,7 mm (q21, 1 vért.) |
| `vm_inward_heelflip` | 22 | braço E × tronco: 1 q, pior 1,7 mm (q21, 1 vért.) |
| `vm_kickflip` | 22 | braço E × tronco: 1 q, pior 1,7 mm (q21, 1 vért.) |
| `vm_laser_flip` | 22 | braço E × tronco: 1 q, pior 1,7 mm (q21, 1 vért.) |
| `vm_nollie` | 22 | braço E × tronco: 1 q, pior 1,7 mm (q21, 1 vért.) |
| `vm_pop_shove_it` | 22 | braço E × tronco: 1 q, pior 1,7 mm (q21, 1 vért.) |
| `vm_shove_360` | 22 | braço E × tronco: 1 q, pior 1,7 mm (q21, 1 vért.) |
| `vm_tre_flip` | 22 | braço E × tronco: 1 q, pior 1,7 mm (q21, 1 vért.) |
| `vm_varial_heelflip` | 22 | braço E × tronco: 1 q, pior 1,7 mm (q21, 1 vért.) |
| `vm_varial_kickflip` | 22 | braço E × tronco: 1 q, pior 1,7 mm (q21, 1 vért.) |
| `xl_andar` | 300 | braço E × tronco: 17 q, pior 3,5 mm (q0, 3 vért.); braço E × pernas: 16 q, pior 9,8 mm (q0, 49 vért.); braço D × pernas: 26 q, pior 8,1 mm (q174, 41 vért.) |
| `xl_andar_APROVADA_ANTES_PES` | 300 | braço E × tronco: 17 q, pior 3,5 mm (q0, 3 vért.); braço E × pernas: 16 q, pior 9,8 mm (q0, 49 vért.); braço D × pernas: 26 q, pior 8,1 mm (q174, 41 vért.) |
| `xl_curva_dir` | 76 | braço E × pernas: 10 q, pior 6,1 mm (q23, 30 vért.) |
| `xl_demo` | 468 | braço E × tronco: 6 q, pior 3,7 mm (q177, 3 vért.); braço E × pernas: 30 q, pior 39,7 mm (q144, 317 vért.); braço D × pernas: 25 q, pior 25,0 mm (q171, 162 vért.); perna E × outro membro: 19 q, pior 15,6 mm (q78, 391 vért.); perna D × outro membro: 25 q, pior 21,7 mm (q66, 238 vért.); braço D × tronco: 7 q, pior 3,1 mm (q405, 4 vért.) |
| `xl_frear` | 75 | braço D × pernas: 15 q, pior 5,5 mm (q41, 25 vért.); perna E × outro membro: 22 q, pior 11,3 mm (q63, 22 vért.); perna D × outro membro: 30 q, pior 9,9 mm (q64, 64 vért.); braço D × tronco: 20 q, pior 3,3 mm (q31, 4 vért.) |
| `xl_ollie_APROVADA_ANTES_PES` | 21 | perna E × tronco: 1 q, pior 0,8 mm (q8, 2 vért.) |
| `xl_ollie_ar` | 13 | perna E × tronco: 1 q, pior 1,2 mm (q5, 2 vért.); braço D × pernas: 1 q, pior 3,4 mm (q5, 1 vért.) |
| `xl_ollie_pop` | 15 | perna E × tronco: 3 q, pior 0,8 mm (q14, 2 vért.) |
| `xl_t_bigspin` | 22 | braço E × tronco: 1 q, pior 1,7 mm (q21, 1 vért.); braço E × pernas: 1 q, pior 1,0 mm (q21, 2 vért.) |
| `xl_t_bs_180` | 22 | braço E × tronco: 1 q, pior 1,7 mm (q21, 1 vért.) |
| `xl_t_double_kickflip` | 22 | braço E × tronco: 1 q, pior 1,7 mm (q21, 1 vért.) |
| `xl_t_fs_180` | 22 | braço E × tronco: 1 q, pior 1,5 mm (q21, 1 vért.); braço E × pernas: 1 q, pior 11,1 mm (q21, 53 vért.) |
| `xl_t_hardflip` | 22 | braço E × tronco: 1 q, pior 1,7 mm (q21, 1 vért.) |
| `xl_t_heelflip` | 22 | braço E × tronco: 1 q, pior 1,7 mm (q21, 1 vért.) |
| `xl_t_impossible` | 22 | braço E × tronco: 1 q, pior 1,7 mm (q21, 1 vért.) |
| `xl_t_inward_heelflip` | 22 | braço E × tronco: 1 q, pior 1,7 mm (q21, 1 vért.) |
| `xl_t_kickflip` | 22 | braço E × tronco: 1 q, pior 1,7 mm (q21, 1 vért.) |
| `xl_t_laser_flip` | 22 | braço E × tronco: 1 q, pior 1,7 mm (q21, 1 vért.) |
| `xl_t_nollie` | 22 | braço E × tronco: 1 q, pior 1,7 mm (q21, 1 vért.) |
| `xl_t_pop_shove_it` | 22 | braço E × tronco: 1 q, pior 1,7 mm (q21, 1 vért.) |
| `xl_t_shove_360` | 22 | braço E × tronco: 1 q, pior 1,7 mm (q21, 1 vért.) |
| `xl_t_tre_flip` | 22 | braço E × tronco: 1 q, pior 1,7 mm (q21, 1 vért.) |
| `xl_t_varial_heelflip` | 22 | braço E × tronco: 1 q, pior 1,7 mm (q21, 1 vért.) |
| `xl_t_varial_kickflip` | 22 | braço E × tronco: 1 q, pior 1,7 mm (q21, 1 vért.) |

Limpas (59): `mn_5050`, `mn_5050_ANTES_PES`, `mn_5_0`, `mn_5_0_ANTES_PES`, `mn_boardslide`, `mn_boardslide_ANTES_PES`, `mn_bs360shuv_extend`, `mn_bs360shuv_pop`, `mn_bsflip_pop`, `mn_bsshuv_extend`, `mn_bsshuv_pop`, `mn_casper`, `mn_crooked`, `mn_crooked_ANTES_PES`, `mn_darkslide`, `mn_feeble`, `mn_feeble_ANTES_PES`, `mn_fs180_extend`, `mn_fsshuv_pop`, `mn_hardflip_pop`, `mn_kickflip_loop`, `mn_laserflip_pop`, `mn_lipslide`, `mn_lipslide_ANTES_PES`, `mn_manual`, `mn_manual_ANTES_PES`, `mn_nose_manual`, `mn_nose_manual_ANTES_PES`, `mn_nose_manual_XL`, `mn_nosegrind`, `mn_nosegrind_ANTES_PES`, `mn_salad`, `mn_salad_ANTES_PES`, `mn_smith`, `mn_tailslide`, `mn_tailslide_ANTES_PES`, `mn_treflip_pop`, `sk_carregar`, `sk_curva`, `sk_deslizar`, `sk_frear_descer`, `sk_largar`, `sk_pegar`, `sk_pegar_demo`, `sk_remar`, `vm_boardslide`, `vm_casper`, `vm_crooked`, `vm_darkslide`, `vm_feeble`, `vm_grind_50_50`, `vm_grind_5_0`, `vm_lipslide`, `vm_manual`, `vm_nose_manual`, `vm_nosegrind`, `vm_smith`, `vm_tailslide`, `xl_curva_esq`
