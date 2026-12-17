# Rede elétrica, escadas e sistemas de Reelo City

> Cérebro do mapa de Reelo City · arquivo 09. Descreve o que EXISTE HOJE na cena do Unity (`ReeloCity.unity`, extraída em 03/12/2026).
> Coordenadas do Unity: x = leste, z = norte, em metros. O jogador nasce em (4; 56,5), na Vila.

## Resumo

Este arquivo cobre o que atravessa a cidade inteira e dá vida ao mapa: a **rede elétrica aérea** (postes de concreto, fios, ramais, linha de
transmissão, subestação — e as rabiolas e tênis presos nos fios, porque a fiação existe para a pipa enroscar), as **escadas** que levam às lajes
(21 escadas de alvenaria, 2 escadas de ferro em zigue-zague, 89 escadas de agarrar na Vila e mais 112 nos outros bairros, 6 escadarias de rua),
os **corrimãos de manobra** (grind), **bicicletas e skates soltos**, os **moradores** com nome e posição, os **pontos do GPS**, o **trânsito**
e os **elevadores das torres** do Centro. Quase tudo que é "ponto de partida" do jogo fica na Vila (spawn, lojas, Digo, Mirante).

## Como chegar

Os sistemas estão espalhados por todos os bairros. Os pontos principais: Vila (escadas, moradores, bikes, lojas — Rua da Vila (prolongada) e
escadaria central em x = 4), Laje Nova (bicicletário e lojas de rodas na Rua da Vareta, pontes do platô), Centro (12 torres com elevador, em volta da
Avenida das Pipas / Avenida Céu Aberto), Arena (corrimãos das arquibancadas e da entrada), linha de transmissão e subestação a nordeste/leste,
fora da Avenida Perimetral.

---

## 1. Rede elétrica — `ReeloCityBairros/RedeEletrica`

Pedido do Eduardo (19/10): "sistema completo ligando a cidade toda". Planta aprovada em 19/10 ("Aprovado a rede eletrica"), montada no Blender
(`cenarios/Mapa Relo City/Rede Eletrica/Rede_Eletrica.blend`, aprovado) e levada ao Unity no mesmo dia ("leva pro unity"). Antes disso só a Vila
(56 postes) e a Laje Nova antiga (41 postes) tinham fio, em duas redes isoladas.

| Parte | Objeto na cena | Como é / onde fica |
|---|---|---|
| Postes | `RedeEletrica/RE_Postes` (prefab `RE_Postes.glb`; 852 postes com versão simplificada `LOD1_T30`, 1.067 luminárias `LuzLED`, 17 `Poste_RE_09xx` acrescentados depois) | Postes de concreto no modelo da Laje Nova com braço e luminária LED; nas avenidas ficam no canteiro central, nas ruas na calçada atrás da guia (vão ≤ 35–38 m). Cobrem todos os bairros e as quadras: pela planta aprovada, ~356 nas avenidas/quadras entre bairros, ~120 no Centro, ~62 no Parque Solto, ~61 na Laje Nova, ~59 na Praça do Vento, ~29 na Arena (Vila e Laje Nova antiga mantêm os postes delas, ligados à rede nova). Cada poste tem cápsula de colisão; as `LuzLED` acendem à noite (`CicloDiaNoite.AcharPostes`). |
| Fios | `RE_Postes`/fiação do glb `RE_Fiacao` + `Fios_RE_0492_0906` (237 vãos `Fios_RE_I11_*` na Vila e nos postes `Poste_rua`) | Média tensão 13,8 kV, baixa tensão (multiplex) e telecom, em catenária (barriga real). 4 alimentadores saindo da subestação: AL-01 Vila/Arena oeste, AL-02 Laje Nova/Centro, AL-03 Parque/Leste, AL-04 Praça/Arena. Regra dos vãos (lote 01–02/12): nunca por dentro da rua nem em diagonal, atravessa a rua só em ângulo reto, telecom a ≥ 4,5 m, não passa em prédio. |
| Ramais | `RE_Ramais` | 620 ramais (≤ 30 m) do poste até a fachada das casas e prédios; transformadores (~91–98) nos postes de carga. |
| Linha de transmissão | `RE_Linha_Transmissao` | Linha de 138 kV com 4 torres de aço treliçado (33 m, isoladores de vidro verde, esferas de sinalização laranja/branca, grade antiescalada e placa de perigo) vindo do morro a leste, de fora do mapa, até o pórtico da subestação. 619 árvores da mata foram tiradas da faixa da linha. |
| Subestação | `RE_Subestacao` | "Subestação Reelo", fora da Perimetral, a nordeste/leste (posição na montagem: (810; 610) em coordenadas do Blender da rede; a planta original propunha (1.072; 236)). Terreno aplainado embaixo dela (`Chao_grama_cidade_subestacao.asset`). Sem descrição detalhada do interior nas fontes. |
| Rabiolas presas | `RE_Rabiolas` | 26 rabiolas de pipa enroscadas nos fios (14 na Vila, 12 na Laje Nova), sempre a ≥ 3,6 m do chão. Aprovadas em 19/10. |
| Tênis no fio | `RE_Tenis` | 4 pares de tênis velhos pendurados pelo cadarço (modelo `worn-out_shoes.glb`): na Rua da Vila (z ≈ 57) e na Rua Baixa / Rua da Vareta da Laje Nova (z ≈ 268). |
| Fiação antiga da Vila | `Bairro_Vila/Vila_Fiacao` (61) | Fios por catenária entre os postes da Vila (BT, 2 de telecom, ramais), refeitos em 02/10. |

- **Postes de energia x postes de luz**: o Eduardo distingue. **Poste de energia** (com cruzeta/fios) tem que ter fio — se faltar, põe-se mais postes de energia e liga-se; **nunca** fiação subterrânea (lei de 30/11: "os fios são justamente pra simular o cenário brasileiro, situações em que o jogador vai enroscar a pipa nos fios"). **Poste de luz** só tem lâmpada. No lote de 02/12 (item 11) os 151 postes de energia de fora da Vila que estavam sem fio ganharam 152 vãos novos e 122 foram levados para a beira da calçada (0,8 m da guia): Praça 34, Arena 35, Parque 26, Centro 27; +1 poste novo `Poste_RE_0916`. Hoje há **0 postes de energia sem fio**.
- **Para que serve no jogo**: a pipa enrosca nos fios (o mapa de obstáculos da pipa `obstaculos_pipa.bytes` tem hoje **1.189 postes e 3.992 fios**); o réu resgata pipa do fio (volta rasgada); iluminação noturna.
- **Fontes**: memórias `pipa-verse-rede-eletrica.md`, `feedback-fios-sempre-aereos.md`; `tools/energia/cidade/rede_nova_APROVADA_2026-10-19.json`, `tools/energia/cidade/gerar_lt_se_blender.py`; `tools/pedidos_2026-12-02/11_poste_calcada/RELATORIO.md` e `CHECKLIST_LOTE_02-12.md`; cena.

