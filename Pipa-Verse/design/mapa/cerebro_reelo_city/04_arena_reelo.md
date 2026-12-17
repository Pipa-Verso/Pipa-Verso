# Arena Reelo (Bairro_Arena)

> Cérebro do mapa de Reelo City · bairro 04 · estado da cena `ReeloCity.unity` lida do disco em 03/12/2026.
> Coordenadas Unity: x = leste, z = norte, y = altura, em metros. "Local" = coordenadas do gerador do Blender
> (`tools/arena`), com **Unity x = 371 + X local, z = 49 + Y local**.

## Resumo

A Arena Reelo é o estádio de pipa da cidade. Fica a leste da Vila, ao sul do Centro e a oeste da Praça do Vento. O centro do
gramado está em **(371, 49)**. Tudo fica num grande complexo cercado por uma rua em anel. O estádio é uma **plataforma maciça
3,15 m acima da rua**: em cima dela ficam o gramado oval, o passeio em volta, duas arquibancadas curvas com cobertura de ripas
de madeira e duas plataformas octogonais de lançamento ("duelo"). Na frente, ao sul, há uma praça bege e laranja, a Entrada
Cívica com portões, torres de mural e escadarias largas, e a **Estátua do Digo, com 42,5 m de altura**. Nas laterais ficam o
pátio das equipes (galpões, a oeste) e os blocos de apoio (primeiros socorros, lanchonete, bilheteria, serviços, a leste). Os
muros de arrimo são todos pintados com mural de triângulos coloridos (verde, amarelo, laranja, azul e creme), e há palmeiras
por todo lado.

No jogo, é o lugar onde a molecada empina no gramado (20 a 30 empinadores), onde fica a estátua do ídolo da cidade e onde a
"praça amarela" ao lado do estádio tem barracas, um chafariz de chão, um piquenique e moradores passeando com cachorro.

Caixa do bairro no projeto: x 199…542, z −105…168 (`malha_viaria.json` → `_bairros_hoje`). Zona de população
(`ZonasCidade.cs`): "Arena Reelo", centro (371, 49), meia-caixa 168 × 150 m.

## Como chegar

- **Rua em anel: `Arena_Anel`** (coletora, 14 m de asfalto com linha central tracejada, calçada interna de 3 m e externa de
  4 m). Passa ao sul em z ≈ −94, sobe pelas laterais em x 211 (oeste) e x 531 (leste) e fecha ao norte num arco que chega a
  z 157. Placas R-19 de 40 km/h, R-1 (Pare) e R-2 (Dê a preferência) nas saídas.
- **Quatro ligações, todas com semáforo no cruzamento:**
  - Oeste: `Ligacao_Arena_24` (z 32), até a **Av. Oeste** (semáforo em 180, 32), que leva à Vila e às quadras a oeste.
  - Leste: `Ligacao_Arena_25` (z 52), até a **Av. Leste** (x 562; semáforo em 562, 52). Do outro lado da avenida fica a Praça do Vento.
  - Sul: `Ligacao_Arena_26` (x 370), até a **Avenida Perimetral** (z −130; semáforo em 370, −130).
  - Norte: `Ligacao_Arena_27` (x 369), até a **Avenida Central Reelo** (z 188; semáforo em 369, 188). Ali ela continua como
    `Ligacao_Centro_31`/`Centro_Av_Central`, que entra no Centro.
- **Vizinhos:** Centro ao norte, do outro lado da Avenida Central; Praça do Vento a leste, depois da Av. Leste; quadras de casas
  a oeste (Av. Oeste); a Vila fica ~370 m a oeste (o jogador nasce em 4, 56,5).
- **Por onde se entra a pé:** a Entrada Cívica ao sul (escadarias e rampas) e a Entrada Norte (duas escadas atrás da
  Plataforma do Fundo). O pátio das equipes e o apoio têm escadas próprias até a plataforma.
- **GPS** (`tools/mapa/pois_mapa.py`): "Arena Reelo (portão norte)" em (371, 147). O ponto fica no portão norte porque o centro
  do estádio está a mais de 100 m da rua. "Estátua do Digo" em (401, −33).

