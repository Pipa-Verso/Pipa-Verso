# Centro Reelo — o bairro das torres

> Parte do cérebro do mapa de Reelo City. Índice: `00_INDICE.md`. Coordenadas em metros no sistema do Unity: **x = leste**,
> **z = norte**, y = altura. A cena foi lida do disco em 03/12/2026, sem abrir o Unity. As descrições de forma, cor e conteúdo vêm
> dos geradores e das memórias do projeto. Quando um dado vem só do **nome dos objetos** da cena, isso está escrito.

## Resumo

O Centro Reelo fica no **nordeste da cidade**, na caixa x 172…508, z 180…506. O anel viário passa um pouco fora dela: x 208…534,
z 213…528. Tem uns **330 × 323 m** e cara de **centro de capital brasileira**.

- **No meio:** 12 torres de 12 a 30 andares, de 40 a 100 m de altura.
- **Em volta:** prédios de 2 a 10 andares com comércio no térreo, em 21 quadras.
- **Ruas:** uma Avenida Central norte–sul e um **bulevar triplo** leste–oeste com dois canteiros de palmeiras, cercados por um
  **anel viário**.
- **No jogo:**
  - é o bairro com **mais gente** de dia (perfil "financeiro");
  - as **12 torres têm elevador** até o topo, o que dá os pontos mais altos da cidade para soltar pipa;
  - tem 8 **terraços com escada** e banco;
  - tem uma **Reelo Bikes**, uma **Reelo Skate** e uma **pista de skate**;
  - tem cinco térreos com **interior mobiliado**: pipas, roupas, lanchonete, oficina e a sede da Linha de Frente.
- **Na história:** na Bíblia Mestra Parte 3, as lojas do Centro vendem os **níveis 8–10**. A missão diária de quarta é **"Um recado no
  Centro Reelo"**: levar um recado ao Seu Antônio.

Não há casas no Centro. As 12 casas mais próximas ficam do outro lado da Av. Oeste, em x ≈ 162, z 443–528, na zona "Quadras ao
noroeste de Centro" (ver `inventario\casas.md`).

## Como chegar

| De onde | Caminho | Entra no Centro por |
|---|---|---|
| **Vila do Reelo** (nascimento em 4; 56,5) | Avenida Central Reelo (z = 188) para leste até x 369 | Ligação Centro 31: a **Av. Central** sobe do sul. Tem semáforo em (369; 188) e em (369; 214,5), no Anel Sul |
| **Arena Reelo** (sul) | Ligação Arena 27 (x 369, z 157→188) | O mesmo acesso sul da Av. Central. Também entram as ligações 38 (x 265) e 39 (x 474), da Av. Central Reelo até o Anel Sul |
| **Laje Nova** (oeste) | Av. Oeste (x = 180) | **Bulevar** (Ligação 28, z 407, semáforo em 180; 406,9 e em 208; 406,9), Ligação 33 (z 270 → Rua SO_h5) e Ligação 32 (z 479, vinda da Rua_local_3 → Rua NO_h1a) |
| **Parque Solto / Praça do Vento** (leste) | Av. Leste (x = 562) | **Bulevar** (Ligação 29, z 407, semáforo em 533,6; 406,9). Ele continua até o Parque pela Ligação Parque Solto 18. Também entram as ligações 34 (z 479) e 35 (z 270) |
| Cantos | Pernas diagonais das rotatórias das esquinas | Ligações canto 91 (NE, até 562; 559), 92 (SO, até 180; 188) e 93 (SE, até 562; 188) |

**Vizinhos:**

- **Oeste:** quadras de casas e a Laje Nova, depois da Av. Oeste.
- **Sul:** a Arena, depois da Av. Central Reelo.
- **Leste:** a Av. Leste, depois o Parque Solto (nordeste) e a Praça do Vento (sudeste).
- **Norte:** a Avenida Perimetral (z 559) e o morro com floresta.

Atravessar o Centro **correndo** leva cerca de **1 minuto**:

| Rota | Comprimento | Correndo |
|---|---|---|
| Norte–sul | 321 m | 62 s |
| Leste–oeste | 328 m | 63 s |
| Alternativa pelas ruas do oeste | 424 m | 82 s |
| Alternativa pelo leste | 461 m | 89 s |

Os tempos foram calculados com a corrida de 5,2 m/s e não foram cronometrados no Play. Fonte: `tools\centro\centro_dados.json`,
campo `rotas`.

---

## 1. Como o Centro foi feito (para entender os nomes da cena)

1. **05/10/2026 — gerador do Blender.**
   - O Centro foi gerado por `tools\centro\gerar_centro_blender.py`, a partir da vista de cima enviada pelo Eduardo.
   - Arquivo: `cenarios\Mapa Relo City\Centro\Centro_Reelo.blend`.
   - O gerador fez 120 prédios `Predio_Q<quadra>_<nº>`, 12 `Torre_T<n>_<quadrante>_<estilo>`, 8 `Terraco_0n`, ruas, calçadas,
     canteiros, postes e árvores.
   - Coordenada do Blender + (371; 371,5) = coordenada do Unity.
   - Pé-direito: térreo 4,2 m; andares 3,0 m nos prédios e 3,3 m nas torres. Calçada de 3,2 m de largura e 0,15 m de altura.
2. **09/10 — elevadores.**
   - Saíram as 111 escadas de agarrar do Centro.
   - As torres ganharam entrada, recepção e elevador. As peças originais delas (corpo, janelas, marquise, térreo) ficaram **desligadas**
     (INATIVO). No lugar ficou a versão com o corte da entrada, `Elevadores_Torres/Elevador_Tn/SM_Torre_Tn`, igual por fora.
3. **19/10 — troca dos prédios comuns.**
   - 42 `Predio_Q*` foram trocados por **prédios baixados do Sketchfab com cara de Brasil**. Hoje são 36 objetos em `PrediosNovos`.
   - 45 `Predio_Q*` foram **refeitos realistas** por `tools\predios_centro\b_predio_real.py`, no mesmo lote, altura e frente. Hoje são os
     45 de `PrediosReais`.
   - Ficaram como estavam só 7 prédios protegidos, os que têm interior ou lojas.
4. **Nov/2026 — versões leves (low poly).** Todos os prédios novos e reais viraram `LP_…`, com LOD0 e LOD1.
5. **Regra do Eduardo (19/10, repetida em 13/11):** as **torres ficam como estão**. Não se propõe fachada nova nem troca. A única exceção
   foi em 02/12: cortar só a parede escondida atrás dos vidros, por causa do vidro tremendo.

---

## 2. As 12 torres (Torre_T1 … Torre_T12)

**O que todas têm:**