## 2. Escadas

Regra do Eduardo (01/10/2026): **todas as lajes têm que ser alcançáveis**, para buscar a pipa que cair em qualquer telhado. Subida de 6 m ou mais =
escada de ferro; menos de 6 m = escada de alvenaria; onde nenhuma cabe = escada de agarrar. Todo degrau novo segue o da escadaria 1461:
**piso 0,27 m, espelho 0,1875 m** (`EscadasLaje.PISO_PADRAO/ESP_PADRAO`), e o jogador usa as animações aprovadas de subir/descer em qualquer escada com esse degrau.

### 2.1 Escadarias de rua da Vila (as 6 grandes)

Ligam os patamares de pedra da Vila (0 → 3 → 6 → 9 → 13 m). Todas sobem para o sul (−z). Dados de `Resources/escadas_novas.json`.

| Id | Pé (x; z) | Base → topo | Largura | Degraus | Corrimãos de grind |
|---|---|---|---|---|---|
| 1461 | (4; 47,8) | 0 → 3 m (rua → patamar do Digo/campinho) | 6 m | 16 | `Corrimao_1461` (2) — é a "Escadaria" do GPS (4; 45) |
| 1462 | (−4; 12,8) | 3 → 6 m (para a Pracinha da Vila) | 6 m | 16 | `Corrimao_1462` (3) |
| 1463 | (60; −9,2) | 3 → 6 m (lado leste) | 5 m | 16 | `Corrimao_1463` (2) |
| 1464 | (−26; −41,2) | 6 → 9 m (oeste) | 5 m | 16 | `Corrimao_1464` (2) |
| 1465 | (60; −41,2) | 6 → 9 m (leste) | 5 m | 16 | `Corrimao_1465` (2) |
| 1466 | (0; −73,2) | 9 → 13 m (sobe ao Mirante) | 6 m | 21 (espelho 0,19) | `Corrimao_1466` (2) |

### 2.2 Escadas de laje — `EscadasLaje/EscadaLaje_2001…2021` (21, todas na Vila)

Escadas externas de **alvenaria maciça até o chão** (sem vão embaixo), degraus com bico de concreto, patamares maciços, **guarda-corpo de ferro**
com colunas a cada ~0,9 m do lado aberto; largura 0,9 m. Cada objeto tem as malhas `alvenaria`, `piso`, `ferro` e um grupo `colisao`. Elas
começam na rua ou na laje de um vizinho mais baixo (a Vila é em degraus) e terminam na laje do prédio indicado. Gerador:
`tools/escadas_laje_blender.py` sobre `tools/escadas_laje_plano.json`.

| Escada | Objeto | Pé da escada (x; z) | Prédio (colisor) | Sobe de → até | Lances | Degraus | Bairro |
|---|---|---|---|---|---|---|---|
| 2001 | `EscadasLaje/EscadaLaje_2001` | (-70,6; 40,2) | Cuboid_322 | 3,0 → 8,8 m | 2 | 30 | Vila |
| 2002 | `EscadasLaje/EscadaLaje_2002` | (74,0; 10,6) | Cuboid_348 | 3,0 → 8,8 m | 2 | 30 | Vila |
| 2003 | `EscadasLaje/EscadaLaje_2003` | (-20,0; 21,9) | Cuboid_408 | 3,0 → 6,0 m | 1 | 15 | Vila |
| 2004 | `EscadasLaje/EscadaLaje_2004` | (-32,7; -0,6) | Cuboid_517 | 6,0 → 9,0 m | 2 | 15 | Vila |
| 2005 | `EscadasLaje/EscadaLaje_2005` | (8,9; -32,5) | Cuboid_606 | 6,0 → 9,0 m | 1 | 15 | Vila |
| 2006 | `EscadasLaje/EscadaLaje_2006` | (-67,8; -20,4) | Cuboid_622 | 6,0 → 9,0 m | 1 | 15 | Vila |
| 2007 | `EscadasLaje/EscadaLaje_2007` | (-76,4; -38,5) | Cuboid_632 | 6,0 → 9,0 m | 2 | 15 | Vila |
| 2008 | `EscadasLaje/EscadaLaje_2008` | (13,0; -31,0) | Cuboid_747 | 6,0 → 9,0 m | 1 | 15 | Vila |
| 2009 | `EscadasLaje/EscadaLaje_2009` | (56,2; -53,1) | Cuboid_792 | 9,0 → 12,0 m | 1 | 15 | Vila |
| 2010 | `EscadasLaje/EscadaLaje_2010` | (3,8; -53,8) | Cuboid_831 | 9,0 → 12,0 m | 1 | 15 | Vila |
| 2011 | `EscadasLaje/EscadaLaje_2011` | (-32,4; -47,6) | Cuboid_853 | 9,0 → 12,0 m | 1 | 15 | Vila |
| 2012 | `EscadasLaje/EscadaLaje_2012` | (42,4; -60,8) | Cuboid_905 | 9,0 → 14,8 m | 2 | 30 | Vila |
| 2013 | `EscadasLaje/EscadaLaje_2013` | (-52,9; -64,5) | Cuboid_961 | 9,0 → 12,0 m | 1 | 15 | Vila |
| 2014 | `EscadasLaje/EscadaLaje_2014` | (-67,8; -59,7) | Cuboid_964 | 9,0 → 12,0 m | 1 | 15 | Vila |
| 2015 | `EscadasLaje/EscadaLaje_2015` | (-24,4; -71,9) | Cuboid_1026 | 9,0 → 12,0 m | 2 | 15 | Vila |
| 2016 | `EscadasLaje/EscadaLaje_2016` | (-66,2; -71,0) | Cuboid_1057 | 9,0 → 14,8 m | 2 | 30 | Vila |
| 2017 | `EscadasLaje/EscadaLaje_2017` | (-81,7; -76,8) | Cuboid_1066 | 9,0 → 12,0 m | 1 | 15 | Vila |
| 2018 | `EscadasLaje/EscadaLaje_2018` | (-57,5; 13,4) | Cuboid_1070 | 3,0 → 5,0 m | 1 | 10 | Vila |
| 2019 | `EscadasLaje/EscadaLaje_2019` | (-57,5; -7,6) | Cuboid_1076 | 6,0 → 7,7 m | 1 | 8 | Vila |
| 2020 | `EscadasLaje/EscadaLaje_2020` | (-57,5; -14,6) | Cuboid_1078 | 6,0 → 8,6 m | 1 | 13 | Vila |
| 2021 | `EscadasLaje/EscadaLaje_2021` | (-65,0; -62,5) | Cuboid_1090 | 9,0 → 13,9 m | 2 | 26 | Vila |