---

## 1. Chão, plataforma e rua

| Peça (objeto) | Onde (x, z) | Como é |
|---|---|---|
| `Plataforma_arena` | x 255…487, z −46…147 | Bloco maciço com tampo de **piso bege** a 3,15 m (16 degraus de 0,1875 acima da praça) e lados de **muro de arrimo de concreto escuro**. A frente é reta em z −46 (x 330…412); o fundo e as laterais formam uma elipse de semi-eixos 116 × 98 m. |
| `Campo_grama` | x 299…443, z −7…105 | **Gramado oval de 144 × 112 m** (elipse de semi-eixos 72 × 56) no tampo, a 3,15 m. Grama PBR (a rugosidade foi invertida em 05/10 para não brilhar como água). Nada fica sobre o gramado: é área de voo das pipas. |
| `Anel_faixa_laranja` | contorno do gramado | Faixa de piso laranja com 1,5 m de largura em volta do campo. |
| `Anel_passeio` | x 289…453, z −17…115 | Passeio de piso claro (creme) em volta do campo, até a elipse 82 × 66. |
| `Praca_entrada` | x 221…521, z −84…147 | Laje bege no nível da calçada (0,15) que cobre o complexo inteiro em volta da plataforma. |
| `Praca_faixas` | x 295…447, z −79…−58 | Grelha de faixas laranja pintadas no piso da praça da frente (linhas a cada 25 m). |
| `Calcada_interna.001` / `Calcada_externa.001` | anel | Calçadas de concreto (textura ambientCG Concrete018 na Arena) de 3 m (lado do estádio) e de 4 m (lado de fora). |
| `Rua_asfalto` / `Rua_tracejado` | anel x 204…538, z −101…164 | Asfalto de 14 m e tracejado branco central da rua `Arena_Anel`. |

Fonte: `tools/arena/fase1_chao.py`, `arena_lib.py`, `cidade.json` (limites das malhas), memória `pipa-verse-arena-reelo.md`,
`pipa-verse-ruas-texturas.md`.

## 2. Arquibancadas (com cobertura)

São duas arquibancadas curvas e assimétricas, ambas sobre a plataforma, que acompanham a elipse do campo a partir do passeio.

| | **Arquibancada_Esq** (oeste, a maior) | **Arquibancada_Dir** (leste) |
|---|---|---|
| Pivô | (293,4; 75) | (448,6; 75) |
| Arco | de 100° a 215° (lado oeste/noroeste) | de −35° a 80° (lado leste/nordeste) |
| Filas | 24 filas de 0,81 × 0,375 m | 18 filas |
| Topo | passeio do topo a **12,9 m** | **10,65 m** |
| Cobertura | só sobre as **últimas 8 filas** | só sobre as **últimas 6 filas** |

O que cada uma tem (nomes iguais com o prefixo do lado):
- `_Corpo`: concreto escalonado. Muro frontal de 1,125 m e fileiras de degraus.
- `_Assentos`: cadeiras **amarelas, azuis e laranja**. A cor muda por setor e a cada 6 filas.
- `_Corredores`: corredores radiais de concreto escuro, com degraus de 0,27 × 0,1875, que dividem os setores.
- `_Guarda_frente` e `_Guarda_topo`: guarda-corpo de ferro de 1,05 m na frente da 1ª fila e no passeio do topo.
- `_Escada_ponta_a` e `_Escada_ponta_b` (com corrimãos): escadas nas duas pontas, do passeio do anel até a 1ª fila.
- `_Escada_tras_0` e `_Escada_tras_1`: por trás, dois lances com patamar (`_lance1`, `_patamar`, `_lance2`, `_chegada`,
  `_guarda`) que sobem do passeio externo até o topo.
- `_Cobertura_ripas` e `_Cobertura_estrutura`: **ripas de madeira** inclinadas, presas em estrutura de **aço** (pilares e
  vigas). A cobertura fica só do lado de fora; nada passa por cima do campo.
- `_Fachada_Pilares`, `_Fachada_Mural` e `_Fachada_Portoes`: fachada de trás com pilares de concreto a cada ~7°, **mural de
  triângulos coloridos** entre eles e portões de ferro escuros no térreo.