- **Térreo:** 4,2 m de pé-direito.
- **Andares:** 3,3 m cada.
- **Platibanda:** 1,2 m.
- **Marquise de concreto claro (#d9d4c7):** projeta 1,5 m sobre a calçada, em volta da torre, na altura de 4,2 m.
- **No topo:** casa de máquinas de 3 m e uma **caixa-d'água azul de fibra** (`CaixaDagua`, o único pedaço original ainda ligado).
- **Térreo de lojas** (`Terreo_lojas`): vitrines de vidro claro (#8fb7d6) com esquadria branca e escura, nas faces que dão para a rua.
  - Têm: T3, T4, T6, T7, T10, T11, T12.
  - Não têm: T1, T2, T5, T9 e a T8, que tem uma base comercial cilíndrica.
  - É só cenário: o jogador não entra nessas lojas.
- **Entrada da torre:** porta de vidro automática, que abre com o jogador a menos de 3 m.
- **Recepção:** balcão de recepção vazado, sofá e três luzes no forro a 3,6 m. Os modelos são do Eduardo: `Elementos Cenario\Dentro das
  torres\`, `balcao_recepcao_vazado_t3.glb` e `sofa_t3.glb`.
- **Elevador:** modelo `Elevator_t3` do Eduardo, com cabine fechada e só duas paradas, **térreo e topo**. Ao lado da porta fica uma
  botoeira de inox a 1,10 m.
- **Como o jogador usa o elevador** (`Scripts\Centro\ElevadorTorre.cs`):
  1. Aperta **E** na botoeira.
  2. A tela escurece.
  3. Em ≈ 0,65 s ele aparece **no topo da torre**, saindo pela casa de máquinas oca, de costas para a porta, que fecha atrás dele.
  4. Para voltar, faz o mesmo no topo.
  - Montado na bike ou no skate, o E também vale. A bike fica estacionada no térreo.
- **No mapa (GPS):** cada torre tem um ícone `torre_Tn`, posto na porta de entrada (`reelo_city.json`, pois `torre_T1`…`torre_T12`).
  A T3 aparece como "a mais alta".
- **Vento (só nos dados):** cada torre tem duas "esquinas de vento", com rajada de fator 1,4 nas quinas (`centro_dados.json`).
  **O jogo ainda não usa zonas de vento** (`Vento.cs` é global, segundo a planta técnica).

**Estilos e cores** (do gerador, `gerar_centro_blender.py`):

- **bege com bandas:** parede bege (#e4d6b8). Em cada andar, uma faixa de janela contínua de vidro azul (#2d4f7c) com 1,7 m de altura.
  Pilastras salientes a cada 6 m, até a platibanda.
- **vidro cinza:** como a bege, mas com a parede cinza-clara (#b7b3aa).
- **cinza com janelas:** parede cinza-clara com **janelas soltas** de 1,3 × 1,6 m, uma a cada ~2 m.
- **vidro escuro:** pele inteira de vidro azul-marinho quase preto (#17263f). Montantes brancos verticais a cada ~2,4 m e friso branco
  em cada laje. A casa de máquinas é cinza.
- **redonda:** cilindro bege com faixas contínuas de janela e friso verde (#2e7d5b) em cada andar. Base comercial cilíndrica de 4,6 m.
  No topo, um tambor com faixa de vidro e uma **cúpula laranja** (#e07a2b).

| Torre | Objeto na cena | Centro (x, z) | Pegada | Andares | Altura da laje (com topo) | Estilo / cor | Entrada (face → ponto do GPS) | Quadra |
|---|---|---|---|---|---|---|---|---|
| **T1 — Torre Bege (NO)** | `Torre_T1_NO_torre_bege` | (303, 467) | 26,8 × 24,7 m | 28 | 93,3 m (96) | bege com bandas | leste → (319, 467) | Q21 |
| **T2 — Torre de Vidro Média (NO)** | `Torre_T2_NO_torre_vidro_media` | (250, 457) | 19,5 × 15,6 m | 15 | 50,4 m (53) | vidro cinza: parede cinza + bandas de vidro | leste → (262, 457) | Q20 |
| **T3 — Torre de Vidro Escura (NE)** | `Torre_T3_NE_torre_vidro_escura` | (414, 464) | 23,4 × 27,3 m | **30** | **99,9 m (103) — a mais alta** | vidro escuro, montantes brancos | norte → (414, 481) | Q22 |
| **T4 — Torre Jardim (NE)** | `Torre_T4_NE_torre_jardim` | (452, 452) | 21,1 × 20,3 m | 20 | 66,9 m (70) | bege com bandas (sem descrição de jardim nas fontes) | leste → (465, 452) | Q22 |
| **T5 — Torre Baixa (NE)** | `Torre_T5_NE_torre_baixa` | (392, 446) | 17,7 × 23,4 m | 12 | 40,5 m (44) — a mais baixa | cinza com janelas soltas | oeste, para a Av. Central → (380, 446) | Q22 |
| **T6 — Torre do Bulevar (SO)** | `Torre_T6_SO_torre_bulevar` | (284, 378) | 26,0 × 24,4 m | 24 | 80,1 m (83) | bege com bandas, de frente para o bulevar | sul → (284, 363) | Q15 |
| **T7 — Torre Azul (SO)** | `Torre_T7_SO_torre_azul` | (330, 357) | 26,0 × 19,5 m | 15 | 50,4 m (53) | vidro cinza (bandas de vidro azul em parede cinza) | oeste → (315, 357) | Q15 |
| **T8 — Torre Redonda (SE)** | `Torre_T8_SE_torre_redonda` | (449, 375) | cilindro Ø ≈ 18,7 m | 22 | 73,5 m + cúpula (≈ 83) | redonda, cúpula laranja | sul, com volume de entrada saliente de 8 m → (449, 361); sai no topo pelo tambor da cúpula | Q16 |
| **T9 — Torre Escura (SE)** | `Torre_T9_SE_torre_escura` | (497, 340) | 28,6 × 24,7 m | 18 | 60,3 m (63) | vidro escuro | norte → (497, 355) | Q14 |
| **T10 — Torre Bege Sul (SE)** | `Torre_T10_SE_torre_bege_sul` | (449, 289) | 28,6 × 28,6 m | 20 | 66,9 m (70) | bege com bandas | sul → (449, 272) | Q10 |
| **T11 — Torre Leste (SO)** | `Torre_T11_SO_torre_leste` | (351, 292) | 16,1 × 33,3 m (comprida norte–sul) | 16 | 53,7 m (57) | bege com bandas | leste, para a Av. Central → (361, 292) | Q8 |
| **T12 — Torre da Avenida (SE)** | `Torre_T12_SE_torre_av` | (397, 345) | 23,4 × 19,5 m | 18 | 60,3 m (63) | cinza com janelas soltas | sul → (397, 333) | Q16 |

Sobre a tabela:

- A coluna de altura traz o cálculo do gerador: 4,2 + 3,3 × (andares − 1). Entre parênteses vai a altura total medida na cena,
  em `tools\agentes_12-11\t25_predios\dump.txt`.
- A face de entrada foi tirada do ponto do GPS. O x do manifesto é invertido.
- O elevador de cada torre é `Bairro_Centro/Elevadores_Torres/Elevador_Tn`. Cada um tem `SM_Torre_Tn`, três `Luz_Recepcao` e duas
  luzes de cabine (`Luz_Cabine_Terreo` e `Luz_Cabine_Topo`). A luz do topo está entre y 42,9 (T5) e 102,2 (T3).
- **História:** a missão antiga "pegue o elevador", da T3, com a pipa presa no topo em (408; 100; 455), foi **apagada** em 19/10 com
  a missão da demo (`Missao.cs`). Hoje o elevador é só exploração e ponto alto para pipa.
- **Marcos de orientação:**
  - a T3, a mais alta, escura, no nordeste da Av. Central;
  - a T8, redonda com cúpula laranja, no sudeste do cruzamento;
  - a T1, bege alta, no noroeste;
  - a T6, bege, no oeste do bulevar.

---

## 3. Os 7 prédios protegidos (Predio_Q##_###, do gerador original)

Os 7 continuam com as peças do gerador:

- **Fachada:** corpo de reboco pintado, janelas, sacadas.
- **Térreo comercial:** vitrines (`Terreo_lojas`) e toldos coloridos (`Toldos`).
- **Topo:** casa de máquinas e caixa-d'água azul.
- **Escada de agarrar:** desligada (`EscadaMao` INATIVO). O telhado deles não tem acesso.

Os cinco interiores foram sorteados em 05/10, por posição, entre "LojaPipas, LojaRoupas, Lanchonete, Oficina, SedeLinhaFrente". Eles
têm:

- porta real de 1,6 × 2,6 m, duas vitrines de vidro transparente com batentes escuros;
- duas lâmpadas e um ventilador no teto, e um relógio de parede.

**Nas fontes não há vendedor nem função de jogo programada para esses cinco interiores.** O jogador pode entrar, mas eles são cenário.
As lojas com menu do Centro são a Reelo Bikes e a Reelo Skate, na seção 4.

### Predio_Q21_045 — Loja de pipas e linhas (interior)

- **Posição:** (350, 438).
- **Tamanho:** 13,6 × 21,0 m; 5 andares; 16,4 m.
- **Onde fica:** quadra Q21, na Av. Central, quadra norte. A porta (`Porta.038`) fica na face sul, em (350; 427), virada para o
  bulevar e a avenida.
- **Dentro** (nomes dos objetos):
  - `Balcao_base` com `Caixa_registradora` e `Radio`;
  - `Tesoura_grande` sobre o balcão;
  - 2 `Painel_perfurado` de parede;
  - 3 `Cesto_redondo` com `Varetas_bambu`;
  - mesa com `Papel_seda` e `Cones_linha` (carretéis);
  - 2 `Cesto_quadrado` e 2 `Engradado_madeira` empilhados;
  - piso de madeira.
- **Indica:** loja de material de pipa (seda, varetas, linha). No gerador o tipo é `LojaPipas`.
- **Por fora:** sacadas (`Sacadas.008`) e toldos.

### Predio_Q9_013 — Loja de roupas (interior)

- **Posição:** (387, 286).
- **Tamanho:** 10,3 × 18,2 m; 7 andares; 22,4 m.
- **Onde fica:** quadra Q9, na **calçada leste da Av. Central**, quadra sul. Portas em (387; 277), para o sul, e em (392; 286),
  para o leste.
- **Dentro:**
  - `Arara1`, `Arara2`, `Arara3`;
  - 2 `Busto` de costura na vitrine;
  - `Espelho`, 2 `Provador`, `Expositor_chinelos`, `Cabideiro_parede`;
  - mesa com 2 `Pilhas_roupas`;
  - `Balcao_base` com `Caixa_registradora`;
  - piso de porcelanato claro.
- **Indica:** loja de roupas e chinelos. No gerador o tipo é `LojaRoupas`.

### Predio_Q7_024 — Lanchonete (interior)

- **Posição:** (327, 285).
- **Tamanho:** 13,0 × 15,4 m; 3 andares; 10,4 m.
- **Onde fica:** quadra Q7, na esquina do quadrante sudoeste. A porta fica em (327; 278), para o sul, rua SO_h5.
- **Dentro:**
  - balcão de 5 m com `Caixa_registradora` e `Filtro_barro`;
  - 5 banquetas `Banco_madeira1` no balcão;
  - `Quadro_negro` de cardápio;
  - 2 mesas com `Banco_madeira2`;
  - 3 `Engradado_plastico` de bebida;
  - piso xadrez.
- **Indica:** lanchonete ou boteco de esquina. No gerador o tipo é `Lanchonete`.

### Predio_Q4_018 — Oficina (interior)

- **Posição:** (466, 256).
- **Tamanho:** 18,1 × 16,0 m; 4 andares; 13,4 m.
- **Onde fica:** quadra Q4, numa rua lateral do quadrante sudeste, perto do Anel Sul.
- **Dentro:**
  - 2 bancadas (`Bancada_base` de metal e `Bancada_tampo` de madeira);
  - 2 `Painel_perfurado` de ferramentas, cada um com `Tesoura_grande` e `Cones_linha`;
  - 2 `Armario` de metal;
  - 2 feixes de `Varetas_bambu`, `Quadro_avisos`, 3 `Engradado_madeira`;
  - mesa com 2 `Banco_madeira1`;
  - piso de cimento.
- **Indica:** oficina de montagem e conserto de pipas, com linha, varetas e tesoura. No gerador o tipo é `Oficina`.

### Predio_Q4_015 — Sede da Linha de Frente (interior)

- **Posição:** (390, 257).
- **Tamanho:** 15,0 × 13,0 m; 5 andares; 16,4 m.
- **Onde fica:** quadra Q4, quadrante sul, logo a leste da Av. Central. A porta fica em (383; 257), para o oeste, a avenida.
- **Dentro:**
  - salão de treino com `Tatame` verde e `Quadro_negro`;
  - `Quadro_avisos`;
  - 3 `Banco_madeira2` encostados na parede;
  - 2 `Engradado_plastico`;
  - `Divisorias`: parede com porta que separa **2 salas reservadas** no fundo. Cada sala tem uma mesa com 2 bancos.
- **Indica:** sede de um grupo ou equipe; o salão serve para treino e reunião. No gerador o tipo é `SedeLinhaFrente`. O nome vem do
  documento de referência do Centro: "Sede da Linha de Frente — edifício reconhecível no núcleo, entrada independente, espaço de treino
  e salas reservadas".

### Predio_Q15_044 — prédio das lojas Reelo Bikes e Reelo Skate

- **Posição:** (352, 351).
- **Tamanho:** 9,0 × 25,9 m; 4 andares; 13,4 m.
- **Onde fica:** quadra Q15, na **calçada oeste da Av. Central**, logo ao sul do cruzamento com o bulevar.
- **Peças:** corpo, janelas, sacadas, térreo de lojas, portas em (357; 351), para o leste, e em (352; 338), para o sul. Não tem interior
  do gerador.
- **Uso:** no térreo, na face leste (x 357, para a avenida), ficam as duas lojas Reelo descritas na seção 4.

### Predio_Q21_115 — prédio comum

- **Posição:** (338, 492).
- **Tamanho:** 11,4 × 13,0 m; 10 andares; 31,4 m.
- **Onde fica:** quadra Q21, perto do Anel Norte, a oeste da Av. Central.
- **Peças:** só corpo, casa de máquinas e caixa-d'água. Não tem interior.

**Removidos e desligados que não existem mais na cena** (não procurar):

- Saíram na reforma das ruas de 07/10 (`malha_viaria.json`, `_predios_removidos`): Predio_Q20_063, Q22_056, Q22_074, Q25_053, Q7_080 e o
  Terraco_06.
- Saiu para dar lugar à pista de skate: Predio_Q16_091.

---

## 4. Lojas Reelo do Centro e pista de skate

As lojas foram aprovadas e integradas em 17/10, e testadas no Play. Elas ficam no **térreo do Predio_Q15_044**, de frente para a
**Av. Central** (calçada oeste), com as portas viradas para o leste.

### Reelo Bikes — Centro (bicicletaria)

- **Objeto:** `Lojas_Rodas/PF_loja_bikes_centro` (malha `SM_Shop_ReeloBikes_Centro`).
- **Posição:** (357, 343).
- **Por fora:** fachada **verde e amarela**, marquise de ACM com **corrente de bicicleta** decorando. Variante "Centro" com parede de
  4,35 m e placa a 2,75 m.
- **Dentro:**
  - **5 BMX penduradas** e painel de peças;
  - oficina com cavalete (calibrador) e paraciclo;
  - TV "MANOBRAS";
  - balcão com caixa;
  - 3 luzes no teto.
- **Interação:** a porta de vidro abre sozinha. No balcão, **E = comprar**.
  - Vende peças de BMX (7 tipos em 4 níveis, que mudam aparência e desempenho), manobras de bike e cores.
  - Preços: 300/600 Coins, 100 Rubis.
- **Quem fica lá:** `Moradores/Vendedor da Reelo Bikes Centro`, em (353,6; 340,1), atrás do balcão.
  - É um avatar Genies com a camisa da loja; o rig se chama `seu_carlos`.
  - Também é o "mecânico da bicicleta" das missões diárias, quando é o mais perto (`JogoDiarias.VendedorBikes`).
- **No mapa:** marcador `Pontos/loja_bikes_centro`.

### Reelo Skate — Centro

- **Objeto:** `Lojas_Rodas/PF_loja_skate_centro` (malha `SM_Shop_ReeloSkate_Centro`).
- **Posição:** (357, 358), logo ao norte da bicicletaria.
- **Por fora:** fachada **roxa e amarela**, marquise quadriculada.
- **Dentro:**
  - **parede com 18 shapes**;
  - painel de trucks, rodas, rolamentos e lixas;
  - balcão de vidro, **funbox** e TV "MANOBRAS";
  - 3 luzes.
- **Interação:** balcão com **E = comprar**. Vende peças de skate (5 tipos em 4 níveis), visual e as 31 manobras de skate do catálogo.
- **Quem fica lá:** `Moradores/Vendedor da Reelo Skate Centro`, em (353,6; 354,9), avatar Genies com a camisa da loja.
- **No mapa:** marcador `Pontos/loja_skate_centro`.

### Pista de skate do Centro

- **Objeto:** `Lojas_Rodas/PF_pista_skate_centro` (malha `SM_Pista_PISTA_SkateReelo`).
- **Posição:** centro em **(419, 377)**, quadra Q16, logo ao sul do bulevar e a leste da Av. Central, entre a T12 e a T8.
- **Material:** concreto realista (ambientCG Concrete034) e metal (Metal032).
- **Obstáculos com grind** (`Grind/…`, 13 trilhos):
  - escada com corrimão e borda;
  - **2 quarter pipes**, oeste e leste, com coping;
  - um bank;
  - um ledge duplo;
  - um manual pad;
  - funbox com rail e bordas;
  - flatbar.
- `Obstaculo_Moradores` tira a pista do caminho dos NPCs.
- **No mapa:** marcador `Pontos/pista_skate_centro`.
- **Fonte:** memória `pipa-verse-bicicletaria-skate`.

---

## 5. Terraços acessíveis (Terraco_01 … Terraco_08)

Os terraços foram feitos em 05/10 (`tools\centro\terracos.py`). Cada um é um **anexo baixo** colado num prédio, com:

- **laje-terraço** a **3 m** ou a **6 m** do chão;
- **escada de laje externa** (`EscadaLaje`): 0,9 m de largura, piso 0,27 m, espelho 0,1875 m, 16 degraus por lance, patamar de 0,9 m na
  virada;
- **corrimão** (`Corrimao`);
- **vão de 0,9 m** na mureta para entrar;
- **porta** (`Porta`), **banco** (`Banco`) e vaso em cima.

Cada terraço era um "ponto de pipa", e o corrimão da escada é **trilho de grind** de skate/BMX (`Grind_Cidade/Grind_rail_Corrimao*`).

| Terraço | Objeto | Posição (x, z) | Altura da laje | Banco em | Perto de |
|---|---|---|---|---|---|
| Terraço 01 | `Terraco_01` | (424, 490) | 3 m | (422; 486) | quadra Q22 norte, perto do LP_15 e da T3 |
| Terraço 02 | `Terraco_02` | (246, 245) | 6 m | (248; 248) | quadra Q3, entre o LP_95 e o LP_117 (kelowna) |
| Terraço 03 | `Terraco_03` | (437, 319) | 3 m | (440; 321) | quadra Q10, entre o LP_sanzio, o LP_73 e a T10 |
| Terraço 04 | `Terraco_04` | (518, 300) | 6 m | (521; 304) | borda leste, quadra Q11, perto do Anel Leste |
| Terraço 05 | `Terraco_05` | (430, 445) | 3 m | (428; 442) | quadra Q22, junto ao LP_Predio_Q22_067, a oeste da T4 |
| Terraço 07 | `Terraco_07` | (395, 363) | 3 m | (392; 360) | quadra Q16, entre a T12 e a pista de skate |
| Terraço 08 | `Terraco_08` | (485, 450) | 6 m | (482; 452) | quadra Q23, junto ao LP_B58 |

O Terraco_06, que ficava em (326; 505), foi removido em 07/10 para abrir a rua NO_h1b até o anel.

Os **8 + 10 pontos de soltar pipa** do projeto ficam só em `centro_dados.json` (`pontos_pipa`). Na cena não há objeto de "ponto de pipa".
No projeto eles são:

- os 8 terraços (o 06 já foi removido);
- 10 pontos no chão aberto, por exemplo: canteiro do bulevar em (358; 398), (528; 410), (464; 408) e (262; 410); pátio em (356; 321);
  (524; 352); (271; 487); (255; 351); (313; 489); (437; 470).

---

## 6. Prédios realistas — PrediosReais (45)

São os prédios antigos do gerador **refeitos com fachada de prédio brasileiro** em 19/10 (`tools\predios_centro\b_predio_real.py`),
aprovados pelo Eduardo ("Aprovados"). Hoje estão na versão leve `LP_Predio_Q…`, com LOD0 e LOD1.

**Como são todos:**

- **Paredes:**
  - reboco pintado em 10 cores: areia, branco-gelo, amarelo-claro, salmão, verde-claro, cinza, azul-claro, laranja-claro, terracota-claro e
    creme;
  - **janelas em vão de verdade**: recuadas 15 cm, com requadro, peitoril de granito, esquadria de alumínio de correr com 2 folhas e vidro;
  - **grade** nas janelas do 1º e do 2º andar;
  - **ar-condicionado** em parte das janelas;
  - faixa de laje aparente em cada andar;
  - em cerca de metade dos prédios com 4 andares ou mais, **sacadas com guarda-corpo** de barras.
- **Térreo:**
  - lojas com **porta de aço de enrolar** (frisada; umas abertas, outras fechadas) ou vitrine;
  - **placa** colorida (vermelha, azul, amarela, verde, laranja ou roxa) e marquise;
  - porta do prédio com grade;
  - revestimento de pedra até 1,1 m.
- **Cobertura:** platibanda com rufo, **caixa-d'água azul de fibra**, casa de máquinas, antena.
- **Altura:** térreo de 4,2 m e andares de 3 m.
- **Por dentro:** nada. São só fachada; o jogador não entra e o telhado não tem escada.
- **Frente:** a face da porta e das lojas, tirada do giro do objeto. A cor de cada prédio é sorteada no gerador e **não está registrada por
  prédio** nas fontes.

| Quadra | Objeto na cena | Posição (x, z) | Pegada (m) | Altura (m) | Andares | Frente |
|---|---|---|---|---|---|---|
| Q3 | `LP_Predio_Q3_030` | (226, 232) | 13 × 20 | 13.3 | 4 | sul |

| Q3 | `LP_Predio_Q3_032` | (269, 229) | 19 × 15 | 19.4 | 6 | sul |

| Q3 | `LP_Predio_Q3_034` | (316, 230) | 26 × 16 | 16.4 | 5 | sul |

| Q3 | `LP_Predio_Q3_106` | (275, 255) | 22 × 18 | 22.4 | 7 | norte |

| Q3 | `LP_Predio_Q3_108` | (327, 255) | 16 × 18 | 19.4 | 6 | norte |

| Q4 | `LP_Predio_Q4_036` | (391, 228) | 17 × 13 | 19.4 | 6 | oeste |

| Q4 | `LP_Predio_Q4_038` | (433, 229) | 16 × 14 | 19.4 | 6 | sul |

| Q4 | `LP_Predio_Q4_040` | (480, 231) | 12 × 18 | 13.3 | 4 | sul |

| Q4 | `LP_Predio_Q4_041` | (502, 229) | 25 × 14 | 7.3 | 2 | sul |

| Q6 | `LP_Predio_Q6_110` | (229, 301) | 13 × 10 | 19.4 | 6 | norte |

| Q6 | `LP_Predio_Q6_111` | (246, 302) | 15 × 8 | 22.4 | 7 | norte |

| Q7 | `LP_Predio_Q7_025` | (329, 307) | 11 × 17 | 19.4 | 6 | leste |

| Q7 | `LP_Predio_Q7_086` | (300, 327) | 13 × 21 | 16.4 | 5 | leste |

| Q7 | `LP_Predio_Q7_096` | (283, 283) | 21 × 16 | 16.4 | 5 | sul |

| Q9 | `LP_Predio_Q9_014` | (389, 309) | 8 × 22 | 22.4 | 7 | leste |

| Q10 | `LP_Predio_Q10_103` | (416, 346) | 9 × 21 | 16.4 | 5 | sul |

| Q11 | `LP_Predio_Q11_021` | (485, 298) | 11 × 16 | 25.4 | 8 | norte |

| Q11 | `LP_Predio_Q11_098` | (492, 280) | 24 × 9 | 19.4 | 6 | oeste |

| Q12 | `LP_Predio_Q12_028` | (286, 348) | 24 × 13 | 13.3 | 4 | norte |

| Q12 | `LP_Predio_Q12_081` | (279, 332) | 18 × 12 | 16.4 | 5 | oeste |

| Q13 | `LP_Predio_Q13_076` | (252, 330) | 14 × 22 | 13.3 | 4 | leste |

| Q14 | `LP_Predio_Q14_116` | (496, 321) | 15 × 8 | 28.4 | 9 | sul |

| Q14 | `LP_Predio_Q14_118` | (521, 328) | 8 × 18 | 19.4 | 6 | leste |

| Q15 | `LP_Predio_Q15_102` | (335, 340) | 20 × 8 | 16.4 | 5 | sul |

| Q17 | `LP_Predio_Q17_077` | (253, 378) | 13 × 15 | 19.4 | 6 | leste |

| Q18 | `LP_Predio_Q18_026` | (487, 375) | 15 × 16 | 22.4 | 7 | sul |

| Q18 | `LP_Predio_Q18_092` | (504, 380) | 12 × 14 | 19.4 | 6 | norte |

| Q20 | `LP_Predio_Q20_029` | (227, 467) | 17 × 12 | 16.4 | 5 | oeste |

| Q20 | `LP_Predio_Q20_113` | (275, 456) | 9 × 16 | 19.4 | 6 | leste |

| Q21 | `LP_Predio_Q21_023` | (332, 466) | 14 × 15 | 13.3 | 4 | norte |

| Q21 | `LP_Predio_Q21_046` | (349, 463) | 17 × 14 | 7.3 | 2 | leste |

| Q21 | `LP_Predio_Q21_047` | (351, 492) | 13 × 12 | 13.3 | 4 | leste |

| Q21 | `LP_Predio_Q21_048` | (350, 508) | 15 × 13 | 22.4 | 7 | leste |

| Q21 | `LP_Predio_Q21_050` | (294, 494) | 17 × 21 | 28.4 | 9 | oeste |

| Q21 | `LP_Predio_Q21_055` | (309, 514) | 17 × 12 | 22.4 | 7 | norte |

| Q21 | `LP_Predio_Q21_065` | (333, 434) | 17 × 15 | 19.4 | 6 | sul |

| Q22 | `LP_Predio_Q22_067` | (435, 431) | 15 × 10 | 25.4 | 8 | sul |

| Q22 | `LP_Predio_Q22_073` | (392, 467) | 18 × 15 | 13.3 | 4 | norte |

| Q22 | `LP_Predio_Q22_093` | (457, 473) | 13 × 16 | 22.4 | 7 | leste |

| Q23 | `LP_Predio_Q23_120` | (515, 447) | 18 × 11 | 13.3 | 4 | leste |

| Q25 | `LP_Predio_Q25_052` | (244, 511) | 11 × 16 | 7.3 | 2 | norte |

| Q25 | `LP_Predio_Q25_100` | (226, 495) | 17 × 14 | 10.3 | 3 | oeste |

| Q25 | `LP_Predio_Q25_101` | (246, 490) | 17 × 10 | 22.4 | 7 | sul |

| Q26 | `LP_Predio_Q26_082` | (485, 492) | 13 × 14 | 31.4 | 10 | sul |

| Q26 | `LP_Predio_Q26_083` | (505, 489) | 23 × 8 | 13.3 | 4 | sul |

Sobre a tabela:

- Altura e pegada vêm de `tools\centro\centro_dados.json`.
- Andares = 1 + (altura − 4,35) / 3.

---

## 7. Prédios baixados — PrediosNovos (36)

Em 19/10 o Eduardo mandou trocar os prédios low poly por **modelos grátis do Sketchfab com "cara de prédio brasileiro"**, sem repetir
nenhum. Ele reprovou a 1ª seleção, que tinha Hong Kong, Nova York, Londres e prédios soviéticos.

- **Seleção:** `tools\predios_centro\br_selecao.json`.
- **Arquivos:** `cenarios\Casas\Predios\<nº>_<nome>.glb`. Os créditos (CC-BY, a pôr no jogo) estão em `CREDITOS.txt`, na mesma pasta.
- **Distribuição nos lotes:** `tools\predios_centro\distribuicao.json` e `distribuicao2.json`.
- **Nomes:** o nome do objeto é o nome do modelo no Sketchfab. "T31_…" é o mesmo modelo renomeado na otimização, por exemplo
  `T31_B116` = `B116_edificio_residencial_costa`.
- **Por dentro e no topo:** nenhum tem interior nem acesso ao telhado.
- **Medidas:** altura e pegada foram medidas na cena (`t25_predios\dump.txt`); os andares são estimados por altura ÷ 3.
- **Aparência:** a única descrição de cada um é o **nome do modelo**. Não há foto descrita nas fontes, salvo o que está anotado na tabela.

| Quadra | Objeto na cena (`PrediosNovos/…`) | O que o nome diz | Posição (x, z) | Pegada (m) | Altura (m) | ≈ Andares | Frente |
|---|---|---|---|---|---|---|---|
| Q3 | `LP_117_kelowna_3d_residential_tower_demo_okn3d` | torre residencial moderna | (248, 256) | 26 × 25 | 45 | 15 | norte |
| Q3 | `LP_167_a_bim_solution_residential_building_mode` | prédio residencial (modelo BIM) | (302, 255) | 25 × 20 | 34 | 11 | norte |
| Q3 | `LP_95_residential_complex_modern_apartment_bui` | conjunto residencial moderno | (251, 232) | 21 × 15 | 28 | 9 | sul (Anel Sul) |
| Q3 | `LP_T31_131` | "Edificio Colón" | (349, 258) | 13 × 9 | 25 | 8 | leste |
| Q3 | `LP_T31_B143` | "fachada sin mantenimiento" — prédio de fachada desgastada | (291, 230) | 20 × 17 | 25 | 8 | sul |
| Q3 | `LP_T31_B261` | residencial moderno de fachada curva | (226, 257) | 15 × 17 | 16 | 5 | norte |
| Q4 | `LP_111_residential_complex_modern_apartment_bui` | conjunto residencial moderno, alto | (457, 234) | 27 × 22 | **57** | 19 | sul |
| Q4 | `LP_190_building` | prédio | (490, 254) | 17 × 19 | 13 | 4 | norte |
| Q4 | `LP_203_genipabu_build` | "Genipabu" — bloco baixo e comprido | (415, 250) | 35 × 22 | 11 | 3 | norte |
| Q4 | `LP_T31_53` | prédio de apartamentos antigo | (412, 232) | 14 × 13 | 16 | 5 | sul |
| Q4 | `LP_T31_B263` | apartamento moderno | (504, 259) | 13 × 13 | 13 | 4 | norte |
| Q6 | `LP_83_residential_complex_modern_apartment_bui` | conjunto residencial moderno | (232, 287) | 30 × 20 | 43 | 14 | leste |
| Q7 | `LP_T31_B356` | prédio de **banco de esquina**, moderno | (307, 285) | 19 × 20 | 10 | 3 | oeste |
| Q10 | `LP_73_residential_complex_modern_apartment_bui` | conjunto residencial grande (3 lotes) | (451, 333) | 33 × 46 | 28 | 9 | norte |
| Q10 | `LP_sanzio_-_predio` | "Sanzio — prédio" (pedido original do Eduardo) | (424, 291) | 20 × 29 | 42 | 14 | oeste |
| Q11 | `LP_B154_predio_2` | prédio baixo | (502, 301) | 17 × 13 | 9 | 3 | norte |
| Q13 | `LP_72_high_rise_office_building` | **prédio de escritórios** | (232, 337) | 18 × 37 | 33 | 11 | oeste (Anel Oeste) |
| Q15 | `LP_248_classic_argentine_corner_building_3d_iso` | **sobrado clássico de esquina** | (307, 388) | 17 × 13 | 8 | 2 | norte (bulevar) |
| Q15 | `LP_libertad_-_edificio_c` | "Libertad — edifício C" (pedido original) | (319, 375) | 24 × 14 | 14 | 4 | norte (bulevar) |
| Q16 | `LP_93_mega_moduler_apartment_building` | prédio modular de apartamentos; janelas vazadas, dá para ver através dele (t25) | (411, 361) | 34 × 22 | 17 | 5 | norte |
| Q16 | `LP_T31_B116` | "edifício residencial Costa" | (389, 380) | 18 × 16 | 37 | 12 | oeste (Av. Central) |
| Q17 | `LP_T31_B262` | prédio residencial | (234, 379) | 21 × 21 | 31 | 10 | norte (bulevar) |
| Q18 | `LP_52_residential` | prédio residencial | (518, 383) | 13 × 16 | 29 | 9 | sul |
| Q20 | `LP_99_tower_residential_modern_apartment_build` | torre residencial moderna | (230, 436) | 26 × 21 | 28 | 9 | oeste (Anel Oeste) |
| Q21 | `LP_118_residential_complex_modern_apartment_bui` | conjunto residencial moderno | (322, 446) | 37 × 19 | 26 | 8 | sul (bulevar) |
| Q21 | `LP_T31_257` | prédio de uso misto, arquitetura patagônica | (291, 514) | 16 × 12 | 22 | 7 | oeste |
| Q22 | `LP_137_pr_dio_para_sketchfab` | prédio baixo e largo (2 lotes) | (443, 500) | 44 × 39 | 8 | 2 | leste |
| Q22 | `LP_15_nine_story_building_of_the_post_soviet` | prédio de 9 andares | (418, 511) | 15 × 23 | 34 | 9–11 | norte (Anel Norte) |
| Q22 | `LP_55_textured_3_story_plaster_building` | **sobrado de reboco de 3 andares** | (414, 431) | 21 × 12 | 10 | 3 | sul (bulevar) |
| Q22 | `LP_T31_B49` | "**edifício abandonado**" | (455, 432) | 14 × 14 | 25 | 8 | sul (bulevar) |
| Q23 | `LP_70_commercial_building` | **prédio comercial muito alto** | (500, 464) | 38 × 20 | **91** | ≈ 30 | norte |
| Q23 | `LP_B58_apartamento_residencial` | apartamento residencial | (488, 433) | 23 × 17 | 24 | 8 | oeste |
| Q25 | `LP_B75_one_facade_building` | prédio estreito de uma fachada | (273, 503) | 7 × 9 | 13 | 4 | leste |
| Q25 | `LP_T31_B156` | "edifício residencial moderno" | (228, 513) | 15 × 15 | 16 | 5 | norte |
| Q26 | `LP_96_background_residential_building_03` | prédio residencial | (496, 511) | 36 × 19 | 27 | 9 | norte |
| — | `LP_residencial_a_beira-mar` | "residencial à beira-mar" (pedido original) | **(−227, 233)** | 22 × 25 | 28 | 9 | sul |

Observações:

- **O LP_70_commercial_building tem 91 m**, quase a altura da T1. É o terceiro volume mais alto do Centro, no canto nordeste (Q23).
- O `LP_residencial_a_beira-mar` está dentro do grupo do Centro, mas na cena fica em **x −227, a oeste da Avenida Perimetral, fora da
  cidade**. Parece fora do lugar; ninguém conferiu.
- Os modelos `3_old_residential_building_4k` e `23_urban_building` estavam na distribuição de 19/10, mas **não existem na cena hoje**.

---

## 8. Quadras (Q1–Q27) — o que tem em cada uma

A numeração vem do gerador (`tools\centro\quadras_centro.json`, convertido para o Unity). Q1, Q2, Q5, Q19, Q24 e Q27 são só tiras de
borda, sem prédio.

| Quadra | Caixa aproximada (x; z) | Onde | O que tem |
|---|---|---|---|
| Q3 | 215–360; 220–267 | sudoeste, entre o Anel Sul e a rua SO_h5 | 5 reais (Q3_030/032/034/106/108), 6 novos (kelowna, BIM, 95, Colón, fachada desgastada, curvo), **Terraço 02** |
| Q4 | 379–527; 220–267 | sudeste, entre o Anel Sul e a SE_h5 | **Sede da Linha de Frente (Q4_015)**, **Oficina (Q4_018)**, 4 reais (036/038/040/041), 5 novos (111 de 57 m, 190, Genipabu, 53, B263) |
| Q6 | 215–261; 274–309 | oeste | 2 reais (Q6_110/111), LP_83 |
| Q7 | 268–337; 274–327 | sudoeste | **Lanchonete (Q7_024)**, 3 reais (025/086/096), banco de esquina B356 |
| Q8 | 344–360; 274–327 | faixa estreita na calçada oeste da Av. Central | **Torre T11** |
| Q9 | 379–395; 274–327 | faixa estreita na calçada leste da Av. Central | **Loja de roupas (Q9_013)**, real Q9_014 (7 andares) |
| Q10 | 402–470; 274–357 | sudeste | **Torre T10**, real Q10_103, LP_sanzio, LP_73, **Terraço 03** |
| Q11 | 477–527; 274–309 | leste | reais Q11_021/098, B154, **Terraço 04** (na borda) |
| Q12 | 268–309; 304–357 | sudoeste | reais Q12_028/081 |
| Q13 | 215–261; 315–357 | oeste | real Q13_076, escritórios LP_72 |
| Q14 | 477–527; 315–357 | leste | **Torre T9**, reais Q14_116/118 |
| Q15 | 268–360; 334–390 | miolo sudoeste, colado no bulevar | **Torres T6 e T7**, real Q15_102, **Predio_Q15_044 com a Reelo Bikes e a Reelo Skate**, sobrado de esquina 248, Libertad |
| Q16 | 379–470; 334–390 | miolo sudeste, colado no bulevar | **Torres T8 (redonda) e T12**, **pista de skate**, **Terraço 07**, LP_93 (modular), B116 (Costa) |
| Q17 | 215–261; 364–390 | oeste do bulevar | real Q17_077, B262 |
| Q18 | 477–527; 364–390 | leste do bulevar | reais Q18_026/092, LP_52 |
| Q20 | 215–274; 424–476 | noroeste | **Torre T2**, reais Q20_029/113, LP_99 |
| Q21 | 281–360; 424–522 | norte, a oeste da Av. Central | **Torre T1**, **Loja de pipas (Q21_045)**, Predio_Q21_115, 7 reais (023/046/047/048/050/055/065), LP_118, T31_257 |
| Q22 | 379–466; 424–522 | norte, a leste da Av. Central | **Torres T3, T4 e T5**, 3 reais (067/073/093), 137 (largo), 15 (9 andares), sobrado 55, edifício abandonado B49, **Terraços 01 e 05** |
| Q23 | 473–527; 424–476 | nordeste | **LP_70 de 91 m**, B58, real Q23_120, **Terraço 08** |
| Q25 | 215–274; 483–522 | canto noroeste | reais Q25_052/100/101, B75 (estreito), B156 |
| Q26 | 473–527; 483–522 | canto nordeste | reais Q26_082 (10 andares)/083, LP_96 |

---

## 9. Ruas, faixas, canteiros, calçadas, árvores e postes

### Como são

- **Asfalto** cinza (Centro: textura ambientCG Asphalt026B).
- **Calçadas** de 3,2 m e 0,15 m de altura, de mosaico claro (Concrete014 no Centro), com meio-fio.
- **Faixas:** brancas e amarelas, e **faixas de pedestre em todas as pernas** dos cruzamentos.
- **Sinalização** no padrão brasileiro (CONTRAN), em `malha_viaria.json`, `_sinais`. Na área do Centro e nas ligações há:
  - 30 **semáforos**;
  - 50 placas **R-1 (PARE)**;
  - 48 placas **R-19 (velocidade máxima)**;
  - 4 placas **R-2 (dê a preferência)**.
- **Cruzamentos com semáforo:**
  - Av. Central × bulevar (369; 407), o principal;
  - Av. Central × Anel Sul (369; 214) e × Anel Norte (369; 527);
  - bulevar × Anel Oeste (208; 407) e × Anel Leste (534; 407);
  - nas avenidas de fora: Av. Oeste em (180; 270), (180; 407) e (180; 479); Av. Central Reelo em (265; 188), (369; 188) e (474; 188).
- **Esquinas do anel:** saem para as 4 rotatórias dos cantos.

**Onde estão os objetos das ruas na cena:**

- No grupo `Bairro_Centro` continuam as peças do gerador: `Rua_*`, `Faixas_*`, `Canteiro_*`, `Calcada_quadra_1…27` e `Asfalto_base`.
- Numa medição de 12/11, quase todos os `Rua_*` e `Faixas_*` estavam com **0 triângulos**, vazios.
- O asfalto, as calçadas e os canteiros que aparecem hoje são as malhas da cidade inteira, em `ReeloCityBairros/MalhaViaria`: `Asfalto`,
  `Calcadas`, `Canteiros_centrais` e outras. Elas foram refeitas em 07/10 com o padrão de avenida.
- As `Calcada_quadra_n` ainda têm malha.

### Lista de ruas

Linha central = eixo da `malha_viaria.json` atual. A largura vem da planta do gerador. Os nomes são os internos: as ruas do Centro **não
têm nome de rua para o jogador** nas fontes.

| Rua (nome interno) | Tipo | Linha central | Largura | Observação |
|---|---|---|---|---|
| **Avenida Central** (`Centro_Av_Central`, `Rua_Av_Central`) | avenida, 4 faixas | x 369, de z 216 a 526 | 18,2 m | Eixo norte–sul. Liga a Av. Central Reelo (sul) ao Anel Norte. Tem palmeiras e árvores nas calçadas e nas esquinas. Na calçada oeste ficam a T11, a Reelo Bikes, a Reelo Skate e a loja de pipas; na leste, a loja de roupas, a T12 e a T5 |
| **Bulevar** (`Centro_Bulevar`) = **Bulevar A + B + C** | avenida com 3 pistas e 2 canteiros | z 407, de x 205 a 537 | 33,3 m no total | Eixo leste–oeste. Continua para fora: Av. Oeste a oeste, Av. Leste e Parque Solto a leste |
| · Bulevar A (`Rua_Bulevar_A_1…4`) | pista norte | z ≈ 416–424 | 7,8 m | |
| · Canteiro 1 (`Canteiro_1_1…4`) | canteiro de grama com palmeiras | z ≈ 408–416 | 7,8 m | |
| · Bulevar B (`Rua_Bulevar_B_1…4`) | pista do meio | z ≈ 401–407 | 6,8 m | |
| · Canteiro 2 (`Canteiro_2_1…4`) | canteiro de grama com palmeiras | z ≈ 395–401 | 5,7 m | |
| · Bulevar C (`Rua_Bulevar_C_1…4`) | pista sul | z ≈ 390–395 | 4,7 m | |
| **Anel Norte** (`Centro_Anel_N`, `Rua_Anel_N_1…6`) | rua do anel | z 528, de x 209 a 533 | 6,2 m | Ligação ao norte pelas NO_h1b_norte e NE_h1b_norte |
| **Anel Sul** (`Centro_Anel_S`, `Rua_Anel_S_1…4`) | rua do anel | z 213, de x 208 a 534 | 6,2 m | De frente para a Av. Central Reelo e a Arena |
| **Anel Oeste** (`Centro_Anel_O`, `Rua_Anel_O`) | rua do anel | x 211, de z 216 a 525 | 6,2 m | |
| **Anel Leste** (`Centro_Anel_L`, `Rua_Anel_L`) | rua do anel | x 531, de z 216 a 525 | 6,2 m | |
| NO_v1 | rua local | x ≈ 265–278, de z 407 a 526 | 6,2 m | Entre a T2 e a T1. O eixo da malha está em x 265; a planta original do Centro dava x 277,7 |
| NO_h1a | local | z 479, de x 211 a 278 | 6,2 m | Recebe a Ligação 32 (oeste) |
| NO_h1b (+ NO_h1b_norte) | local | z 479, de x 327 a 369; sobe por x 327 até o anel | 6,2 m | Passa ao norte da T1 |
| NE_v1 | local | x ≈ 469–474, de z 407 a 526 | 6,2 m | A leste da T4 |
| NE_h1a | local | z 479, de x 474 a 531 | 6,2 m | Recebe a Ligação 34 (leste) |
| NE_h1b (+ NE_h1b_norte) | local | z 479, de x 369 a 397; sobe por x 397 até o anel | 6,2 m | Frente da entrada da T3 |
| SO_v1 | local | x 265, de z 270 a 407 | 6,2 m | |
| SE_v1 | local | x 474, de z 270 a 407 | 6,2 m | |
| SO_v2 | local | x 312, de z 312 a 361 | 6,2 m | Frente da entrada da T7 |
| SE_v2 | local | x 426, de z 330 a 361 | 6,2 m | |
| **SO_v3** | **mão única** | x 340, de z 270 a 330 | 6,2 m | Virou mão única por causa da T11 (07/10) |
| SE_v3 | local | x 398, de z 270 a 330 | 6,2 m | |
| SO_h1 | local | z 361, de x 211 a 312 | 6,2 m | Frente da entrada da T6 |
| SE_h1 | local | z 361, de x 426 a 531 | 6,2 m | Frente das entradas da T8 e da T9 |
| SO_h2 / SO_h3 | local | z 312, de x 211 a 265 e de 265 a 312 | 6,2 m | A planta original tinha a SO_h3 em z ≈ 301 |
| SE_h2 | local | z 312, de x 474 a 531 | 6,2 m | |
| SO_h4 / SE_h4 | local | z 330, de x 312 a 369 e de 369 a 426 | 6,2 m | Frente da entrada da T12 |
| SO_h5 / SE_h5 | local | z 270, de x 211 a 369 e de 369 a 531 | 6,2 m | Frente da Lanchonete e da entrada da T10. Recebe as ligações 33 (oeste) e 35 (leste) |

### Árvores e postes

- **Árvores** (no grupo `Bairro_Centro`): **173 palmeiras** (`Palmeira_*`, palmeira 3D de ~9 m) e **70 árvores** (`Arvore_*`, de folhas ou de
  copa, 6,5–7 m).
  - **Bulevar:** 33 (27 palmeiras + 6 árvores), nos canteiros e nas calçadas.
  - **Av. Central:** 20 (10 palmeiras + 10 árvores), na faixa x 358–381.
  - **Calçadas e pátios das quadras:** as outras 190.
  - Fonte: posições na cena; modelos na memória `pipa-verse-centro`.
- **Postes de luz:** 30 `Poste_0xx`, de 9 m, com braço sobre a rua, um a cada ~30 m. Ficam sobretudo ao longo do bulevar, com
  z ≈ 390–424 (x 215–478), na Av. Central e na rua NE_v1 (x 469).
  - Não têm fio: a rede elétrica com fios fica descrita em `09_rede_eletrica_escadas_e_sistemas.md`. Dois vãos de média tensão do Centro
    foram tirados em 19/10 porque raspavam em prédio.
- **Bancos e lixeiras:** existe um gerador de objetos de calçada para o Centro (`GeradorObjetosRua.cs`: lixeira, banco de praça, vaso,
  engradado, um a cada 15 m). Mas, nas missões diárias (28/10), ficou registrado que **o Centro não tem banco de praça** como lugar de NPC.
  Bancos certos só nos terraços.

---

## 10. Gente, trânsito e bichos

- **Perfil de população:** `PopCiclo.cs`, perfil "THE_EXCHANGE", modelado no distrito financeiro do GTA IV.
  - **Enche de dia e esvazia à noite.** No fim de semana também há bastante gente.
  - O Eduardo pediu em 10/11 que **"o Centro é onde mais deve ter gente"**.
  - A zona `ZonasCidade` "Centro Reelo" é a caixa com centro em (371; 371,5) e ±160 × ±157 m.
  - Fonte: `Scripts\GTA4\Populacao\`.
- **Multidão:** `MultidaoCidade.cs` põe até 5.000 pedestres nas calçadas da cidade, com o **Centro 3× mais denso**. Os que estão a menos de
  45 m viram avatares Genies completos. O tráfego "enche o Centro de dia" (`ReguladorTransito.cs`).
- **Moradores com nome e lugar fixo no Centro:** os 2 vendedores das lojas Reelo (seção 4).
  - O povoamento de 09/10 também pôs 12 moradores extras andando no Centro (`VidaNpc`/`PovoarCidade`), sem lugar fixo.
- **Missão diária de quarta-feira:** "Um recado no Centro Reelo".
  - A Dona Cida pede para levar um recado ao **Seu Antônio**, que "fica lá no Centro Reelo".
  - A peça entregue é o cabresto.
  - O Seu Antônio nasce perto de uma vitrine ou porta do Centro, porque o Centro não tem banco (`JogoDiarias.cs`, `RegrasDiarias.cs`).
- **Trânsito:** carros e ônibus da cidade (`TrafegoCidade`) andam no asfalto do Centro, com motoristas Genies.
- **Pássaros:** um bando voa sobre o Centro a ~55 m, perto de (340; 343) (`FaunaCidade/Passaros/Passaros_bairro_3`).
- **Sons:** o `ElevadorTorre.cs` toca os sons do elevador pelo `BancoSons`.

---

## Lacunas e pontos a conferir

- Os **5 interiores** (pipas, roupas, lanchonete, oficina, Linha de Frente) não têm nome de loja, vendedor nem função no código.
- A **torre "jardim" (T4)** não tem jardim modelado no gerador. Só o nome e a planta técnica falam de "torre de jardim no topo".
- As cores dos 45 prédios reais são sorteadas e **não ficam registradas** por prédio. A aparência dos 36 prédios do Sketchfab só tem o
  nome do modelo como descrição.
- O `LP_residencial_a_beira-mar` está em x −227, fora da cidade.
- Os eixos da malha viária e a planta original divergem em algumas ruas: NO_v1, NE_v1 e SO_h3.
- Os volumes de vento (abrigos, corredores, esquinas das torres) e os pontos de pipa existem **só nos dados**, não no jogo.
- O tempo de travessia nunca foi cronometrado no Play.

## Fontes consultadas

- Cena extraída:
  - `C:\Users\USURIO~2\AppData\Local\Temp\claude\9755f735e9a4ba49\d65b26cd-65d9-4517-8167-c597bfb7a556\scratchpad\mapa\arvore.txt`
  - `…\scratchpad\mapa\por_bairro\Centro.txt`
  - `…\scratchpad\mapa\por_bairro\Entre_bairros.txt`
  - `…\scratchpad\mapa\cena.json`
  - `…\scratchpad\mapa\eixos.json`
- `D:\Pipa Verse\Pipa-Verse\design\mapa\cerebro_reelo_city\inventario\casas.json`
- `D:\Pipa Verse\Pipa-Verse\design\mapa\cerebro_reelo_city\00_INDICE.md`
- `D:\Pipa Verse\Pipa-Verse\tools\malha\unity\malha_viaria.json`: `_sinais`, `_cruz_semaforo`, `_eixos`, `_predios_removidos`
- `D:\Pipa Verse\Pipa-Verse\PipaVerse-Unity63\Assets\PipaVerse\Mundo\reelo_city.json`: pois `torre_T1`…`T12`
- Centro, gerador e dados:
  - `D:\Pipa Verse\Pipa-Verse\tools\centro\gerar_centro_blender.py`
  - `D:\Pipa Verse\Pipa-Verse\tools\centro\planta_centro.json`
  - `D:\Pipa Verse\Pipa-Verse\tools\centro\quadras_centro.json`
  - `D:\Pipa Verse\Pipa-Verse\tools\centro\centro_dados.json`
- `D:\Pipa Verse\Pipa-Verse\cenarios\Mapa Relo City\Centro\Centro_Reelo_Planta_Tecnica.md`
- `D:\Pipa Verse\Pipa-Verse\cenarios\Mapa Relo City\Centro\Centro-Reelo-Detalhamento-Imagens-Prompt-Claude.html`
- Prédios do Centro:
  - `D:\Pipa Verse\Pipa-Verse\tools\predios_centro\b_predio_real.py`
  - `D:\Pipa Verse\Pipa-Verse\tools\predios_centro\distribuicao.json`
  - `D:\Pipa Verse\Pipa-Verse\tools\predios_centro\distribuicao2.json`
- `D:\Pipa Verse\Pipa-Verse\tools\agentes_12-11\t25_predios\dump.txt` e `relatorio.md` (caixas e alturas medidas na cena, 12/11)
- Scripts do jogo:
  - `D:\Pipa Verse\Pipa-Verse\PipaVerse-Unity63\Assets\PipaVerse\Scripts\Centro\ElevadorTorre.cs`
  - `D:\Pipa Verse\Pipa-Verse\PipaVerse-Unity63\Assets\PipaVerse\Scripts\GTA4\Populacao\ZonasCidade.cs`
  - `D:\Pipa Verse\Pipa-Verse\PipaVerse-Unity63\Assets\PipaVerse\Scripts\GTA4\Populacao\PopCiclo.cs`
  - `D:\Pipa Verse\Pipa-Verse\PipaVerse-Unity63\Assets\PipaVerse\Scripts\GTA4\Mundo\Editor\GeradorObjetosRua.cs`
  - `D:\Pipa Verse\Pipa-Verse\PipaVerse-Unity63\Assets\PipaVerse\Scripts\Diarias\RegrasDiarias.cs`
  - `D:\Pipa Verse\Pipa-Verse\PipaVerse-Unity63\Assets\PipaVerse\Scripts\JogoDiarias.cs`
  - `D:\Pipa Verse\Pipa-Verse\PipaVerse-Unity63\Assets\PipaVerse\Scripts\Demo\Missao.cs`
- Memórias, em `C:\Users\Usuário\.claude\projects\D--Pipa-Verse-Pipa-Verse\memory\`:
  - `pipa-verse-centro.md`
  - `pipa-verse-predios-centro.md`
  - `pipa-verse-elevadores-torres.md`
  - `feedback-torres-ficam.md`
  - `pipa-verse-escadas-predios.md`
  - `pipa-verse-bicicletaria-skate.md`
  - `pipa-verse-malha-viaria.md`
  - `pipa-verse-ruas-texturas.md`
  - `pipa-verse-rede-eletrica.md`
  - `pipa-verse-multidao.md`
  - `pipa-verse-npcs-vida.md`
  - `pipa-verse-diarias.md`
  - `pipa-verse-historia-relo.md`
  - `pipa-verse-mapa-gps.md`
  - `pipa-verse-fauna.md`
  - `pipa-verse-missoes-demo.md`