### 2.3 Escadas de ferro — `EscadasFerro/EscadaFerro_3001` e `_3002` (2, na Vila)

Escadas de emergência em **zigue-zague** encostadas na parede, com patamares, guarda-corpo de balaústres e colunas (pedido de 30/09, item 5),
6 lances cada, largura 0,9 m. Gerador: `tools/escadas_ferro_blender.py` sobre `tools/escadas_ferro_plano.json`.

| Escada | Objeto | Posição (x; z) | Prédio | Sobe de → até | Lances | Bairro |
|---|---|---|---|---|---|---|
| 3001 | `EscadasFerro/EscadaFerro_3001` | (-29,1; 34,1) | Cuboid_286 | 3,0 → 11,6 m | 6 | Vila |
| 3002 | `EscadasFerro/EscadaFerro_3002` | (79,6; -72,5) | Cuboid_972 | 9,0 → 17,6 m | 6 | Vila |

### 2.4 Escadas de agarrar — `EscadasMao` e `escadas_mao.json`

Escada de vergalhão rente à parede (laterais a ±0,22 m, degrau a cada 0,25 m, afastada 0,18 m da parede), no vão entre janelas, com um vão de
0,9 m aberto na mureta do terraço (`VaoMureta`) onde ela chega. O jogador sobe com a animação de subir escada de mão.

- **Na cena** (`EscadasMao`): 89 escadas `EscadaMao_4001…4089` e 81 `VaoMureta_*`, todas na **Vila**. Dados de interação em `Resources/escadas_mao.json` (201 escadas no total).
- **Vila (ids 4001–4089)**, agrupadas pela altura do pé (chão do patamar) — id, posição (x; z) e altura do topo:

- **Pé a 0 m** (9 escadas): 4080 (20,0; 48,5)→5,8 m, 4081 (9,0; 48,5)→5,8 m, 4082 (78,6; 51,8)→5,8 m, 4083 (53,6; 54,5)→5,8 m, 4084 (-22,9; 54,6)→5,8 m, 4085 (-67,7; 52,1)→5,8 m, 4086 (-1,0; 48,0)→3,0 m, 4087 (55,4; 51,7)→3,0 m, 4088 (-69,8; 52,9)→3,0 m.
- **Pé a 3 m** (23 escadas): 4051 (54,7; 36,1)→11,6 m, 4052 (31,2; 36,5)→11,6 m, 4053 (-37,4; 35,1)→11,6 m, 4054 (-52,3; 40,5)→11,6 m, 4055 (26,0; 40,5)→11,6 m, 4056 (79,7; 4,5)→11,6 m, 4057 (69,6; -1,0)→11,6 m, 4058 (56,4; -1,3)→11,6 m, 4059 (-14,3; 28,4)→11,6 m, 4060 (-26,8; 29,8)→11,6 m, 4061 (-47,1; 28,9)→11,6 m, 4068 (48,9; 35,7)→8,8 m, 4069 (15,0; 40,5)→8,8 m, 4070 (78,2; 28,7)→8,8 m, 4071 (78,4; -4,9)→8,8 m, 4072 (70,2; -5,4)→8,8 m, 4073 (-23,2; 12,3)→8,8 m, 4074 (-40,2; 12,4)→8,8 m, 4075 (-53,2; 11,8)→8,8 m, 4076 (-69,4; 16,4)→8,8 m, 4077 (-11,9; 41,5)→6,0 m, 4078 (-42,4; 16,4)→6,0 m, 4079 (-69,1; 28,6)→6,0 m.
- **Pé a 6 m** (24 escadas): 4026 (-78,2; -0,6)→14,6 m, 4027 (-13,2; 5,2)→14,6 m, 4028 (-24,3; 4,9)→14,6 m, 4029 (10,0; -12,4)→14,6 m, 4030 (-48,0; -26,6)→14,6 m, 4031 (-68,3; -8,0)→14,6 m, 4032 (79,3; -25,2)→14,6 m, 4033 (57,1; -30,8)→14,6 m, 4041 (9,8; 4,7)→11,8 m, 4042 (10,0; -21,1)→11,8 m, 4043 (-48,0; -30,4)→11,8 m, 4044 (-12,7; -5,5)→11,8 m, 4045 (-2,0; -38,8)→11,8 m, 4046 (-75,8; -21,2)→11,8 m, 4047 (55,7; -14,9)→11,8 m, 4048 (31,7; -15,1)→11,8 m, 4049 (62,4; -31,5)→11,8 m, 4050 (65,9; -41,2)→11,8 m, 4062 (79,5; -15,1)→9,0 m, 4063 (67,5; -19,8)→9,0 m, 4064 (13,3; -19,7)→9,0 m, 4065 (30,7; -25,3)→9,0 m, 4066 (55,7; -37,1)→9,0 m, 4067 (47,6; -37,0)→9,0 m.
- **Pé a 9 m** (29 escadas): 4003 (-81,2; -50,6)→17,6 m, 4004 (20,9; -52,8)→17,6 m, 4005 (-40,4; -47,8)→17,6 m, 4006 (16,5; -66,1)→17,6 m, 4007 (63,9; -70,9)→17,6 m, 4008 (57,5; -76,0)→17,6 m, 4009 (-7,0; -71,2)→17,6 m, 4010 (-26,0; -71,1)→17,6 m, 4013 (78,9; -47,1)→14,8 m, 4014 (66,3; -53,0)→14,8 m, 4015 (13,3; -48,0)→14,8 m, 4016 (65,2; -64,2)→14,8 m, 4017 (60,1; -64,9)→14,8 m, 4018 (14,6; -58,9)→14,8 m, 4019 (-20,3; -66,1)→14,8 m, 4020 (-32,9; -64,5)→14,8 m, 4021 (-75,6; -59,3)→14,8 m, 4022 (30,4; -70,6)→14,8 m, 4023 (-14,5; -76,1)→14,8 m, 4024 (-33,8; -75,8)→14,8 m, 4025 (-68,0; -70,5)→14,8 m, 4034 (45,5; -51,3)→12,0 m, 4035 (7,6; -52,0)→12,0 m, 4036 (-6,9; -59,1)→12,0 m, 4037 (-28,0; -65,0)→12,0 m, 4038 (-40,5; -65,8)→12,0 m, 4039 (49,7; -71,3)→12,0 m, 4040 (16,1; -70,9)→12,0 m, 4089 (-11,4; -52,4)→17,6 m.
- **Pé a 13 m** (4 escadas): 4001 (27,4; -85,0)→18,8 m, 4002 (-16,8; -80,4)→18,8 m, 4011 (38,3; -79,9)→16,0 m, 4012 (25,8; -79,7)→16,0 m.