Grind: os corrimãos das escadas das pontas estão em `Grind_Cidade` como trilhos de skate (8 por arquibancada). No total a
Arena tem 56 trilhos `Grind_rail_*`, contando entrada, plataformas, pátio e apoio.

Quem fica: não há NPC fixo nas arquibancadas (sem marcador nas fontes). Fonte: `tools/arena/fase2_arquibancadas.py`,
memória `pipa-verse-bicicletaria-skate.md` (Grind_Cidade).

## 3. Plataformas de lançamento Frente e Fundo

São duas plataformas octogonais na borda do gramado, uma de frente para a outra (as "plataformas de duelo" do desenho da
Arena).

| | **Plataforma_Frente** (sul) | **Plataforma_Fundo** (norte) |
|---|---|---|
| Pivô | (371; 7) | (371; 94) |
| Raio | 11 m | 9 m |
| Altura sobre o gramado | 1,5 m (8 degraus); tampo a ≈ 4,65 m | 3,0 m (16 degraus); tampo a ≈ 6,15 m |
| Escada principal | 4 m de largura, virada para o **norte** (para a outra plataforma) | 4 m, virada para o **sul** |

Peças de cada uma:
- `_Corpo`: octógono de concreto.
- `_Piso` e `_Marcas`: tampo bege com **octógonos laranja concêntricos**, que marcam o lançamento.
- `_Mural_0…7`: murais coloridos nas 8 faces de fora.
- `_Guaritas`: 2 casinhas de 3 × 3 × 2,6 m pintadas de **azul**, com laje de concreto, nos dois cantos de trás. Servem de
  guarita e depósito de equipamento. Ficam inteiras dentro do octógono, com passagem até o guarda-corpo, e não têm escada de
  agarrar.
- `_Escada_frente`: escada principal. `_Escada_lado_a` e `_Escada_lado_b`: duas escadas laterais de 1,6 m, com corrimãos
  (`_corrimao_esq`, `_corrimao_dir`).
- `_Guarda_*`: guarda-corpo na borda, aberto onde chegam as escadas.

Fonte: `tools/arena/fase3_plataformas_entrada.py`; memória `pipa-verse-arena-reelo.md` (rodada 3: guaritas inteiras dentro do
octógono, escadas frente a frente).

## 4. Estátua do Digo (42,5 m)

- **Objeto:** `ReeloCityBairros/Bairro_Arena/Estatua_Digo`, um prefab do asset `Assets/PipaVerse/Cenario/ReeloCity/Estatuas/EstatuaDigo.glb`
  (modelo do Meshy, escala 22,32) com versões de longe `Estatua_Digo_LOD1` e `_LOD2`.
- **Onde:** pivô em **(400,5; 24,4; −32,6)**, girado −23,8°. Fica na frente do estádio, sobre o tampo da plataforma (base em
  y 3,15), a leste do eixo que vai dos portões à Plataforma da Frente, logo para dentro da Entrada Cívica. A cena gravada diz
  isso, e a nota de 06/10 em `.claude/cerebro/LEIS.md` confirma: "Unity 400,5; 3,15; −32,6; 42 m de altura".
- **Como é:** o Digo em pé, com **42,5 m** de altura (começou com 25 m, passou a 50 m e por fim foi reduzido 15%). A planta mede
  ≈ 37 × 42 m. A **base é em degraus** e dá para subir pulando: no teste de 15/11 o jogador subiu do chão (3,15) até a base
  (≈ 6,6 m) e chegou a ≈ 7,7 m no degrau de cima. A colisão é a malha simplificada do corpo, com 99.170 triângulos e erro de no
  máximo 2 cm (a original tem 701.732). O jogador encosta no corpo e não o atravessa.
- **Para que serve:** marco da cidade. As falas gravadas do Digo (`VozDigo.cs`) ainda falam dela: "Me espera embaixo da minha
  estátua, não tem como errar" (m1_3) e "Curtiu a estátua? Um dia vai ter uma tua aqui também" (m2_1). Essas falas eram da
  missão da demo, apagada em 19/10 (memória `pipa-verse-missoes-demo.md`). Hoje a estátua não tem missão própria.
