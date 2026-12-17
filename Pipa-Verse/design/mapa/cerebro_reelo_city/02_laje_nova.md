# Laje Nova — bairro de morro em patamares (Reelo City)

**Resumo.** A Laje Nova fica ao norte da Vila do Reelo, do outro lado da Avenida Central Reelo. Ocupa a caixa x −180…160, z 175…406
(o centro do bairro na cena é (−10, 323)). É um bairro brasileiro vertical, construído em **três patamares** ligados por escadarias
públicas, ruas em ladeira e uma rampa em S:
- **nível baixo**, chão a 0,25 m: chegada, Rua Baixa, praça e quiosque;
- **nível médio**, a 6,25 m: Rua Média, pátio do festival, Loja de Materiais e Venda de Refrescos;
- **nível alto**, a 12,25 m: anel da Rua Alta, os sobrados B1–B6 e a laje principal (15,25 m);
- por cima de tudo, um **circuito de telhados públicos** a 18,25 m, com pontes curtas.

Hoje o bairro tem **168 casas de favela** feitas do zero (tipos A–D, reboco em seis cores), o prédio residencial Predio1, as lojas
Reelo Bikes e Reelo Skate com bicicletário e uma pista de skate. No jogo ele serve para empinar no alto e nas lajes (uma turma de
20 a 30 empinadores), andar de bike e de skate (grind nas grades das pontes), comprar peças e explorar subindo e descendo os níveis.
O documento de criação do bairro (05/10) o reserva para a história de Duda e dos Ás do Alto, mas isso ainda não está no jogo
(ver "Papel na história").

> Coordenadas: Unity, x = leste, z = norte, y = altura (m). Nos geradores antigos (Blender, 05/10), a conversão para o Unity é
> x = X − 10, z = Y + 323 e y = Z + 0,25. O bairro foi exportado deslocado (−10, 290) e depois movido +33 em z em 07/10
> (`tools/ue/rs/mover_bairros.cs`).

## Como chegar

- **De carro, pelo oeste:** a Avenida Perimetral (x −205) tem semáforo no cruzamento (−205, 263,5). Dali sai a
  **Ligação Laje Nova 2**, que entra na **LN Rua Baixa** (z 263,3).
- **De carro, pelo leste:** a **Ligação Laje Nova 1** (x 118…180, z 262…270, com semáforo) liga a Rua Baixa ao lado do Centro.
- **Pelo sul, saindo da Vila:**
  1. Suba pelas Ruas locais 10, 11 e 12 (x −101,75, −12,5 e 76,75) até a **Avenida Central Reelo** (z 188).
  2. Atravesse a avenida.
  3. Siga pelo descampado onde ficam a pista de skate e a turma de empinadores (z 190…250) até a Rua Baixa.
- **Pelo norte:** as Ruas locais 4, 5 e 6 (x −101,75, −12,5 e 76,75) saem do anel da Rua Alta (cota 12,25, z 437,5) e descem
  em viaduto sobre a rua z 479,4 até as quadras do norte (z 549, cota 0).
- **Vizinhos:**
  - Vila do Reelo ao sul (z < 74);
  - Centro a leste (x > 172);
  - quadras residenciais ao norte (z 416…542) e ao sul, sudoeste e sudeste (z 98…171);
  - Avenida Perimetral a oeste.
- **No GPS e no mapa:**
  - rótulo "Laje Nova" em (−10, 330) (`UI/GpsMapa.cs`);
  - ponto "laje_nova" perto da praça baixa, em (−9, 282);
  - ponto "Pátio do Festival" em (23,6, cota 6,3, 331) (`reelo_city.json`, `GTA4/zonas_nome_area.json`).

---

## 1. Os três níveis e o chão

| Nível | Cota (y) | Onde fica (aprox.) | O que tem |
|---|---|---|---|
| Baixo, a chegada | 0,25 | Rua Baixa e tudo ao sul de z ≈ 300–310 | Rua Baixa, Viela, Rua Direita, Rua do Muro, praça baixa, quiosque, lojas Reelo, pista de skate, metade das casas |
| Médio, a convivência | 6,25 | faixa z ≈ 300–364 | Rua Média, Rua do Pátio, pátio do festival, Loja de Materiais, Venda de Refrescos |
| Alto, os duelos | 12,25 | ao norte de z ≈ 357–364, até z ≈ 439 | anel da Rua Alta / Rua Alta Norte, sobrados B1–B6, casas do alto |
| Laje principal | 15,25 | x −109,5…−50,2, z 368…395 | grande laje pública de competição e mirante |
| Circuito de telhados | 18,25 | telhados de B1, B2, B3, B5 e B6 | pontes e passarela entre os telhados |