- **Outros bairros (ids 5001+)**: 112 escadas de agarrar nos prédios — Parque Solto 40, Praça do Vento 36, entre bairros 29, Arena 7 (as do Parque Solto foram feitas no gerador do parque: nos fundos de cada prédio). As 111 escadas que existiam no **Centro** foram **retiradas** em 09/10 (lá se sobe pelos elevadores das torres).

- **Fontes**: `PipaVerse-Unity63/Assets/PipaVerse/Resources/escadas_novas.json`, `escadas_mao.json`; `tools/escadas_laje_plano.json`, `tools/escadas_ferro_plano.json`; memórias `pipa-verse-escadas-predios.md`, `pipa-verse-parque-solto.md`, `pipa-verse-elevadores-torres.md`; cena.

## 3. Corrimãos de manobra — `Grind_Cidade` (94 peças)

Trilhos invisíveis de grind colados nos corrimãos de verdade, para manobras de skate/BMX. A maioria fica na **Arena** (arquibancadas, entrada,
plataformas), nas **escadarias da Vila** e nas **pontes do platô de 19,4 m da Laje Nova**.

| Bairro | Grupo de corrimãos | Peças | Exemplo de posição (x; z), altura |
|---|---|---|---|
| Arena | `Apoio` | 2 | (465,7; -12,8), y = 2,2 m |
| Arena | `Arquibancada_Dir` | 8 | (440,4; 8,1), y = 4,7 m |
| Arena | `Arquibancada_Esq` | 8 | (357,2; 117,8), y = 4,3 m |
| Arena | `Entrada_Escadaria` | 12 | (373,0; -56,2), y = 2,2 m |
| Arena | `Entrada_Norte` | 8 | (360,6; 149,3), y = 2,2 m |
| Arena | `Patio` | 2 | (276,3; -12,8), y = 2,2 m |
| Arena | `Plataforma_Frente` | 8 | (382,2; 8,5), y = 5,0 m |
| Arena | `Plataforma_Fundo` | 8 | (381,5; 91,5), y = 5,2 m |
| Centro | `Corrimao` | 2 | (430,6; 485,8), y = 2,7 m |
| Centro | `Corrimao.001` | 2 | (244,7; 240,7), y = 6,0 m |
| Centro | `Corrimao.002` | 2 | (431,3; 321,2), y = 2,7 m |
| Centro | `Corrimao.004` | 2 | (436,0; 442,5), y = 2,7 m |
| Centro | `Corrimao.006` | 2 | (400,4; 360,1), y = 2,7 m |
| Centro | `Corrimao.007` | 2 | (487,9; 445,6), y = 3,0 m |
| Laje Nova | `Passarela_B4_B5` | 3 | (24,9; 383,1), y = 19,4 m |
| Laje Nova | `Ponte_B2_B3` | 3 | (-2,5; 381,4), y = 19,4 m |
| Laje Nova | `Ponte_B5_B6` | 2 | (43,5; 380,2), y = 19,4 m |
| Laje Nova | `Ponte_Laje_B1` | 2 | (-44,3; 382,5), y = 19,4 m |
| Praça do Vento | `Skate_corrimao_reto` | 1 | (676,0; 80,5), y = 0,5 m |
| Vila | `Corrimao_1461` | 2 | (6,9; 45,3), y = 2,6 m |
| Vila | `Corrimao_1462` | 3 | (-1,1; 10,3), y = 5,6 m |
| Vila | `Corrimao_1463` | 2 | (57,6; -11,7), y = 5,6 m |
| Vila | `Corrimao_1464` | 2 | (-23,6; -43,7), y = 8,6 m |
| Vila | `Corrimao_1465` | 2 | (62,5; -43,7), y = 8,6 m |
| Vila | `Corrimao_1466` | 2 | (3,0; -76,6), y = 12,1 m |
| entre bairros | `Corrimao.003` | 2 | (516,5; 295,4), y = 6,0 m |

As pistas de skate (Vila (72; −92), Laje Nova (−74; 231), Centro (419; 377)) têm cada uma seu próprio grupo `Grind` com 14 trilhos
(`Lojas_Rodas/PF_pista_skate_*`), e a pista da Praça do Vento tem o corrimão reto (676; 80,5).

## 4. Bicicletas e skates soltos

- **Bicicletas** (`Bicicletas`, 8 BMX — azul, lilás, preta, vermelha; montar/descer na tecla E): `BMX_Azul_bicicletario_laje_1` (-97,5; 268,8) y = 0,4; `BMX_Azul_inicio` (-28,0; -20,0) y = 6,0; `BMX_Lilas_bicicletario_laje_3` (-89,2; 268,8) y = 0,4; `BMX_Lilas_campinho` (-35,6; 9,4) y = 3,0; `BMX_Preta_bicicletario_laje_4` (-87,3; 268,8) y = 0,4; `BMX_Preta_mirante` (2,0; -88,0) y = 13,0; `BMX_Vermelha_bicicletario_laje_2` (-99,5; 268,8) y = 0,4; `BMX_Vermelha_oficina` (9,0; 56,5) y = 0,1.
  - Resumo: 4 na Vila (início no patamar de 6 m, campinho, Mirante e na frente da oficina) e 4 no **bicicletário da Laje Nova** em z = 268,8.