- **GPS:** ponto "Estátua do Digo" em (401; 3,2; −33).
- **Histórico e sobra:** em 05/10 a estátua foi posta **atrás da Plataforma do Fundo**, perto de (372; 108…), e o script
  `tools/ue/rs/estatua_digo2.cs` desligou as plantas que ficavam dentro do pedestal. Ela foi movida depois, mas as **18
  `Planta_01xx` em x 361…384, z 115…125 continuam desligadas** (INATIVO) atrás da Plataforma do Fundo.

Fontes: cena (`m_LocalPosition` 29,5 / 24,41 / −81,6 em relação ao Bairro_Arena), `tools/ue/rs/estatua_digo.cs`,
`estatua_digo2.cs`, `production/otimizacao-2026-11-12/o12j_colisao_ruas.md` (15/11), `tools/agentes_2026-11-12/o12j/estatua_prova.txt`.

## 5. Entrada Cívica (sul) — `Entrada_Civica`, pivô (371; −48)

É a fachada principal, na borda sul da plataforma, de frente para a praça.

- `Entrada_Terraco`: laje bege no nível da plataforma (3,15), em x 330…412, z −54…−46. É onde chegam as escadarias.
- `Entrada_Pilares`: **5 pilares de concreto** de 2,2 m, com 6,8 m de altura, e uma viga contínua por cima. Entre eles ficam
  **4 vãos de portão de 8 m**.
- `Entrada_Grades`: grades de barras verticais com 2,6 m de altura. Cada vão tem uma folga central de 3 m (portão aberto) com
  **3 catracas** de 1 m.
- `Entrada_Pergola_0…3`: **pérgolas de madeira** de 5 m de altura sobre cada vão, avançando 4 m para fora como marquise.
- `Entrada_Torre_0` e `Entrada_Torre_1`: **duas torres de mural** de 3,2 × 3,2 × **13 m** nas pontas da fachada, em x ≈ 332,4 e
  x ≈ 409,6, z ≈ −52. Cada face tem um mural de triângulos (`_Mural_0…3`), e a face norte tem uma **escada de agarrar**
  (`_EscadaAgarrar`) que vai até o topo.
- `Entrada_Escadaria_0`, `_1` e `_2`: **três escadarias largas de 12 m**, centradas em x ≈ 345, 371 e 397. Cada uma tem 16
  degraus de 0,27 × 0,1875 e vai da praça (z ≈ −58) até o terraço (z −54), com corrimãos intermediários (`_corrimao_a/_b`).
- `Entrada_Canteiro_meio_0` e `_1`: canteiros elevados entre as escadarias (x ≈ 358 e 384), que descem acompanhando a escada.
- `Entrada_Rampa_O` e `Entrada_Rampa_L`: rampas acessíveis de 1:12, com 1,8 m de largura, em zigue-zague e com patamares a cada
  0,75 m de subida. Saem da praça em x ≈ 287 (oeste) e x ≈ 455 (leste) e chegam às laterais do terraço. Têm guarda dos dois lados
  (`_Guarda_n/_s`).

Fonte: `tools/arena/fase3_plataformas_entrada.py`.

## 6. Entrada Norte — `Entrada_Norte`, pivô (371; 148)

- Duas escadas paralelas à borda, `Entrada_Norte_Escada_O` (x ≈ 358) e `_Escada_L` (x ≈ 384), com 2,4 m de largura e
  corrimãos dos dois lados. Sobem da calçada do fundo até a plataforma.
- `Entrada_Norte_Laje`: laje de ligação de 16,5 × 3,9 m. `Entrada_Norte_Guarda`: guarda-corpo de 1,05 m.
- É o "portão norte" do GPS, voltado para a rua `Arena_Anel` e para a `Ligacao_Arena_27`, que leva à Avenida Central e ao Centro.
- O gerador também previa "terraços de grama em degraus" e um "pavilhão do fundo" atrás da Plataforma do Fundo
  (`Fundo_Terracos`, `Fundo_Pavilhao_*`). **Eles não existem na cena de hoje.**