Objetos de chão em `Bairro_LajeNova`, todos com o pivô na origem do bairro e a malha em coordenadas de mundo:
- **`Chao_Nivel_Baixo`:** laje de piso de todo o nível baixo. Piso cor areia (#d9c3a0) e muro (#9c8b74).
- **`Patamar_Medio`** e **`Patamar_Alto`:** os dois platôs, com **muros de contenção verticais de 6 m** em volta.
  - O patamar alto tem um rebaixo onde a rampa em S desce.
  - A escalada do avatar vai só até 2,4 m, por isso todo muro de 6 m tem guarda-corpo em cima.
- **`Laje_Principal_Base`:** a laje alta (15,25), com piso de laje (#c9c1b2) e borda clara (#d8cdb6).
- **`Guarda_corpos`:** guarda-corpos de 1,1 m (mureta de 0,25 m com balaústres de ferro #2b2d30) na beira dos patamares.
- **`Guarda_corpos_T15_bordas`:** 55 m de guarda-corpo novo na borda com queda de 6 m. Foi feito em 20/10, quando as muretas
  que ficavam no meio da rua foram tiradas.
- **Texturas:** as do gerador v2 (reboco pintado, piso Tiles139/141 e asfalto, todas PBR com relevo). Os muros e o viaduto das
  ruas novas (R1) usam concreto aparente.
- **Chão vivo:** a `VegetacaoChao` põe **capim alto nas partes vazias e grama baixa onde tem casas** (pedido do Eduardo, G1 de
  20/10). As plantas são instanciadas e não têm colisor.

Fonte: `tools/laje_nova/ln_planta.py`, `ln_base.py`; memórias `pipa-verse-laje-nova.md`, `pipa-verse-t15-muretas-laje-nova.md`;
`Scripts/Mundo/VegetacaoChao.cs`.

---

## 2. Ruas da Laje Nova (traçado R1, aprovado em 20/10)

As ruas, calçadas, meios-fios, muros e o viaduto foram refeitos por um gerador único (R1) e estão em
`ReeloCityBairros/MalhaViaria/LN_R1_Ruas`.
- São **22 quarteirões de malha** (`LN_R1_Q<i>_<j>`), cada um com 3 níveis de detalhe (LOD0, LOD1 e LOD2).
- Os nomes seguem uma grade de 64 m (i −3…2, j 3…8). Os objetos estão na origem e as malhas em coordenadas de mundo.

| Rua (nome no GPS/malha) | Classe | Por onde passa (x, z) | Cota | Como é |
|---|---|---|---|---|
| **LN_Rua_Baixa** | local, mão dupla | x −138…118, reta em z 263,3; emenda a oeste com a Ligação 2 e a leste com a Ligação 1 | 0,25 | pista de 7 m, calçadas de 2,5–3 m; a "avenida" de chegada do bairro |
| **LN_Rua_Media** | local | começa no pátio (8, 336,6) a 6,25, corre para oeste e desce em ladeira até a Rua Baixa em x −108,7 | 6,25 → 0,25 | pista de 7 m, calçadas de 2 m; ladeira de ≈ 8–12 % |
| **Rua_do_Patio** | local | x 8…61, z 324…337 (trecho da mesma via que atravessa o pátio do festival) | 6,28 | continuação da Rua Média |
| **Rampa_Direita** | mão única (descida) | x 61…99, z 324 → 307 | 6,28 → 0,28 | desce do pátio até a Rua Direita |
| **LN_Rua_Direita** | mão única | x ≈ 99,5, z 307 → 263 | 0,25 | liga a Rampa Direita à Rua Baixa |
| **Rua_do_Muro** | mão única, **sem saída** | x 99,6 → 47,5, z ≈ 305 | 0,28 | corre ao pé do muro de 6 m e termina antes da Escadaria Leste |
| **LN_Rua_Viela** | mão única, **sem saída** | x 36, z 263 → 290 | 0,25 | sobe da Rua Baixa e termina no pé da Escadaria Leste (z 297) |
| **LN_Rampa_S** | mão única (descida) | sai do anel alto em (42,8, 363,8), corre junto ao muro para oeste e entra na Rua Média em (−26,6, 335,6) | 12,25 → 6,25 | pista de 5 m, ≤ 12 %; a "rampa em S" do desenho original |
| **LN_Rua_Alta** (anel) | local | trecho sul do anel: x −49…97, z 364…397 (frente dos prédios B1–B6) | 12,25 | pista de 7 m, calçadas de 2,5 m |
| **Rua_Alta_Norte** | local | resto do anel: lado oeste x −115,9 (z 364…429), lado norte z 429,05 (x −116…97), lado leste x 96,8 | 12,28 | fecha o anel alto; dele saem as descidas norte |
| **Ruas locais 4, 5 e 6 (descidas)** | local | x −101,75 / −12,5 / 76,75, z 437,5 → 549 | 12,25 → 0,02 | descem em viaduto sobre a rua z 479,4 |
| **Ligação Laje Nova 1** | local | x 118…180, z 262…270 | 0,02 | saída leste, com semáforo |
| **Ligação Laje Nova 2** | local | x −205…−138, z 264 | 0,25 → 0,02 | saída oeste, até a Perimetral (semáforo) |

- **Placas nas ruas do bairro** (`GTA4/placas_transito.json`):
  - 7 de velocidade máxima 30 (R-19);
  - 7 PARE (R-1), nas saídas da Rampa S, da Rua Direita, da Rua Média, da Viela e da Rampa Direita;
  - 5 de sentido obrigatório (R-24a);
  - 5 de sentido proibido (R-3);
  - 1 de passagem de pedestres (A-32b).
- **Trânsito:** só passam carros populares e velhos, como o Chevette e o Fusca (`GeracaoTrafego.cs`).
- **Ruas vazias de dia:** de dia o trânsito na Vila e na Laje esvazia, e o Centro enche (`ReguladorTransito.cs`).
- **`Rampas_LajeNova`** (`Rampa_LN_Sul_Asfalto` e `Rampa_LN_Leste_Asfalto`):
  - são duas rampas curtas de asfalto (≈ 3,5 m, 4°), sobras das entradas antigas do bairro;
  - a malha está em coordenadas de mundo e o objeto em (0, 0, 33), por isso a posição exata não dá para ler pela cena.
- **Postes de luz ornamentais** (`Postes_ornamentais`):
  - são uma malha única com os postes de ferro de 4 m, de luminária amarelada (#fff1b8) que acende à noite, a cada 16 m junto
    ao meio-fio;
  - foram gerados em 05/10 sobre o traçado antigo das ruas.

Fonte: `scratchpad/mapa/eixos.json`; `tools/agentes_20-10/R1/py/rede_r1.py`; memória `pipa-verse-ruas-laje-nova-r1.md`;
`tools/malha/unity/malha_viaria.json` (`_sinais`, `_cruz_semaforo`); `tools/laje_nova/ln_detalhes.py`.

---

## 3. Escadarias, rampa e circuito de telhados

Todas as escadas seguem o padrão do jogo (LEI das escadas):
- degraus com espelho de 0,1875 m e piso de 0,27 m;
- lances de 16 degraus (3 m), com patamar de 1,5 m entre eles;
- muretas laterais inclinadas de 0,3 m, com guarda de 1,1 m;
- degraus cor creme (#d6ccba) e muretas claras (#d8cdb6).

Elas descem de norte para sul. Os objetos estão na origem do bairro e a malha em coordenadas de mundo. As posições abaixo são do
gerador convertidas para o Unity.

| Escada (objeto) | Topo (x, z) → pé (x, z) | Liga | Largura | Degraus | Observação |
|---|---|---|---|---|---|
| `Escadaria_Central` | (−36,7, 356,6) → (−36,7, 345,0) | médio 6,25 → alto 12,25 | 6 m | 32 (2 lances) | a subida pública principal (a "vista da escada central" do desenho) |
| `Escadaria_Oeste` | (−98,5, 357,8) → (−98,5, 346,2) | médio → alto | 3,5 m | 32 | rota alternativa a oeste, perto da laje |
| `Escadaria_Praca` | (−25,4, 311,6) → (−25,4, 300,0) | baixo 0,25 → médio 6,25 | 5 m | 32 | sobe da praça/quiosque para o nível médio, ao lado da Loja de Materiais |
| `Escadaria_Leste` | (35,0, 308,8) → (35,0, 297,2) | baixo → médio | 5 m | 32 | no fim da Viela; sobe para o pátio do festival |
| `Escada_Laje` | (−55,3, 371,9) → pé recuado em z 367,3 | alto 12,25 → laje 15,25 | 3 m | 16 | sobe da calçada da Rua Alta para a laje principal; em 20/10 foi recuada 1,24 m para a calçada |
| `Escada_Laje_Ponte` | (−56,4, 384,1) → (−50,6, 384,1) | laje 15,25 → telhados 18,25 | 3 m | 16 | sobe para leste e chega na Ponte Laje–B1 |
| `Escada_Circuito_A` | (−6,7, 369,9) → (−6,7, 381,5) | calçada alta 12,25 → 18,25 | 3 m | 32 | entre B2 e B3; chega na Ponte B2–B3 |
| `Escada_Circuito_B` | (23,6, 369,9) → (23,6, 381,5) | 12,25 → 18,25 | 3 m | 32 | entre B4 e B5; chega na Passarela B4–B5 |

**Pontes do circuito de telhados (cota 18,25, largura 3 m).** O tabuleiro é de concreto, com guarda-corpo de ferro aberto só nas
pontas.

| Ponte (objeto) | De (x, z) → até (x, z) | Comprimento | Liga |
|---|---|---|---|
| `Ponte_Laje_B1` | (−50,6, 384,1) → (−37,9, 384,1) | 12,8 m | topo da escada da laje → telhado de B1 |
| `Ponte_B2_B3` | (−13,8, 383,0) → (0,3, 383,0) | 14,1 m | telhado de B2 → telhado de B3 (a Escada do Circuito A chega no meio) |
| `Passarela_B4_B5` | (22,5, 381,5) → (28,1, 381,5) | 5,5 m | topo da Escada do Circuito B → telhado de B5 |
| `Ponte_B5_B6` | (37,2, 381,8) → (49,8, 381,8) | 12,6 m | telhado de B5 → telhado de B6 |

- **Grind:** as grades das pontes são **trilhos de grind para o skate**. São 9 trilhos `Grind_Cidade/Grind_rail_*` a 19,4 m:
  - Ponte Laje–B1: 2;
  - Ponte B2–B3: 3;
  - Passarela B4–B5: 3;
  - Ponte B5–B6: 2.
- **Rota pelos telhados:** laje → escada → Ponte Laje–B1 → B1 → B2 (colados) → Ponte B2–B3 → B3. O outro trecho é
  Escada B → passarela → B5 → Ponte B5–B6 → B6.
- **B4 é privado:** não tem escada pública. Para chegar nele, o jogador precisa pedir permissão.
- **Tempos estimados** (corrida de 5,2 m/s e escada de 1,35 m/s; no Play ainda não foram conferidos):
  - da praça à laje pelas escadas (Escadaria da Praça → Escadaria Central → Rua Alta → laje), cerca de **35 s**;
  - pela rota suave (Rua Baixa → Rua Média → Rampa S → Rua Alta), cerca de **86 s**.
- `Patamar_Medio` e `Patamar_Alto` (já descritos acima) também são objetos desta lista.

Fonte: `tools/laje_nova/ln_planta.py` (ESCADAS, PONTES), `ln_base.py`;
`cenarios/Mapa Relo City/Laje nova/Laje-Nova-Planta-Tecnica.html`; memória `pipa-verse-t15-muretas-laje-nova.md`; cena
(`Grind_Cidade`).

---

## 4. Prédios com nome: B1–B6 (nível alto), lojas e quiosque

Todos os prédios saem do mesmo gerador paramétrico (`ln_predios.py`):
- pé-direito de 3 m;
- cinta de laje em cada andar, cunhais nas quinas e rodapé de pedra;
- janelas com peitoril de concreto (asset `janela_casa`) e porta de prédio ou de loja;
- **sacadas com grade de ferro** e porta-sacada no 1º andar da fachada;
- ar-condicionado em algumas janelas laterais;
- equipamentos e às vezes uma antena no telhado plano.

Cada prédio é um objeto vazio `Predio_<nome>` cujos filhos são o `_Corpo`, as `_Janela_*`, as `_PortaSacada_*`, a `_Porta`, as
`_Vitrine_*` e, quando há, o `_Toldo`, a `_BaseCaixa` e a `_CaixaDagua`. O tamanho foi medido pelas janelas na cena.

- **Telhado público** (circuito): mureta de 0,5 m + grade até 1,1 m.
- **Telhado privado:** platibanda de 0,85 m, sem escada.

### Fileira dos sobrados do alto (Rua Alta, cota de base 12,25; todos de frente para o sul, porta em z 370,35)

| Prédio | Objeto e posição (x, z) | Tamanho (L × P) | Andares / topo | Cor da parede | Telhado | Detalhes |
|---|---|---|---|---|---|---|
| **B1** | `Predio_B1` (−33,3, 380,4) | 9,8 × 20,2 m | 2 andares, laje a 18,25 | azul-claro #6fa8c8 | **público** (circuito), recebe a Ponte Laje–B1 | 25 janelas, 2 portas-sacada; **caixa-d'água** sobre base de concreto em (−30,1, 388,9) |
| **B2** | `Predio_B2` (−20,9, 378,7) | 13,5 × 16,7 m | 2 andares | amarelo-ouro #e8b443 | **público**, com piso de terracota (#c46a42) | 26 janelas, 3 portas-sacada; colado em B1 (passa-se de um telhado ao outro) |
| **B3** | `Predio_B3` (5,3, 379,5) | 8,8 × 18,2 m | 2 andares | azul forte #3d6fd1 | **público**, recebe a Ponte B2–B3 | 21 janelas, 2 portas-sacada |
| **B4** | `Predio_B4` (15,1, 379,5) | ≈ 6 × 18,2 m | **3 andares**, laje a 21,25 | amarelo #f0c040 | **privado** (platibanda) | 32 janelas, 2 portas-sacada; **caixa-d'água** em (17,8, 386,8); o mais alto da fileira |
| **B5** | `Predio_B5` (32,7, 378,3) | 9,8 × 16 m | 2 andares | amarelo-ouro #e8b443 | **público**, ligado à passarela e à Ponte B5–B6 | 29 janelas, 2 portas-sacada |
| **B6** | `Predio_B6` (58,5, 381,3) | 18 × 22 m | 2 andares | verde #8fc06a | **público**, fim do circuito | 35 janelas, 3 portas-sacada; **caixa-d'água** em (66,0, 390,7) |

As caixas-d'água são o asset de caixa d'água do jogo, com 1,6 m de diâmetro (1,9 m no B4).

Os sobrados B7 e B8 (a leste do B6) e os 55 prédios genéricos M*, L*, ML*, LE*, LD*, P2 e S* da versão de 05/10 **foram apagados em
17/10** e substituídos por casas (ver seção 6).

### Comércio

**Loja de Materiais**, objeto `Predio_Loja_Materiais`, em (−37,1, 322,6), nível médio (base 6,25):
- **Volume:** prédio de **2 andares** de ≈ 20,3 × 12,2 m (x −47,2…−26,9, z 316,5…328,7). A frente fica ao **norte**, para a
  Rua Média, com a porta em (−37,1, 328,7).
- **Cores:** parede verde-água clara (#b9d8c2), **toldo de lona amarelo** (#e2b23a) e **placas solares** no telhado (código "s").
- **Fachada:** 6 vitrines de loja no térreo, 4 portas-sacada com sacada no 1º andar e 33 janelas.
- **Em volta:** a Escadaria da Praça sobe colada a leste e o pé da Escadaria Central fica logo ao norte.
- **Para que serve:** no desenho original, a loja de papel, varetas, linha e conserto. Hoje não há loja que abra pela porta nem
  vendedor nas fontes; é só fachada.
- **Fonte:** `ln_planta.py`, `ln_predios.py`, `Laje-Nova-Detalhamento-Imagens-Prompt-Claude.html`.

**Venda de Refrescos**, objeto `Predio_Venda_Refrescos`, em (27,1, 344,1), nível médio:
- **Volume:** comércio térreo de **1 andar**, ≈ 10,5 × 8 m (x 21,8…32,3, z 340,1…348,1). A frente fica ao **sul**, aberta para o
  pátio do festival, com a porta em (27,1, 340,1).
- **Cores:** parede laranja (#e9853a) e **toldo laranja** (#d9733a).
- **Fachada:** 2 vitrines de loja ao lado da porta e 7 janelas.
- **Para que serve:** o desenho a pôs "junto ao pátio". Não há vendedor nem venda programada nas fontes.

**Quiosque da Praça**, objeto `Predio_Quiosque_Praca`, em (−19,1, 298,3), nível baixo:
- **Volume:** quiosque de **1 andar**, ≈ 5,3 × 6,8 m (x −21,7…−16,4, z 295,1…301,6), no lado norte da praça baixa. A porta fica
  ao sul, em (−19,1, 295,1), e há 2 janelas.
- **Cores:** amarelo (#f0c040), com toldo amarelo e uma **lona amarela tensionada** (`Lona_Quiosque`) por cima.
- **Em volta:** o pé da Escadaria da Praça fica ao lado (oeste).
- **Interior:** fica fora dos interiores de prédio (`InterioresPredios.cs` o exclui).

Fonte: cena (`por_bairro/Laje_Nova.txt`); `tools/laje_nova/ln_planta.py` (PREDIOS) e `ln_predios.py` (cores dos toldos pela regra
`LONAS[soma das letras % 5]`); `Laje-Nova-Planta-Tecnica.html`.

---

## 5. Lugares públicos

### Praça baixa de chegada
- **Onde e como é:** `Praca_Piso`, de x −25,4 a 7,6 e z 269 a 294,8, logo ao norte da Rua Baixa. O piso fica elevado 0,375 m
  (2 degraus), em cor de piso escuro (#c4a982), com um degrau de acesso pela Rua Baixa.
- **`Praca_Canteiro`:** canteiro circular de ≈ 5 m de raio em (−11,9, 281,3), com borda clara e terra. No meio fica a **maior
  árvore do bairro** (`Arvore_24`, ≈ 8,5 m, em (−11,8, 283,8)).
- **`Praca_Mobiliario`:**
  - **6 bancos de madeira** (#a0673a) com pés de ferro, em volta do canteiro;
  - **pérgola vermelha** (#e04a3a) de 4 pilares e 7 ripas, no canto leste (x ≈ −2…4);
  - **frades de ferro** (balizadores) ao longo da Rua Baixa.
- **Vasos e árvores:** 2 vasos de planta ativos (`Vaso_000` em (−20,2, 285,8) e `Vaso_001` em (−3,7, 285,8)). As árvores
  `Arvore_20` (5,1, 282,9) e `Arvore_21` (7,0, 273,6) ficam na borda leste.
- **Ao redor:** o Quiosque, a Escadaria da Praça e o poste de energia `PosteEnergia_LN_045` (−25, 295).
- **Para que serve:** é o ponto de orientação da chegada. Dali se veem as escadas e a rampa. O GPS marca "Laje Nova" aqui.

### Pátio do Festival (nível médio)
- **Onde fica:** na área de x 6,8 a 39 e z 322,6 a 339,8, a 6,25 m. O ponto do jogo "Pátio do Festival" é (23,6, 331).
- **O que tem:**
  - **`Bandeirinhas_Patio`:** 3 cordões de bandeirinhas de festa junina em 5 cores, em mastros de 4,3 m. Vão de (9,8, 336,8) a
    (36,8, 335,3), de (9,8, 324,8) a (36,8, 327,8) e de (17,3, 339,1) a (24,8, 323,3).
  - **Lonas tensionadas** de sombra, cada uma em mastros de ferro: `Lona_Patio_Laranja` em (18,8, 330,1),
    `Lona_Patio_Vermelha` em (40,0, 334,9) e `Lona_Patio_Azul` em (−7,0, 325,9).
  - **Vasos:** `Vaso_008` em (17,3, 324,8) e `Vaso_009` em (23,6, 323,3).
- **Em volta:** a Venda de Refrescos abre para o pátio pelo norte. A Escadaria Leste chega pelo sul. A Rampa Direita sai para o leste.
- **Mudança no R1:** desde o R1 (20/10), a **Rua do Pátio** (trecho da Rua Média) atravessa essa área. As bandeirinhas e as lonas
  continuam lá. O piso próprio do pátio (`Patio_Festival_Piso`) não aparece como objeto na cena atual.
- **Para que serve:** no desenho, é o pátio comunitário do festival local. Hoje não há evento programado.

### Laje principal e mirante (15,25 m)
- **Onde fica:** `Laje_Principal_Base`, de x −109,5 a −50,2 e z 368 a 395, dentro do anel da Rua Alta, a oeste de B1. Tem
  parapeito em todo o contorno.
- **O que tem:**
  - **Caixa-d'água grande e floreiras** (`Laje_Caixa_e_Floreiras`): caixa-d'água **azul** (#1f4fb4) de 3 m de diâmetro sobre um
    deck de madeira de 4,6 × 4,6 m e 1,4 m de altura, em (−102, 387), no canto noroeste. Há também 4 floreiras de pedra de
    3,2 × 1 m, em (−80,2, 369,1), (−59,2, 371,3), (−104,9, 378,8) e (−53,2, 390,8).
  - **Lonas:** `Lona_Laje_Laranja` em (−81,8, 377,0) e `Lona_Laje_Azul` em (−61,6, 393,9).
  - **Árvore:** `Arvore_42`, em cima da laje (−59,2, 379,0).
- **Como chegar:** pela `Escada_Laje`, vinda da Rua Alta. A `Escada_Laje_Ponte` leva da laje ao circuito de telhados.
- **Para que serve:**
  - é a **laje de competição**: o centro e o leste ficam livres de fios e árvores para lançar pipa;
  - o **mirante** é o contorno oeste da laje;
  - os telhados públicos servem de observatório.

Fonte: `ln_base.py`, `ln_detalhes.py` (etapa_lonas), `ln_planta.py`; `Laje-Nova-Planta-Tecnica.html`; `reelo_city.json`;
`zonas_nome_area.json`.

---

## 6. Casas de favela (`ReeloCityBairros/CasasNovas/LajeNova_Favela`) — 168 casas

**O que são.** Em 20/10 (tarefa T13), as 250 casas da Vila que tinham sido postas na Laje (`CasasNovas/LajeNova` e
`CasasNovas/LajeNova_mais`) foram **apagadas**. No lugar delas entraram **casas de favela brasileira feitas do zero no Blender** e
aprovadas pelo Eduardo.
- Cada casa é um objeto `CasaFavela_LN_<nº>_<tipo>_<cor>`, com o pivô no pé da fachada e a frente virada para a rua mais próxima.
- **Medidas reais:** piso a piso de 2,90 m, parede de 15 cm, degraus de 18 × 28 cm e guarda-corpo de 0,95–1,0 m.
- **Texturas:** PBR grátis (tijolo, reboco pintado e cru, concreto, metal enferrujado). Cada casa tem 3 níveis de detalhe e um
  colisor simples.
- **Detalhes comuns a todas:**
  - janelas e portas dos assets aprovados, sempre com peitoril de concreto;
  - **cortina de tecido atrás do vidro** (o interior não fica vazio à vista);
  - um **vaso de planta na frente**.
- **Não há mais nenhuma casa da Vila dentro da Laje Nova.** As casas da Vila mais próximas ficam nas quadras em volta (ver 6.3).

### 6.1 Os quatro tipos

| Tipo | O que é | Tamanho | Como é | Quantas |
|---|---|---|---|---|
| **A — sobrado com garagem** | casa de família de 2 pavimentos | 6,0 × 9,0 m (7 m com a escada) | térreo em reboco pintado com **porta de aço de enrolar** (garagem), porta e janela com grade; **1º andar em tijolo aparente**; **escada externa de concreto** na lateral, com patamar sobre pilar e guarda-corpo de ferro até a porta de cima; laje com platibanda, **caixa-d'água azul** sobre base de tijolo, cobertura de **telha de fibrocimento** em caibros e postes de aço, **varal com roupas**, ar-condicionado split, padrão de luz com eletroduto, cano de calha | 26 |
| **B — comércio de 3 pavimentos** | "predinho" com comércio embaixo | 5,0 × 8,0 m | térreo com **porta de enrolar de loja (sem marca)** + porta da casa; **varanda em balanço** com guarda-corpo; 3º pavimento em tijolo com **esperas de vergalhão** nos pilares (obra esperando o próximo andar); caixa-d'água, varal, ar-condicionado | 69 (o mais comum) |
| **C — casa com terraço** | casa larga com laje de convivência | 7,0 × 8,5 m | térreo largo em reboco; **puxadinho de tijolo** no fundo do 1º andar; **escada de concreto pela fachada** até um **terraço com mureta** e cobertura de fibrocimento; caixa-d'água em cima do puxadinho; varal | 5 (o mais raro) |
| **D — variação do B com 2 pavimentos** | sobradinho | 5,0 × 8,0 m | porta + janela com grade, varanda, laje com platibanda, caixa-d'água, cobertura de fibrocimento no fundo, varal; varia a altura da rua | 68 |

**Cores do reboco** (o último pedaço do nome da casa):
- #f2c46a amarelo;
- #7fb0d8 azul;
- #93c793 verde;
- #e8a39a rosa;
- #efe9dc branco/creme;
- #d9b48a areia.

| Tipo | branco | azul | areia | rosa | verde | amarelo | no chão 0,25 / médio 6,25 / alto 12,25 |
|---|---|---|---|---|---|---|---|
| A | 6 | 5 | 6 | 5 | 3 | 1 | 15 / 7 / 4 |
| B | 15 | 12 | 11 | 12 | 9 | 10 | 47 / 8 / 14 |
| C | – | 1 | – | – | 2 | 2 | 4 / 1 / – |
| D | 14 | 15 | 12 | 12 | 9 | 6 | 36 / 15 / 17 |

No total são 102 casas no nível baixo, 31 no médio e 35 no alto. O modelo **E** (estreito, 4,5 × 6,5 m, para preencher os lotes
vazios) ficou feito mas **sem aprovação**, e não está no jogo.

### 6.2 Por rua

Casa por casa, com posição e giro: `inventario\casas.md`, seção "Laje Nova" e as quadras vizinhas.

| Rua | Casas | Tipos | Cores | Onde |
|---|---|---|---|---|
| LN_Rua_Baixa | 43 + Predio1 | B 24, D 13, A 6 | todas as 6 (mais branco e rosa) | x −137…118, dos dois lados da rua (z ≈ 246–296), nível baixo |
| LN_Rua_Media | 26 | B 11, D 8, A 6, C 1 | branco, areia, azul, rosa, verde | x −126…2, z 273…344; parte embaixo (0,25), parte no patamar médio (6,25) |
| Rua_Alta_Norte | 15 dentro da caixa + 28 ao norte | quase todas D e B | todas | lado oeste do anel (x −128…−108, z 352…406), lado norte (fileira em z ≈ 416–429, cota 12,25), pontas leste (x 106–108, cota 0) |
| LN_Rua_Alta | 18 | B 9, D 9 | rosa, amarelo, azul, branco | ao lado dos sobrados B: x 45…111, z 354…394 (alto e médio) e uma fileira em x ≈ 108 (cota 0, ao pé do morro leste) |
| Ligacao_Laje Nova_2 | 8 | D 5, A, B, C | amarelo, branco, outras | entrada oeste, x −169…−139, z 248…275 |
| LN_Rua_Direita | 7 | B 3, D 3, A 1 | azul, outras | x 81…116, z 276…307 |
| Ligacao_Laje Nova_1 | 6 | B 3, C 2, A 1 | azul, outras | entrada leste, x 128…154, z 254…278 |
| Rampa_Direita | 5 | A 2, B, C, D | areia, verde, amarelo | x 62…108, z 311…333 (médio e baixo) |
| Rua_do_Patio | 5 | A 2, D 2, B 1 | branco, verde, areia | x 12…47, z 320…344 (médio, em volta do pátio) |
| Rua_do_Muro | 3 | D 2, B 1 | branco, areia, verde | x 58…79, z ≈ 295 |
| LN_Rua_Viela | 3 | D 2, B 1 | rosa, amarelo, branco | x 29…42, z 283…304 |
| LN_Rampa_S | 1 | D | branco | (35,8, 352,0), médio |

### 6.3 Predio1 e casas da Vila em volta

- **`CasasNovas/LajeNova/LP_Predio1`**, em (54,1, 278,2), giro 180°, na Rua Baixa:
  - é um **prédio residencial de 24 × 14 m e 14 m de altura**, o único "Predio1" da cidade;
  - o modelo veio de um export BIM baixado em `cenarios/Casas` e está em escala real, com dois níveis de detalhe (LOD0 e LOD1);
  - cor original do modelo; a descrição detalhada da fachada não está nas fontes;
  - não coube nas quadras em 16/10 e foi para a Laje.
- **Casas da Vila espalhadas na Laje:** nenhuma hoje. As 133 casas de 16/10 e as 132 de 19/10 foram apagadas em 20/10.
- **Quadras em volta**, com casas da Vila tipo 1, 2 e 3 em várias cores (inventário):

| Zona | Casas | Modelos | Onde e ruas |
|---|---|---|---|
| Ao norte | 149 | Vila 1 ×67, 2 ×55, 3 ×12, **Mecânica** ×1, favela A/B/D ×14 | z 418…542; Rua local 3, Perimetral, Rua Alta Norte |
| Ao noroeste | 100 | Vila 1 ×50, 2 ×35, 3 ×8, favela ×7 | z 416…542; Rua local 3, Perimetral |
| Ao nordeste | 21 | Vila 1 ×8, 2 ×6, favela ×7 | z 418…468 |
| Ao sudoeste | 86 | Vila 1 ×43, 2 ×41, 3 ×2 | z 98…171; Rua local 9 e 10, Av. Central |
| Ao sul | 66 | Vila 1 ×30, 2 ×33, 3 ×2, **Galpão** ×1 | z 136…171; Rua local 9 e 11, Av. Central |
| Ao sudeste | 64 | Vila 1 ×34, 2 ×26, 3 ×4 | z 136…171; Rua local 9 e 12, Av. Central |

Detalhes no arquivo `07_ruas_e_avenidas.md`.

Fonte: `tools/agentes_20-10/T13/PLANO_T13_casas_favela_LN.md`, `tools/ue/rs/t13_trocar_casas_ln.cs` (paleta de cores); memória
`pipa-verse-casas-novas.md`; `inventario\casas.json`/`casas.md`; cena (`CasasNovas`).

---

## 7. Lojas Reelo da Laje, bicicletário e pista de skate (`Lojas_Rodas`)

As duas lojas ficam lado a lado no **lado norte da Rua Baixa, entre x −97 e −68**, de frente para o sul (giro 180°). Ocupam os
lotes de duas casas antigas (0653 e 0655). São iguais às lojas da Vila e do Centro: uma **casa de loja de 10 m de frente**, parede
pintada, **marquise de ACM**, vitrine de vidro e loja por dentro de 9,6 × 3,8 m com pé-direito de 3 m. A porta é automática de
vidro e abre sozinha.

### Reelo Bikes (Laje), objeto `PF_loja_bikes_laje`, em (−91,5, 271,0)
- **Fachada:** **verde e amarela**, com uma corrente na marquise.
- **Dentro:**
  - **5 BMX penduradas** e painel de peças (prateleira e rack de rodas);
  - oficina com cavalete (calibrador e bancada);
  - balcão do caixa e TV "MANOBRAS";
  - paraciclo e 3 luzes internas (`ReeloBikes_Luz_0..2`).
- **Ponto do jogo:** `Pontos/loja_bikes_laje`. No balcão, a tecla **E** abre a loja "bicicletaria":
  - peças que mudam a aparência e o desempenho;
  - cores de quadro, pneu, guidão, selim e manoplas;
  - pegs;
  - manobras de BMX.
- **Vendedor:** `Moradores/Vendedor da Reelo Bikes Laje` (modelo `seu_carlos`), atrás do balcão em (−94,7, 274,5). É um NPC
  Genies com a camisa da loja.

### Reelo Skate (Laje), objeto `PF_loja_skate_laje`, em (−73,5, 270,9)
- **Fachada:** **roxa e amarela**, com **marquise quadriculada**.
- **Dentro:**
  - **parede com 18 shapes**;
  - painel de trucks, rodas, rolamentos e lixas;
  - **balcão de vidro** e prateleira baixa;
  - um **funbox** dentro da loja e TV "MANOBRAS";
  - calçadas laterais e 3 luzes internas.
- **Ponto do jogo:** `Pontos/loja_skate_laje`, loja "skate":
  - peças em 4 níveis;
  - estampas do shape;
  - catálogo de 31 manobras.
- **Vendedor:** `Moradores/Vendedor da Reelo Skate Laje` (modelo `seu_carlos`) em (−76,7, 274,4).
- **Pendência das fontes:** um poste de luz na frente da Reelo Skate da Laje ficou para tirar.

### Bicicletário da Laje (em frente à Reelo Bikes, z 268,8, deitadas a −90°)
- `Bicicletas/BMX_Azul_bicicletario_laje_1`, em (−97,5, 268,8);
- `BMX_Vermelha_bicicletario_laje_2`, em (−99,5, 268,8);
- `BMX_Lilas_bicicletario_laje_3`, em (−89,2, 268,8);
- `BMX_Preta_bicicletario_laje_4`, em (−87,3, 268,8).

São BMX soltas, que o jogador pode pegar.

### Pista de skate da Laje, objeto `PF_pista_skate_laje`, em (−74,0, 231,0), giro 90°
- **Onde fica:** no descampado **ao sul da Rua Baixa**, entre ela e a Avenida Central.
- **Como é:** pista de concreto real (Concrete034) com bordas de metal (Metal032), orientada norte–sul, com ≈ 30 m entre as duas
  rampas. A chapa xadrez da frente das rampas foi tirada em 19/10.
- **Obstáculos**, todos com trilho de grind:
  - **quarter pipe** na ponta sul (borda a 1,8 m, em z 216,3) e na ponta norte (1,5 m, em z 245,9);
  - **funbox** central com **rail** em cima e duas bordas (ledges);
  - **flatbar** em (−80, 225,5);
  - **bank** em (−83, 220,2);
  - **escadinha com corrimão e borda** em (−82,5…−83, 237,2);
  - **dois ledges** em (−67…−67,5, 237);
  - **manual pad** em (−66,5…−68,5, 223,5).
- **Navegação:** o objeto `Obstaculo_Moradores` impede os NPCs de andar por dentro da pista.
- **Ponto do jogo:** `Pontos/pista_skate_laje`. Aparece no mapa.

Fonte: memória `pipa-verse-bicicletaria-skate.md`; cena (`Lojas_Rodas`, `Pontos`, `Bicicletas`, `Moradores`);
`Scripts/JogoLojasRodas.cs`.

---

## 8. Árvores, arbustos, vasos, lonas soltas, postes e bichos

- **Árvores:** 16 `Arvore_*` em `Bairro_LajeNova`, de 5–7 m, modelos de árvore copiados do Parque Solto:

| Nível | Árvores |
|---|---|
| Baixo | 05 (−56,1, 326,5), 15 (−101,1, 288,7), 16 (−102,6, 279,1), 20 (5,1, 282,9), 21 (7,0, 273,6), 22 (70,0, 301,9), 24 (praça, (−11,8, 283,8)), 33 (−45,7, 259,3), 35 (62,1, 301,7) |
| Médio | 10 (−6,7, 347,9), 12 (−120,8, 316,0), 37 (98,8, 329,4), 38 (101,1, 346,0), 39 (100,5, 362,1) |
| Alto | 41 (40,0, 377,4) |
| Laje | 42 (−59,2, 379,0) |

- **Arbustos:** 36 `Arbusto_muro_*`, arbustos e trepadeiras pequenos **no pé e no topo dos muros de contenção** (cotas 0,25, 6,25
  e 12,25), nunca a menos de 2 m de uma escada. Estão concentrados em z 307–314 (muro baixo→médio, x −52…26), em z 355–358
  (muro médio→alto) e na borda oeste (x −124, z 372–391) e leste (x 91–102).
- **Vasos:** 10 `Vaso_*` com monstera, palmeira dypsis ou yucca, que só ficam no chão.
  - Ativos (5): 000 e 001 (praça), 008 e 009 (pátio) e 019 (87, 338).
  - Desligados: 004, 007, 015, 016 e 017.
- **Lonas que sobraram de prédios apagados:** `Lona_B7_Verde` (≈ (74, 384), mastros sobre a cota 21) e `Lona_L12_Laranja`
  (≈ (27, 296), sobre a cota 6). Os prédios B7 e L12 que elas cobriam foram apagados em 17/10. As duas lonas continuam na cena e estão
  **soltas no ar** (medido em 03/12 pela malha): a B7 tem a parte de baixo a y 21,2 m sobre chão a 12,2 m, 9 m de vão; a L12 tem a parte de baixo a 6,2 m sobre chão a 0,2 m, 6 m de vão.
- **Rede elétrica:** sobraram 5 postes de concreto da rede própria da Laje, `PosteEnergia_LN_039/041/043/044/045` (concreto
  DT 11 m, cruzeta, isoladores):
  - 039 em (7, 313), na cota 6;
  - 041 em (92, 340), na cota 6;
  - 043 em (−115, 330), na cota 6;
  - 044 em (−50, 307), na cota 0;
  - 045 em (−25, 295), na praça.

  Hoje eles se ligam à rede da cidade (alimentador AL-02 Laje Nova/Centro) pelos fios `Fios_RE_I02_PosteEnergia_LN_*`. A pipa e a
  linha **enroscam** nos postes e nos fios. Os ramais dos prédios trocados foram tirados.
- **Bichos:**
  - **galinhas**, 3 terreiros com 2 cada (`Resources/Animais/galinhas_pontos.json`): (0, 305) no baixo, (−8, 329) no médio e
    (42,6, 372,4) no alto;
  - **gatos**, 5 (`gatos_pontos.json`): laranjado (−136, 227), siamês (56, 227), laranjado (16, 345, médio), branco (116, 409) e
    preto (−81,6, 417,9, alto);
  - **pássaros:** bando `FaunaCidade/Passaros/Passaros_bairro_1` sobre o bairro, em (−10, 53,7, 290);
  - **cães:** o povoamento espalha 4 cães na Laje.

Fonte: cena; `ln_detalhes.py`; `Scripts/Animais/GalinhasMundo.cs`, `GatosMundo.cs`; memória `pipa-verse-rede-eletrica.md`;
`Scripts/Mundo/PovoarCidade.cs`.

---

## 9. Moradores, NPCs e vida do bairro

**Fixos na cena:** apenas os dois vendedores das lojas Reelo (seção 7). O resto da população nasce pelo código, dentro da caixa do
bairro (centro (−10, 323), meia-caixa 165 × 125 m).

**Moradores com ficha** (`design/npcs/fichas-moradores.md`; ordem 07–12 do `PovoarCidade`, mais 41–45):

| Nº | Nome | Quem é | Rotina e lugar | Fala típica |
|---|---|---|---|---|
| 07 | **Vera** | mulher, ~42 | estende roupa na laje de manhã; de tarde conversa com as vizinhas no muro | "Cuidado com a minha roupa no varal!" |
| 08 | **Ketlen** | menina, ~13 | volta da escola de mochila ao meio-dia; de tarde dança no celular na escada | "Tá filmando?" |
| 09 | **Seu Jorge** | homem, ~60 | dono da **barraca de caldo de cana perto da rampa**; fala de futebol | "Um caldo geladinho?" |
| 10 | **Diego** | homem, ~27, moletom preto | fica **na esquina da rampa**, desconfiado; pode partir para a briga | "Segue teu caminho." |
| 11 | **Luan** | menino, ~12 | **anda de bike pela laje**, faz empinada | "Olha essa!" |
| 12 | **Priscila** | mulher, ~29 | mãe; leva o filho à creche e volta com sacola de pão | "Devagar com essa bike perto das crianças!" |
| 41 | **Kauã** | menino | vive em cima da laje | "Da minha laje dá pra ver o Centro todo." |
| 42 | **Vó Zezé** | idosa | avó do Kauã | "O Kauã vive em cima da laje, esse menino." |
| 43 | **Pablo** | homem | **moto-táxi** | "Moto-táxi até o Centro, cinco conto." |
| 44 | **Dona Zilda** | idosa | costureira | "Tô fazendo a barra da calça do vizinho." |
| 45 | **Gui** | menino | aprendiz de pipeiro | "Eu tô aprendendo a fazer pipa." |

A barraca do Seu Jorge e a esquina do Diego são da ficha. Na cena não existe objeto de barraca de caldo de cana.

**Povoamento automático:**
- **`PovoarCidade`:** na Laje, 6 moradores + 5 extras, **10 carros** e **4 cães**.
- **`PopCiclo`:** perfil "Firefly Projects", cheio das 10 às 22 h e com cerca de 50 % à noite.
- **Objetos de rua gerados** (`GeradorObjetosRua`): lixeiras, engradados de plástico e de madeira, vasos e bancos de praça, até 180
  no bairro, a cada ≈ 12 m.

**Empinadores** (`Demo/Missao.cs`):
- a **turma da Laje Nova**, de 20 a 30 crianças empinando, fica em **(−33,5, 0,3, 233)**, no descampado ao sul da Rua Baixa,
  perto da pista de skate;
- há também empinadores **soltos pelas calçadas, vielas e lajes abertas** do bairro;
- de dia, o som da **molecada brincando** toca ali (`SonsCidade`);
- à noite, as crianças recolhem as pipas (`RecolherNoite`).

**Missões:** nenhuma missão da história se passa na Laje hoje. A missão antiga da demo ("carretel na Laje Nova") foi apagada em
19/10. As missões diárias e os capítulos atuais não têm pontos no bairro (`Resources/Historia/pontos.json`).

Fonte: `design/npcs/fichas-moradores.md`; `Scripts/Mundo/PovoarCidade.cs`; `GTA4/Populacao/PopCiclo.cs`, `ZonasCidade.cs`;
`GTA4/Mundo/Editor/GeradorObjetosRua.cs`; `Demo/Missao.cs`; `Audio/SonsCidade.cs`; memórias `pipa-verse-empinadores-lotados.md`,
`pipa-verse-missoes-demo.md`.

---

## 10. Papel na história (planejado, ainda não implementado)

O documento de criação do bairro (05/10) define o papel dele assim:
- a Laje Nova é **o bairro de Duda e dos Ás do Alto**;
- a equipe visitante precisa conhecer as pessoas e **pedir permissão quando o mandado cai num telhado particular**;
- o **festival local** acontece no pátio e a **eliminatória vertical** usa os níveis diferentes;
- **a Pipinha Azul é conquistada aqui**.

A arquitetura já separa o público do privado: telhados públicos têm escada, ponte e grade de 1,1 m; telhados privados, como o B4,
têm platibanda e nenhuma escada. Pela planta técnica:
- **lançamento** de pipa: centro e leste da laje principal;
- **observação:** mirante a oeste e telhados públicos;
- **corredores de vento:** Rua Média, Viela leste e Escadaria Central.

Nada disso está nos roteiros de capítulo atuais.

Fonte: `cenarios/Mapa Relo City/Laje nova/Laje-Nova-Detalhamento-Imagens-Prompt-Claude.html`, `Laje-Nova-Planta-Tecnica.html`.

---

## 11. Escadas da cidade que NÃO estão na Laje

- **`EscadasLaje`** (21, ids 2001–2021) e **`EscadasFerro`** (2, ids 3001–3002): são as escadas de concreto e de ferro dos
  telhados da **Vila do Reelo**. A malha está em coordenadas de mundo e o objeto na origem. Nenhuma delas fica na caixa da Laje Nova.
- **`EscadasMao`** (170 escadas de agarrar e vãos de mureta): pela regra de 16/10, **nenhum prédio da Laje tem escada de
  agarrar**. Elas ficam na Vila, no Parque e na Arena.
- **Na Laje**, os telhados se alcançam só pelas escadarias públicas, pelas pontes e pelas escadas externas das próprias casas de
  favela (tipos A e C).

Fonte: memórias `pipa-verse-escadas-predios.md`, `pipa-verse-casas-novas.md`; `00_INDICE.md`.

---

## Lacunas e pontos a conferir

- **Lonas soltas:** `Lona_B7_Verde` e `Lona_L12_Laranja` são sobras de prédios apagados em 17/10 e estão flutuando: 9 m e 6 m acima do chão (medido pela malha em 03/12).
- **Pátio do Festival:** o objeto do piso (`Patio_Festival_Piso`) não está na cena, e a Rua do Pátio (R1) passa por dentro da área.
  O pátio hoje se lê como alargamento da rua com bandeirinhas e lonas.
- **Postes ornamentais:** são uma malha única gerada em 05/10 sobre o traçado antigo das ruas. Ninguém conferiu se ficaram
  certos depois do R1.
- **`Rampas_LajeNova`:** a posição exata não dá para ler pela cena.
- **Lojas sem uso:** a Loja de Materiais, a Venda de Refrescos e o Quiosque são só fachada. Nenhum tem vendedor nem loja que abra.
- **Prédio sem descrição:** a fachada do Predio1 não tem descrição nas fontes.
- **Pendências:** o modelo E de casa de favela aguarda aprovação, e o poste na frente da Reelo Skate da Laje ficou para tirar.

## Fontes consultadas

- Cena extraída:
  - `C:\Users\USURIO~2\AppData\Local\Temp\claude\9755f735e9a4ba49\d65b26cd-65d9-4517-8167-c597bfb7a556\scratchpad\mapa\por_bairro\Laje_Nova.txt`
  - `...\scratchpad\mapa\arvore.txt`
  - `...\scratchpad\mapa\cena.json`
  - `...\scratchpad\mapa\eixos.json`
- Inventário:
  - `D:\Pipa Verse\Pipa-Verse\design\mapa\cerebro_reelo_city\inventario\casas.json`
  - `D:\Pipa Verse\Pipa-Verse\design\mapa\cerebro_reelo_city\inventario\casas.md`
  - `D:\Pipa Verse\Pipa-Verse\design\mapa\cerebro_reelo_city\00_INDICE.md`
- Geradores do bairro:
  - `D:\Pipa Verse\Pipa-Verse\tools\laje_nova\ln_planta.py`
  - `D:\Pipa Verse\Pipa-Verse\tools\laje_nova\ln_base.py`
  - `D:\Pipa Verse\Pipa-Verse\tools\laje_nova\ln_predios.py`
  - `D:\Pipa Verse\Pipa-Verse\tools\laje_nova\ln_detalhes.py`
- Documentos de criação:
  - `D:\Pipa Verse\Pipa-Verse\cenarios\Mapa Relo City\Laje nova\Laje-Nova-Detalhamento-Imagens-Prompt-Claude.html`
  - `D:\Pipa Verse\Pipa-Verse\cenarios\Mapa Relo City\Laje nova\Laje-Nova-Planta-Tecnica.html`
- Casas de favela e ruas R1:
  - `D:\Pipa Verse\Pipa-Verse\tools\agentes_20-10\T13\PLANO_T13_casas_favela_LN.md`
  - `D:\Pipa Verse\Pipa-Verse\tools\ue\rs\t13_trocar_casas_ln.cs`
  - `D:\Pipa Verse\Pipa-Verse\tools\agentes_20-10\R1\py\rede_r1.py`
  - `D:\Pipa Verse\Pipa-Verse\tools\ue\rs\mover_bairros.cs`
- Malha viária:
  - `D:\Pipa Verse\Pipa-Verse\tools\malha\unity\malha_viaria.json`
- Dados do jogo:
  - `D:\Pipa Verse\Pipa-Verse\PipaVerse-Unity63\Assets\PipaVerse\Mundo\reelo_city.json`
  - `D:\Pipa Verse\Pipa-Verse\PipaVerse-Unity63\Assets\PipaVerse\Resources\GTA4\placas_transito.json`
  - `D:\Pipa Verse\Pipa-Verse\PipaVerse-Unity63\Assets\PipaVerse\Resources\GTA4\zonas_nome_area.json`
  - `D:\Pipa Verse\Pipa-Verse\PipaVerse-Unity63\Assets\PipaVerse\Resources\Animais\galinhas_pontos.json`
  - `D:\Pipa Verse\Pipa-Verse\PipaVerse-Unity63\Assets\PipaVerse\Resources\Animais\gatos_pontos.json`
  - `D:\Pipa Verse\Pipa-Verse\PipaVerse-Unity63\Assets\PipaVerse\Resources\Historia\pontos.json`
- Scripts:
  - `D:\Pipa Verse\Pipa-Verse\PipaVerse-Unity63\Assets\PipaVerse\Scripts\Mundo\PovoarCidade.cs`
  - `...\Scripts\Mundo\VegetacaoChao.cs`
  - `...\Scripts\Mundo\InterioresPredios.cs`
  - `...\Scripts\Demo\Missao.cs`
  - `...\Scripts\JogoLojasRodas.cs`
  - `...\Scripts\GTA4\Populacao\PopCiclo.cs`
  - `...\Scripts\GTA4\Populacao\ZonasCidade.cs`
  - `...\Scripts\GTA4\Mundo\Editor\GeradorObjetosRua.cs`
  - `...\Scripts\GTA4\Veiculos\GeracaoTrafego.cs`
  - `...\Scripts\GTA4\Transito\ReguladorTransito.cs`
  - `...\Scripts\UI\GpsMapa.cs`
  - `...\Scripts\Audio\SonsCidade.cs`
  - `...\Scripts\Animais\GalinhasMundo.cs`
  - `...\Scripts\Animais\GatosMundo.cs`
- Fichas dos moradores:
  - `D:\Pipa Verse\Pipa-Verse\design\npcs\fichas-moradores.md`
- Memórias (em `C:\Users\Usuário\.claude\projects\D--Pipa-Verse-Pipa-Verse\memory\`):
  - `pipa-verse-laje-nova.md`
  - `pipa-verse-escalar-laje.md`
  - `pipa-verse-t15-muretas-laje-nova.md`
  - `pipa-verse-ruas-laje-nova-r1.md`
  - `pipa-verse-casas-novas.md`
  - `pipa-verse-bicicletaria-skate.md`
  - `pipa-verse-npcs-vida.md`
  - `pipa-verse-empinadores-lotados.md`
  - `pipa-verse-escadas-predios.md`
  - `pipa-verse-rede-eletrica.md`
  - `pipa-verse-galinhas.md`
  - `pipa-verse-gatos.md`
  - `pipa-verse-carros-trafego.md`