- **Skates** (`Skates`, 3): `Skate_BMX_Azul_inicio` (-30,4; -19,1) y = 6,1; `Skate_BMX_Lilas_campinho` (-32,4; 9,2) y = 3,1; `Skate_BMX_Vermelha_oficina` (9,2; 59,0) y = 0,1 — ao lado das BMX do início, do campinho e da oficina.
- **Lojas de rodas** (`Lojas_Rodas`, aprovadas em 17/10): Reelo Bikes (verde/amarelo, BMX penduradas, oficina) e Reelo Skate (roxo/amarelo, parede de shapes) em três lugares — Vila (bikes (−56; 55,3), skate (72,5; 54,5)), Laje Nova (bikes (−91,5; 271), skate (−73,5; 270,9)) e Centro (bikes (357; 343,3), skate (357; 358,1)) — cada uma com o vendedor "Seu Carlos" no balcão. Vendem peças e manobras.
- **Fontes**: cena; memórias `pipa-verse-bikes.md`, `pipa-verse-bicicletaria-skate.md`, `pipa-verse-esportes-rodas.md`.

## 5. Moradores (NPCs)

### 5.1 Moradores fixos na cena — `Moradores` (25)

Todos são avatares Genies (só o Digo tem modelo próprio). Cada objeto tem o componente de vida/agenda; o filho é o modelo.

| Morador (nome do objeto) | Modelo | Posição (x; z), altura | Bairro |
|---|---|---|---|
| Vendedor da Reelo Bikes Centro | seu_carlos | (353,6; 340,1), y = 0,1 | Centro |
| Vendedor da Reelo Skate Centro | seu_carlos | (353,6; 354,9), y = 0,1 | Centro |
| Vendedor da Reelo Bikes Laje | seu_carlos | (-94,7; 274,5), y = 0,2 | Laje Nova |
| Vendedor da Reelo Skate Laje | seu_carlos | (-76,7; 274,4), y = 0,2 | Laje Nova |
| Criança na amarelinha 1 | menino_1 | (31,0; 26,0), y = 3,0 | Vila |
| Criança na amarelinha 2 | menina_1 | (27,5; 26,5), y = 3,0 | Vila |
| Malandro da praça | malandro | (-40,0; -20,0), y = 6,0 | Vila |
| Moça no mirante | menina_3 | (-3,0; -90,0), y = 13,0 | Vila |
| Passeante da praça | tia_marcia | (-12,0; -16,0), y = 6,0 | Vila |
| Seu Zé (idoso) | seu_ze | (-40,0; 69,0), y = 0,0 | Vila |
| Adolescente do campinho | menino_2 | (54,0; 25,6), y = 3,0 | Vila |
| Adolescente no topo da escadaria | menino_4 | (-2,5; 41,0), y = 3,0 | Vila |
| Digo | digo_novo | (8,0; 31,0), y = 3,0 | Vila |
| Dono da oficina (ao telefone) | mecanico | (-8,0; 56,8), y = 0,0 | Vila |
| Gari varrendo | noiado | (-32,0; -24,0), y = 6,0 | Vila |
| Jovem descolado | menino_6 | (45,0; 73,0), y = 0,0 | Vila |
| Morador sentado | menino_3 | (-8,0; -27,0), y = 6,0 | Vila |
| Moradora alegre | dona_lucia | (9,0; 38,5), y = 3,0 | Vila |
| Pedestre apressado | rapaz | (60,0; 64,5), y = 0,0 | Vila |
| Rapaz bebendo refrigerante | menino_5 | (-21,0; -13,5), y = 6,0 | Vila |
| Rival | menino_6 | (-36,0; -32,0), y = 6,0 | Vila |
| Vendedor da Reelo Bikes Vila | seu_carlos | (-52,8; 51,9), y = 0,2 | Vila |
| Vendedor da Reelo Skate Vila | seu_carlos | (75,8; 51,1), y = 0,2 | Vila |
| Vendedor da loja de pipas | seu_carlos | (25,0; 56,6), y = 0,0 | Vila |
| Vendedora da loja de roupas | dona_da_venda | (14,0; 56,6), y = 0,0 | Vila |

Notas: o objeto `Digo_antigo_desligado_digo2` está INATIVO (o Digo atual é `digo_novo`, adulto desde 20/10). "Gari varrendo" usa o modelo `noiado` e
o "Malandro da praça" o modelo `malandro`. Os seis vendedores das lojas de rodas usam o modelo `seu_carlos`.

### 5.2 Pontos de gente da Arena e da Praça do Vento — `PovoarArena`

`Ponto_Menina com o cachorro (Praça do Vento)` (766,0; 23,3); `Ponto_Moço com o cachorro (Praça do Vento)` (736,0; 30,3); `Ponto_Senhor com o cachorro (Praça do Vento)` (748,4; 13,6); `Piquenique_2` (768,2; 47,3); `Piquenique_3` (742,9; 53,4); `Ponto_Criança no chafariz 1` (438,1; -11,3); `Ponto_Criança no chafariz 2` (436,4; -10,9); `Ponto_Criança no chafariz 3` (435,9; -12,7); `Ponto_Criança no chafariz 4` (437,6; -13,1); `Ponto_Freguês da barraca 1 (Arena)` (434,6; -23,3); `Ponto_Freguês da barraca 3 (Arena)` (443,3; -8,4); `Barraca_arena_1_cachorro_quente` (432,7; -28,0); `Barraca_arena_2_bebidas` (450,4; -15,1); `Barraca_arena_3_conserto_pipa` (449,5; -6,2); `Chafariz_chao` (437,0; -12,0); `Piquenique_1` (423,2; -22,7); `Ponto_Menino com o cachorro (Arena)` (426,4; -11,9); `Ponto_Moradora com o cachorro (Arena)` (433,1; -0,8); `Ponto_Vendedor da barraca 1 (Arena)` (431,6; -32,2); `Ponto_Vendedor da barraca 3 (Arena)` (454,4; -3,9); `Ponto_Vendedora da barraca 2 (Arena)` (454,4; -16,0).
(Chafariz de chão da Arena em (437; −12) com 4 crianças; 3 barracas — cachorro-quente, bebidas, conserto de pipa — com vendedores e fregueses; piqueniques; donos passeando com cachorro.)

### 5.3 População da cidade (código)