## 7. Pátio das Equipes (frente oeste) — `Patio_Equipes`, pivô (250; −19)

Área de serviço das equipes, no nível da rua (0,15), dentro de x ≈ 206…279, z ≈ −76…29.

| Galpão | Onde (x, z) | Como é |
|---|---|---|
| `Patio_Galpao_A` | x 225…241, z −61…−49 | Parede **amarela**, telhado de **telha cinza** ondulada de 1 água, aberto para o norte, 3,4 m |
| `Patio_Galpao_B` | x 225…241, z 7…21 | Parede amarela, **telha laranja**, aberto para o sul, 3,6 m (geminado com o C) |
| `Patio_Galpao_C` | x 243…259, z 7…21 | Parede **laranja**, telha laranja, aberto para o sul |
| `Patio_Galpao_D` | x 259…274, z −51…−27 | Parede amarela, telha cinza, aberto para o oeste (lado da arena) |
| `Patio_Galpao_E` | x 287…311, z −63…−52 | Parede amarela, telha cinza, aberto para o norte |

- Cada galpão tem `_Paredes` (3 paredes e pilares do lado aberto, que vão até a face de baixo do telhado), `_Telhado` e
  `_Equipamento` (caixas e uma bancada de madeira dentro). Não têm escada de agarrar porque o telhado é inclinado.
- `Patio_Piso`: placas bege. `Patio_Caixas`: 14 caixas de material soltas no pátio (reparo e equipamento).
- `Patio_Muro`: muro de 2,4 m nos lados da rua (oeste e sul). `Patio_Grades_Portao`: painéis de grade **amarelos, azuis e
  laranja** e um **portão de veículos de 8 m**.
- `Patio_Escada_Plataforma`: saída própria das equipes até a plataforma. A escada de 2,4 m sobe para o norte a partir de
  (277; −15), encostada no muro, e termina num patamar com guarda.

Quem fica: sem NPC fixo nas fontes. Fonte: `tools/arena/fase4_patio_apoio.py`.

## 8. Blocos de Apoio (frente leste) — `Apoio`, pivô (492; −19)

São prédios de concreto com andares de 3,2 m e platibanda. Cada um tem uma **faixa vertical colorida**, marquise sobre a
porta, porta de loja e janelas na fachada oeste, mural no lado sul, máquinas de ar-condicionado no teto e **escada de agarrar
na face leste**. Os interiores ficaram só reservados (`reserva_interior`): não dá para entrar.

| Prédio (objeto) | Onde (x, z) | Andares | Faixa | Porta (x, z) |
|---|---|---|---|---|
| Primeiros Socorros (`Apoio_PrimeirosSocorros`) | x 477…497, z −61…−43 | 2 (6,4 m) | laranja | (476,9; −50,2) |
| Lanchonete e Sanitários (`Apoio_Lanchonete_Sanitarios`) | x 483…511, z −35…−13 | 2 | amarela | (482,9; −21,8) |
| Manutenção e Depósito (`Apoio_Manutencao_Deposito`) | x 503…518, z −61…−41 | 1 (3,2 m) | azul | (502,9; −49,0) |
| Bilheteria (`Apoio_Bilheteria`) | x 431…455, z −65…−52 (perto da praça de entrada) | 1 | laranja | (430,9; −57,2) |
| Serviços (`Apoio_Servicos`) | x 487…517, z −3…23 | 2 | verde | (486,9; 12,6) |

- `Apoio_Piso`: placas claras. `Apoio_Muro_Servico`: muro de 2,4 m no lado leste (x ≈ 521) com portão de serviço.
- `Apoio_Escada_Plataforma`: escada igual à do pátio, espelhada, saindo de (464,6; −15), com patamar e guarda.

Fonte: `tools/arena/fase4_patio_apoio.py`.

## 9. Muros e murais — `Muros`

- `Muro_Mural_00…` (×78): **mural de triângulos coloridos** em todas as faces de fora do muro de arrimo da plataforma, de 0,45
  a 2,95 m de altura, em verde, amarelo, laranja, azul e creme. É a "cara" da Arena vista da rua.