- **Fichas de moradores** (`Resources/Npcs/fichas.json`, 94 fichas feitas à mão, com personalidade: sociabilidade, simpatia, paciência, coragem, curiosidade, energia, e falas de cumprimento, conversa, reclamar, xingar, ameaçar, pipa, bike). Lista slug = apelido: vendedor_da_loja_de_pipas=Seu Carlos; vendedora_da_loja_de_roupas=Dona da venda; dono_da_oficina__ao_telefone=Mecânico; moradora_alegre=Dona Lúcia; seu_ze__idoso=Seu Zé; pedestre_apressado=Rapaz; jovem_descolado=Menino 6; adolescente_no_topo_da_escadaria=Menino 4; crianca_na_amarelinha_1=Menino 1; crianca_na_amarelinha_2=Menina 1; adolescente_do_campinho=Menino 2; passeante_da_praca=Tia Márcia; malandro_da_praca=Malandro da vila; gari_varrendo=Gari; rapaz_bebendo_refrigerante=Menino 5; morador_sentado=Menino 3; moca_no_mirante=Menina 3; empinadora_menina_2=Menina 2; morador_da_cidade_01=Bia; morador_da_cidade_02=Wesley; morador_da_cidade_03=Rosângela; morador_da_cidade_04=Anderson; morador_da_cidade_05=Kauã; morador_da_cidade_06=Daiane; morador_da_cidade_07=Vera; morador_da_cidade_08=Ketlen; morador_da_cidade_09=Seu Jorge; morador_da_cidade_10=Diego; morador_da_cidade_11=Luan; morador_da_cidade_12=Priscila; morador_da_cidade_13=Yasmin; morador_da_cidade_14=Dona Cida; morador_da_cidade_15=Lara; morador_da_cidade_16=Rodrigo; morador_da_cidade_17=Sofia; morador_da_cidade_18=Manu; morador_da_cidade_19=Felipe; morador_da_cidade_20=Marcão; morador_da_cidade_21=Renan; morador_da_cidade_22=Davi; morador_da_cidade_23=Sr. Almeida; morador_da_cidade_24=Gabriel; morador_da_cidade_25=Caio; morador_da_cidade_26=Dona Neide; morador_da_cidade_27=Júlia; morador_da_cidade_28=Isabela; morador_da_cidade_29=Dona Lourdes; morador_da_cidade_30=Tati; morador_da_cidade_31=Pedrinho; morador_da_cidade_32=Seu Antônio; morador_da_cidade_33=Nicole; morador_da_cidade_34=Clara; morador_da_cidade_35=Thiago; morador_da_cidade_36=Edson; morador_da_cidade_37=Kelly; morador_da_cidade_38=Juninho; morador_da_cidade_39=Beto; morador_da_cidade_40=Bia; morador_da_cidade_41=Kauã; morador_da_cidade_42=Vó Zezé; morador_da_cidade_43=Pablo; morador_da_cidade_44=Dona Zilda; morador_da_cidade_45=Gui; morador_da_cidade_46=Seu Valdir; morador_da_cidade_47=Dudu; morador_da_cidade_48=Lucas; morador_da_cidade_49=Mel; morador_da_cidade_50=Enzo; morador_da_cidade_51=Ryan; morador_da_cidade_52=Dona Rita; morador_da_cidade_53=Dona Margarida; morador_da_cidade_54=Patrícia; morador_da_cidade_55=Lara; morador_da_cidade_56=Bruna; morador_da_cidade_57=Camila; morador_da_cidade_58=Jairo; morador_da_cidade_59=Pedro; morador_da_cidade_60=Dona Glória; morador_da_cidade_61=Rogério; morador_da_cidade_62=Fábio; morador_da_cidade_63=Leandro; morador_da_cidade_64=Maurício; morador_da_cidade_65=Yasmin; morador_da_cidade_66=Raimundo; morador_da_cidade_67=Dona Helena; morador_da_cidade_68=Vanessa; morador_da_cidade_69=Théo; morador_da_cidade_70=Dona Iracema; morador_da_cidade_71=Rafa; morador_da_cidade_72=Miguel; morador_da_cidade_73=Arthur; morador_da_cidade_74=Diego; morador_da_cidade_75=Laís; morador_da_cidade_76=Graça.
- **VidaNpc / AgendaNpc / NavegacaoNpc**: moradores cumprimentam, chamam, conversam (jogador parado de frente a < 2,2 m; tecla Q fala com quem está perto), reclamam, xingam, ameaçam, revidam (só adultos corajosos) ou fogem; agenda por idade: sentar nos 55 bancos (110 lugares), olhar 35 vitrines, ir às 25 barracas, entrar em casa por 262 portas de térreo, brincar, passear. À noite vão para casa.
- **Empinadores** (`Missao.cs`): 20 a 30 crianças empinando em cada lugar de pipa — Praça do Vento, Pracinha da Vila, Arena e Laje Nova — e mais 10 soltos por bairro nas ruas da Vila, Laje Nova e praças (nunca no asfalto ou na água, com céu aberto).
- **Multidão** (`MultidaoCidade.cs`): até 5 mil pedestres simulados nas calçadas (Centro 3× mais cheio), que viram Genies completos a < 55 m; as cópias leves de longe estão desligadas.
- **Fontes**: cena; `Resources/Npcs/fichas.json`; `Mundo/reelo_city.json`; memórias `pipa-verse-npcs-vida.md`, `pipa-verse-multidao.md`, `pipa-verse-empinadores-lotados.md`, `pipa-verse-digo-adulto.md`.

## 6. Pontos do mapa e do GPS

- **Pontos da cena** (`Pontos`, usados pelo código e missões): `beco` (16,5; 34,0); `campinho` (37,0; 8,0); `digo` (8,0; 31,0); `lojaPipas` (25,0; 56,5); `lojaRoupas` (14,0; 56,5); `loja_bikes_centro` (357,0; 343,3); `loja_bikes_laje` (-91,5; 271,0); `loja_bikes_vila` (-56,0; 55,3); `loja_skate_centro` (357,0; 358,1); `loja_skate_laje` (-73,5; 270,9); `loja_skate_vila` (72,5; 54,5); `mirante` (0,0; -88,0); `oficina` (-7,0; 56,5); `pista_skate_centro` (419,0; 377,0); `pista_skate_laje` (-74,0; 231,0); `pista_skate_vila` (72,0; -92,0); `praca` (-26,0; -26,0); `spawn` (4,0; 56,5); `windsock` (-42,0; -36,0).
- **`Pontos/Pois`** (11 marcadores da Vila): `beco · Beco` (16,5; 34,0); `campinho · Campinho` (37,0; 8,0); `digo · Digo` (8,0; 31,0); `entrada · Entrada` (4,0; 66,0); `escadaria · Escadaria` (4,0; 45,0); `lajes · Atalho de lajes` (-62,0; 0,0); `loja_pipas · Loja de pipas` (25,0; 56,5); `loja_roupas · Loja de roupas` (14,0; 56,5); `mirante · Mirante` (0,0; -88,0); `oficina · Oficina` (-7,0; 56,5); `praca · Praça do Vento` (-26,0; -26,0). (Atenção: o marcador `praca · Praça do Vento` em (−26; −26) é a **Pracinha da Vila**, no patamar de 6 m — nome antigo do protótipo.)
- **Lugares do mapa M / minimapa** (`Mundo/reelo_city.json` → `pois`, com ícone por tipo: bairro roxo, loja laranja, lazer verde, ponto azul, pessoa rosa). O GPS (`GpsMapa.cs` + `RotaRuas.cs`) traça rota de verdade pelas ruas (grafo do trânsito + NavMesh nas vielas) e recalcula se o jogador sair 18 m da rota. Posições já em coordenadas do Unity (o arquivo guarda x com sinal trocado):

| id | Nome no mapa | Tipo | Posição (x; z) |
|---|---|---|---|
| vila | Vila | bairro | (4,0; 66,0) |
| arena | Arena Reelo (portão norte) | bairro | (371,0; 147,0) |
| centro | Centro Reelo | bairro | (371,0; 371,0) |
| laje_nova | Laje Nova | bairro | (-9,0; 282,0) |
| parque | Parque Solto (portão) | bairro | (812,0; 256,0) |
| praca_vento | Praça do Vento (Campão) | bairro | (775,0; 36,0) |
| loja_pipas | Reelo Pipas | loja | (25,0; 56,5) |
| loja_roupas | Reelo Wear | loja | (14,0; 56,5) |
| barbearia | Barbearia da Quebrada | loja | (38,7; 56,5) |
| oficina | Oficina do Tião | loja | (-7,0; 56,5) |
| conserto_pipa | Conserto de pipa | loja | (907,0; 22,0) |
| praca | Pracinha da Vila | lazer | (-26,0; -26,0) |
| campinho | Campinho | lazer | (37,0; 8,0) |
| mirante | Mirante | lazer | (0,0; -88,0) |
| lago | Lago da cidade | lazer | (-95,0; -236,0) |
| festival | Pátio do Festival | lazer | (23,6; 331,0) |
| palco | Palco do Parque | lazer | (679,0; 416,0) |
| lago_parque | Lago do Parque | lazer | (876,0; 276,0) |
| skate | Pista de skate | lazer | (665,0; 95,0) |
| basquete | Quadra de basquete | lazer | (881,0; 98,0) |
| estatua | Estátua do Digo | ponto | (401,0; -33,0) |
| torre_T1 | Torre T1 (elevador) | ponto | (319,2; 467,1) |
| torre_T2 | Torre T2 (elevador) | ponto | (262,3; 456,8) |
| torre_T3 | Torre T3 (a mais alta · elevador) | ponto | (413,9; 480,6) |
| torre_T4 | Torre T4 (elevador) | ponto | (464,8; 451,8) |
| torre_T5 | Torre T5 (elevador) | ponto | (380,4; 445,6) |
| torre_T6 | Torre T6 (elevador) | ponto | (284,2; 362,8) |
| torre_T7 | Torre T7 (elevador) | ponto | (314,6; 356,6) |
| torre_T8 | Torre T8 (elevador) | ponto | (449,3; 361,2) |
| torre_T9 | Torre T9 (elevador) | ponto | (497,4; 354,6) |
| torre_T10 | Torre T10 (elevador) | ponto | (449,3; 272,4) |
| torre_T11 | Torre T11 (elevador) | ponto | (361,4; 291,9) |
| torre_T12 | Torre T12 (elevador) | ponto | (397,3; 332,6) |
| hall_fama | Hall da Fama | ponto | (765,0; 110,0) |
| inscricao | Inscrição do campeonato | ponto | (791,0; 94,0) |
| beco | Beco | ponto | (16,5; 34,0) |
| escadaria | Escadaria | ponto | (4,0; 45,0) |
| lajes | Atalho de lajes | ponto | (-62,0; 0,0) |
| digo | Digo | pessoa | (8,0; 31,0) |

## 7. Carros e trânsito

- **Script**: `Scripts/Trafego/TrafegoCidade.cs` + `VeiculoRodas.cs` (rodas giram pela distância, esterço Ackermann) + `Semaforos.cs` + motoristas. Rotas: `Resources/Trafego/rotas_cidade.json` (cidade) e `rotas_laje_nova.json` (Laje Nova, inclusive a rampa em S de mão única); rede de faixas `rede_trafego.json` (ver arquivo 07).
- **Quantidade**: até **200 veículos** de dia (grade espacial, carros longe decidem menos vezes); à noite cai para ~24. A Vila não tem rotas internas (miolo de pedra); os carros passam na Rua da Vila (prolongada) e em volta.
- **Frota** (todos fictícios, sem marca — trocados em 16/10 por direito autoral; placas brancas e emblema cromado de pipa; modelos grátis do Sketchfab, CC-BY): Fusca, Chevette, Kia (SUV), Ônibus, Sedan86, Sedan94, Compacto67, Hatch95, Furgao92, Perua68, Picape89, CaminhaoBau, **CaminhaoGas** (com botijões) e **Viatura** (pintura de PM paulista, prefixo fictício RC-042; polícia só aparece no fim). Prefabs em `Resources/Trafego/Veiculos/`. Carros estacionados: `Povoamento/Carros` (13 prefabs novos).
- **Motoristas**: só Chevette e Ônibus têm motorista visível (avatar Genies dirigindo, freando, trocando marcha); os outros têm vidro escuro. Pool de 24 avatares entregue aos carros mais perto.
- **Comportamento**: param no semáforo (12 s verde / 3 s amarelo / 1,5 s vermelho total) e na faixa; carros sólidos com desvio; param para gente; desviam devagar e atropelam só em velocidade (≥ 2 m/s). Ônibus evitam rotatórias.
- **Fontes**: memórias `pipa-verse-carros-trafego.md`, `pipa-verse-carros-sem-marca.md`, `pipa-verse-motorista.md`, `pipa-verse-multidao.md`, `pipa-verse-dia-noite.md`; pasta `Resources/Trafego/Veiculos`.