- `Muro_Guarda_*` (×4): guarda-corpo de 1,05 m no alto do muro, em toda a volta. Tem vãos onde chegam as escadas do pátio, do
  apoio e da Entrada Norte, e no terraço dos portões.
- `Anel_Mureta_frente` e `Anel_Guarda_frente_0…3`: mureta de 0,6 m com guarda baixa entre o passeio do anel e a parte da frente
  da plataforma, com 3 aberturas de frente para os portões.
- `Campo_Guarda_0` e `_1`: guarda de 1,05 m entre o gramado e o passeio, menos na frente das plataformas e nas pontas das
  arquibancadas.

## 10. Paisagismo — `Paisagismo` (148 peças)

- **Palmeiras** (`Palmeira_###`, ×82): o modelo `PalmeiraAsset` (`palm_tree_png_realistic.glb`) com textura do jogo. Estão:
  - na fileira em vasos do anel da frente;
  - em 2 fileiras ladeando o eixo portões → Plataforma da Frente (x ≈ 362 e 380, z ≈ −21, −29 e −37);
  - nos canteiros da praça de entrada;
  - atrás das arquibancadas, a cada ~9°;
  - alternadas com postes na calçada externa, a cada ~14 m.
- **Vasos de palmeira** (`Canteiro_palma_###`, ×42): vasos de 1,6 m com palmeira.
- **Canteiros da praça de entrada:** `Praca_Canteiro_38.6_-110.5`, `_38.6_-116.5`, `_-38.6_-110.5` e `_-38.6_-116.5`, com
  palmeira, nos dois lados das escadarias (x ≈ 332 e 410, z ≈ −62 e −68). `Praca_Canteiro_central` é um canteiro baixo em
  x 365…377, z −77…−73.
- **Árvores dos canteiros da entrada** (fora do Bairro_Arena, `ReeloCityBairros/Arvores_canteiros`): 9 árvores
  `Arvore_canteiro_0…8`, em x 332…410, z −56…−75.
- **Plantas:** as 18 `Planta_01xx` estão **desligadas** (ver Estátua).

Fonte: `tools/arena/fase5_paisagismo.py`, `fase6a_palmeiras.py`, `fase6b_plantas.py`.

## 11. Mobiliário e iluminação — `Mobiliario`

- **Postes de luz** `Poste_00…38` (36 na cena): o modelo `PosteGLB_Simples` do mapa aprovado, na **calçada externa**, com o braço
  virado para a rua. Exemplos: Poste_00 (219,5; −81,3), Poste_12 (535,3; −38,9), Poste_24 (379,9; 161,0).
- **Balizadores:** pilaretes de ferro de 0,9 m ao longo da frente da praça.
- **Rede elétrica** (`ReeloCityBairros/RedeEletrica`): na calçada interna ficam os postes de energia com fio e luminária LED
  (`PosteRE_simples_lum_*`, `LuzLED`). Em 02/12 o Eduardo mandou apagar a fileira de postes de luz duplicada da calçada interna
  (Poste_39…79): "tem uma porrada de poste em volta da arena…". **Não recolocar** (nota em `fase5_paisagismo.py`).
- O gerador previa faixas de pedestre (`Faixas_pedestre`), mas **elas não estão na cena**. A sinalização de rua vem da malha
  viária: semáforos nos 4 cruzamentos e placas.
- Cenário de rua no Play (`GeradorObjetosRua.cs`): na Arena aparecem lixeiras, bancos, vasos e engradados de madeira, um a cada
  15 m, até 150.

## 12. Praça da Arena (a "praça amarela") — `PovoarArena/Arena`

Em 03/11/2026 o Eduardo pediu, nos vídeos "Arena" e "NPCs", para povoar a praça vazia ao lado do estádio. O script
`Editor/PovoarArena.cs` escolhe o ponto mais aberto do tampo da plataforma. Ficou no lado **leste-frente**, em y 3,1, entre a
Estátua, a Arquibancada Direita e a escada do apoio. É **refazível** (apaga a raiz `PovoarArena` e monta de novo). As pessoas
são marcadores `PontoPovoar`, que viram moradores no Play (`PovoarArenaRuntime`).

| Coisa | Objeto | Onde (x, z) | Como é / quem |
|---|---|---|---|
| Chafariz de chão | `Chafariz_chao` (`Jato_0…6`, `Chafariz_piso_molhado`) | (437; −12) | **7 jatos d'água** que sobem do piso, com disco de piso molhado. As partículas só ligam com a câmera a menos de 70 m, e o PC fraco tem metade das gotas (`ChafarizChao.cs`). |
| Crianças no chafariz | `Ponto_Criança no chafariz 1…4` | em volta de (437; −12) | 4 crianças pulando entre os jatos, com o clipe aprovado "amarelinha" da criança da Vila. |
| Barraca 1, cachorro-quente | `Barraca_arena_1_cachorro_quente` | (432,7; −28,0), giro 105° | Cópia da barraca da Praça do Vento: paredes amarelas e cobertura de lona amarela de 2 águas. **Vendedor** `Ponto_Vendedor da barraca 1 (Arena)` (431,6; −32,2), base "Vendedor da loja de pipas". **Freguês fixo** (434,6; −23,3), base "Rapaz bebendo refrigerante", com lata. |
| Barraca 2, bebidas | `Barraca_arena_2_bebidas` | (450,4; −15,1), giro 13° | Creme, com telha metálica. **Vendedora** (454,4; −16,0), base "Vendedora da loja de roupas". |
| Barraca 3, conserto de pipa | `Barraca_arena_3_conserto_pipa` | (449,5; −6,2), giro −25° | Tenda listrada vermelha e branca. **Vendedor** (454,4; −3,9). **Freguês** (443,3; −8,4), com lata. |
| Piquenique 1 | `Piquenique_1` + `Toalha_piquenique` | (423,2; −22,7) | Toalha xadrez com família: Pai e Mãe sentados em banquinho, Filho (base "Adolescente do campinho") e Filha (base "Criança na amarelinha 2"). |
| Moradora com o cachorro | `Ponto_Moradora com o cachorro (Arena)` | (433,1; −0,8) | Base "Moradora alegre", com um **corgi**, passeando. |
| Menino com o cachorro | `Ponto_Menino com o cachorro (Arena)` | (426,4; −11,9) | Base "Adolescente do campinho", com um **pug**, brincando. |

Os outros moradores chegam às barracas pela agenda (`AgendaNpc` → `LugaresCidade.Barraca`).

## 13. Quem fica na Arena (NPCs e vida)

- **Empinadores:** de 20 a 30 crianças empinando no gramado (`Missao.cs` → `GarantirBairrosEmpinando`, lugar (371, 49)). No
  Modo Online esse grupo não aparece.
- **Moradores e carros** (`PovoarCidade.cs`): na Arena, 6 moradores + 7 novos, 14 carros e 4 cães.
- **Perfil de população** (`PopCiclo.cs`): "ACTER" (bairro pobre). O dia tem mais gente. O `DiretorPopulacao.eventoArena`
  multiplica pedestres e cenário quando há evento (jogo ou show).
- **Trânsito:** o Chevette aparece na Arena (`GeracaoTrafego.cs`).
- **Fauna** (`FaunaCidade`): borboletas e bandos de pássaros sobre o bairro.
- **Praça amarela:** ver a seção 12.

## 14. Casas em volta da Arena

Dentro do complexo da Arena não há casa. As quadras em volta estão no inventário (`inventario/casas.md`):
- **Quadras a oeste da Arena (41 casas):** Av. Oeste 18 (x 154…163, z −54…105), Rua_local_8 8, Rua_local_9 6, Rua_local_7 5,
  Ligacao_Vila_0 4. Só casas da Vila tipos 1 e 2, nas 5 cores (coral, mostarda, azul-claro, verde-claro, rosa) e na cor original.
- **A sudoeste (15):** Av. Oeste 9, Rua_local_7 4, Av_Anel_Vila 2.
- **A sudeste (10):** Ligacao_Praça do Vento_3 7, Avenida Perimetral 3. Entre elas está a **mansão** `CasaNova_Praca_0521`
  (597,6; −76,0). Ela fica do outro lado da Av. Leste e está descrita em `05_praca_do_vento.md`.