## 8. Elevadores das torres do Centro — `Bairro_Centro/Elevadores_Torres`

- **12 elevadores** (`Elevador_T1…T12`), um em cada torre grande do Centro; cada um tem a torre alterada (`SM_Torre_Tn`), luzes da recepção (3) e da cabine (térreo e topo). Aprovados no Blender em 09/10 e integrados no mesmo dia.
- **Como é**: entrada de vidro como as lojas → **recepção** (sofá e balcão vazado — modelos do Eduardo) → **elevador** com cabine fechada (modelo "Elevators inner" do Eduardo), botoeira de inox à direita da porta (↑ térreo / ↓ topo), portas que abrem em 2 s; só para no **térreo e no topo** (teleporte com a porta fechada). A T8 (redonda) tem volume de entrada saliente e saída no tambor da cúpula.
- **Como usar**: E chama, E sobe, E desce (`Scripts/Centro/ElevadorTorre.cs`). A missão 2 usa o elevador da **T3** (a mais alta), com a pipa presa no topo em (408; 454,6) a 100 m.
- **Posições das torres** (ícones `torre_Tn` no mapa, pontos do GPS): T1 (319,2; 467,1), T2 (262,3; 456,8), T3 (413,9; 480,7), T4 (464,8; 451,8), T5 (380,4; 445,6), T6 (284,2; 362,8), T7 (314,6; 356,6), T8 (449,3; 361,2), T9 (497,4; 354,6), T10 (449,3; 272,5), T11 (361,4; 291,9), T12 (397,3; 332,6). Nomes dos objetos das torres na cena: `Torre_T1_NO_torre_bege`, `T2_NO_torre_vidro_media`, `T3_NE_torre_vidro_escura`, `T4_NE_torre_jardim`, `T5_NE_torre_baixa`, `T6_SO_torre_bulevar`, `T7_SO_torre_azul`, `T8_SE_torre_redonda`, `T9_SE_torre_escura`, `T10_SE_torre_bege_sul`, `T11_SO_torre_leste`, `T12_SE_torre_av`. (Descrição das torres: ver o arquivo do Centro.)
- **Fontes**: memória `pipa-verse-elevadores-torres.md`; cena; `Mundo/reelo_city.json`.

## Fontes consultadas

- C:\Users\USURIO~2\AppData\Local\Temp\claude\9755f735e9a4ba49\d65b26cd-65d9-4517-8167-c597bfb7a556\scratchpad\mapa\cena.json e arvore.txt (cena atual)
- D:\Pipa Verse\Pipa-Verse\PipaVerse-Unity63\Assets\PipaVerse\Resources\escadas_novas.json
- D:\Pipa Verse\Pipa-Verse\PipaVerse-Unity63\Assets\PipaVerse\Resources\escadas_mao.json
- D:\Pipa Verse\Pipa-Verse\tools\escadas_laje_plano.json e escadas_laje_blender.py
- D:\Pipa Verse\Pipa-Verse\tools\escadas_ferro_plano.json e escadas_ferro_blender.py
- D:\Pipa Verse\Pipa-Verse\tools\energia\cidade\rede_nova_APROVADA_2026-10-19.json e gerar_lt_se_blender.py
- D:\Pipa Verse\Pipa-Verse\tools\pedidos_2026-12-02\11_poste_calcada\RELATORIO.md e ..\CHECKLIST_LOTE_02-12.md
- D:\Pipa Verse\Pipa-Verse\PipaVerse-Unity63\Assets\PipaVerse\Mundo\reelo_city.json (pois, moradores do protótipo)
- D:\Pipa Verse\Pipa-Verse\PipaVerse-Unity63\Assets\PipaVerse\Resources\Npcs\fichas.json
- D:\Pipa Verse\Pipa-Verse\PipaVerse-Unity63\Assets\PipaVerse\Resources\Trafego\ (rede_trafego.json, Veiculos)
- C:\Users\Usuário\.claude\projects\D--Pipa-Verse-Pipa-Verse\memory\pipa-verse-rede-eletrica.md
- C:\Users\Usuário\.claude\projects\D--Pipa-Verse-Pipa-Verse\memory\feedback-fios-sempre-aereos.md
- C:\Users\Usuário\.claude\projects\D--Pipa-Verse-Pipa-Verse\memory\pipa-verse-escadas-predios.md
- C:\Users\Usuário\.claude\projects\D--Pipa-Verse-Pipa-Verse\memory\pipa-verse-parque-solto.md
- C:\Users\Usuário\.claude\projects\D--Pipa-Verse-Pipa-Verse\memory\pipa-verse-elevadores-torres.md
- C:\Users\Usuário\.claude\projects\D--Pipa-Verse-Pipa-Verse\memory\pipa-verse-npcs-vida.md
- C:\Users\Usuário\.claude\projects\D--Pipa-Verse-Pipa-Verse\memory\pipa-verse-multidao.md
- C:\Users\Usuário\.claude\projects\D--Pipa-Verse-Pipa-Verse\memory\pipa-verse-empinadores-lotados.md
- C:\Users\Usuário\.claude\projects\D--Pipa-Verse-Pipa-Verse\memory\pipa-verse-mapa-gps.md
- C:\Users\Usuário\.claude\projects\D--Pipa-Verse-Pipa-Verse\memory\pipa-verse-carros-trafego.md
- C:\Users\Usuário\.claude\projects\D--Pipa-Verse-Pipa-Verse\memory\pipa-verse-carros-sem-marca.md
- C:\Users\Usuário\.claude\projects\D--Pipa-Verse-Pipa-Verse\memory\pipa-verse-motorista.md
- C:\Users\Usuário\.claude\projects\D--Pipa-Verse-Pipa-Verse\memory\pipa-verse-bikes.md
- C:\Users\Usuário\.claude\projects\D--Pipa-Verse-Pipa-Verse\memory\pipa-verse-bicicletaria-skate.md
- C:\Users\Usuário\.claude\projects\D--Pipa-Verse-Pipa-Verse\memory\pipa-verse-dia-noite.md