- A leste há 1 casa (Ligacao_Praça do Vento_7) e a noroeste 1 (Rua_local_9).

---

## Lacunas e observações

- **Estátua:** o pivô e a nota de 06/10 a põem na frente do estádio, em (400,5; −32,6). Os scripts de 05/10 e as plantas
  desligadas apontam para atrás da Plataforma do Fundo. **Vale conferir no Play onde ela aparece de fato.** As 18 plantas
  desligadas atrás do Fundo são sobra da posição antiga.
- Os prédios de apoio e os galpões **não têm interior** (só reservado).
- Terraços de grama e pavilhão do fundo (`Fundo_Terracos`) e faixas de pedestre da Arena: estão no gerador, mas não na cena.
- As fontes não descrevem um uso de jogo para as plataformas Frente/Fundo além de "duelo e lançamento". Nenhum script de
  campeonato as usa hoje.

## Fontes consultadas

- `C:\Users\USURIO~2\AppData\Local\Temp\claude\9755f735e9a4ba49\d65b26cd-65d9-4517-8167-c597bfb7a556\scratchpad\mapa\por_bairro\Arena.txt`, `arvore.txt`, `cena.json`, `eixos.json`
- `D:\Pipa Verse\Pipa-Verse\PipaVerse-Unity63\Assets\PipaVerse\Cenas\ReeloCity.unity` (prefab da Estatua_Digo)
- `D:\Pipa Verse\Pipa-Verse\tools\arena\arena_lib.py`, `fase1_chao.py`, `fase2_arquibancadas.py`, `fase3_plataformas_entrada.py`, `fase4_patio_apoio.py`, `fase5_paisagismo.py`
- `D:\Pipa Verse\Pipa-Verse\tools\uniao\unity\cidade.json` (limites das malhas)
- `D:\Pipa Verse\Pipa-Verse\tools\malha\unity\malha_viaria.json` (`_sinais`, `_cruz_semaforo`, `_bairros_hoje`)
- `D:\Pipa Verse\Pipa-Verse\tools\ue\rs\estatua_digo.cs`, `estatua_digo2.cs`, `estatua_base.cs`
- `D:\Pipa Verse\Pipa-Verse\production\otimizacao-2026-11-12\o12j_colisao_ruas.md`, `D:\Pipa Verse\Pipa-Verse\tools\agentes_2026-11-12\o12j\estatua_prova.txt`
- `D:\Pipa Verse\Pipa-Verse\.claude\cerebro\LEIS.md` (nota de 06/10 sobre a estátua)
- `D:\Pipa Verse\Pipa-Verse\PipaVerse-Unity63\Assets\PipaVerse\Editor\PovoarArena.cs`, `Scripts\Mundo\PovoarArena\*.cs`, `Scripts\Mundo\PovoarCidade.cs`, `Scripts\Demo\Missao.cs`, `Scripts\Demo\VozDigo.cs`, `Scripts\GTA4\Populacao\PopCiclo.cs`, `ZonasCidade.cs`, `DiretorPopulacao.cs`, `Scripts\GTA4\Mundo\Editor\GeradorObjetosRua.cs`, `Scripts\Mundo\AgendaNpc.cs`
- `D:\Pipa Verse\Pipa-Verse\tools\mapa\pois_mapa.py` (pontos do GPS)
- `D:\Pipa Verse\Pipa-Verse\design\mapa\cerebro_reelo_city\inventario\casas.md` e `casas.json`
- Memórias em `C:\Users\Usuário\.claude\projects\D--Pipa-Verse-Pipa-Verse\memory\`: `pipa-verse-arena-reelo.md`, `pipa-verse-reelo-unity-integracao.md`, `pipa-verse-reelo-city-unida.md`, `pipa-verse-missoes-demo.md`, `pipa-verse-empinadores-lotados.md`, `pipa-verse-bicicletaria-skate.md`, `pipa-verse-ruas-texturas.md`, `pipa-verse-mapa-gps.md`, `pipa-verse-npcs-vida.md`
