# Cérebro do mapa — Reelo City (Pipa Verso)

Referência completa do que existe no mapa do jogo: bairros, ruas, casas, prédios, lojas, praças, escadas, natureza, NPCs e sistemas.
Serve para roteiros dos episódios, missões, diálogos dos NPCs, GPS e para qualquer pessoa ou agente que precise saber "o que tem onde".

**Fonte da verdade:** a cena atual do jogo, `D:\Pipa Verse\Pipa-Verse\PipaVerse-Unity63\Assets\PipaVerse\Cenas\ReeloCity.unity`
(versão de 02/12/2026 19:04). Ela foi lida do disco em 03/12/2026, sem abrir o Unity, e tem 45.272 objetos. As descrições de como cada
coisa é vêm dos geradores (`tools\`), das memórias do projeto e dos documentos aprovados. Cada arquivo lista as fontes que usou.

## Coordenadas

- Metros, no sistema do Unity: **x = leste**, **z = norte**, y = altura.
- O jogador nasce na Vila do Reelo, em **(4, 56,5)**, na frente das lojas Reelo.
- A cidade inteira vai de x −210 a 1000 e de z −125 a 545, uns 1,2 km × 0,7 km. Um anel de avenidas (Avenida Perimetral e Avenida
  Central Reelo) contorna a cidade. Em volta dele há morro com floresta (70.214 árvores), com o lago (centro ≈ −112, −232) e o riacho.

## Bairros

| Bairro | Caixa no mapa (x0…x1, z0…z1) | Cara | Arquivo |
|---|---|---|---|
| Vila do Reelo | −95…90, −110…74 | bairro inicial, morro de casas coloridas com frente de pedra, lojas Reelo, campinho, oficina de pipas | `01_vila_do_reelo.md` |
| Laje Nova | −180…160, 175…406 | favela em patamares com lajes, escadarias e pontes, prédios B1–B6, Loja de Materiais | `02_laje_nova.md` |
| Centro | 172…508, 180…506 | 12 torres e prédios com comércio no térreo, anel viário, bulevares | `03_centro.md` |
| Arena Reelo | 199…542, −105…168 | estádio com arquibancadas, Estátua do Digo (42,5 m), praça cívica | `04_arena_reelo.md` |
| Praça do Vento | 620…922, −50…132 | praça com Hall da Fama, pista de skate, basquete, casas e mansão | `05_praca_do_vento.md` |
| Parque Solto | 618…938, 244…464 | parque com palco, barracas, portões, bosque e lago | `06_parque_solto.md` |

Entre os bairros ficam as **quadras residenciais**: a maior parte das 1.517 casas. Elas estão descritas por zona e por rua em
`07_ruas_e_avenidas.md` e casa por casa em `inventario\casas.md`.

## Arquivos

- `planta_reelo_city.png` — planta geral gerada da cena, com bairros, todas as ruas com o nome que o GPS do jogo mostra, cada casa como um quadradinho, as torres
  T1–T12, as lojas e os marcos.
- `01_vila_do_reelo.md` … `06_parque_solto.md` — um arquivo por bairro, com cada lugar descrito (posição, como é, para que serve e
  quem fica lá).
- `07_ruas_e_avenidas.md` — as 105 ruas e avenidas, cruzamentos com semáforo, placas e velocidades, e as quadras residenciais.
- `08_natureza_lago_e_bordas.md` — lago, riacho, floresta, grama, fauna, animais e céu.
- `09_rede_eletrica_escadas_e_sistemas.md` — postes e fios, escadas de laje, de ferro e de mão, corrimãos de manobra, bicicletas e skates
  soltos, NPCs, pontos do GPS e trânsito.
- `inventario\casas.md` e `inventario\casas.json` — as 1.517 casas, uma por linha: nome na cena, modelo, cor, posição, rua e giro.

## Números da cena (03/12/2026)

- **Casas:** 1.517.
  - Vila tipo 1: 645.
  - Vila tipo 2: 570.
  - Vila tipo 3: 126.
  - Casas de favela da Laje Nova (tipos A–D): 168.
  - Mansões: 4.
  - Galpão, mecânica e lotérica: 1 de cada.
  - Predio1: 1.
  - Fora desse total ficam as ≈130 casas originais da Vila do Reelo (G1–G131) e os prédios da Laje Nova e do Centro.
- **Lojas Reelo:**
  - na Vila: Reelo Pipas, Reelo Wear, Barbearia da Quebrada e Reelo Mecânica;
  - Reelo Bikes e Reelo Skate, uma de cada na Vila, na Laje e no Centro;
  - pistas de skate na Vila, na Laje, no Centro e na Praça do Vento.
- **Torres do Centro:** 12, todas com elevador.
- **Escadas:** 21 escadas de laje (2001–2021) e 2 de ferro (3001–3002), todas na Vila; 170 escadas de mão.
- **Rede elétrica:** 1.189 postes e 3.992 fios no mapa de obstáculos da pipa (depois do lote de 02/12), mais ramais, subestação e linha de transmissão.

## Como atualizar

A cena muda e o cérebro precisa acompanhar. Os scripts rodam sozinhos, de qualquer pasta (`python tools/mapa/cerebro/parse_cena.py`, depois `gerar.py`, `inventario.py` e `planta.py`); os dados intermediários ficam em `tools/mapa/cerebro/dados/`, fora do git. Os scripts que geraram o inventário e a planta estão em
`D:\Pipa Verse\Pipa-Verse\tools\mapa\cerebro\`:

1. `parse_cena.py` lê a cena e gera `cena.json`, com posição de mundo de cada objeto.
2. `gerar.py` separa as casas e os objetos por bairro.
3. `inventario.py` escreve `inventario\casas.md`.
4. `planta.py` desenha a planta (`nomes.py` dá o nome de rua do GPS, de `Resources/Trafego/nomes_ruas.json`).

Os textos de cada bairro (01–09) são editados à mão quando o lugar mudar.

## Coisas estranhas achadas no mapeamento (para conferir no Play — nada foi mexido)

- **Estátua do Digo:** a cena a põe na frente do estádio, em (400,5; −32,6). Os scripts de 05/10 a colocavam atrás da Plataforma do
  Fundo, e lá ainda sobram 18 plantas desligadas.
- **Laje Nova:** as lonas `Lona_B7_Verde` e `Lona_L12_Laranja` estão SOLTAS NO AR. A medida vem das malhas em `Cenario/ReeloCity/Malhas/LajeNova_v2_LN_Lonas_e_mobiliario.asset`, na posição da cena. Os prédios B7 e L12 não existem mais na cena: foram apagados em 17/10, e `B7_Corpo` e `L12_Corpo` dão 0 ocorrências no arquivo da cena.
  - A B7 verde cobre x 70,5…77,7 e z 380,3…387,1, com a parte de baixo a y 21,2 m. O chão embaixo (patamar alto, casas de favela LN_061 e LN_062 a 3–5 m) fica a y 12,2 m, então ela flutua **9 m** acima do chão.
  - A L12 laranja cobre x 23,3…30,8 e z 293,3…299,0, com a parte de baixo a y 6,2 m. O chão embaixo fica a y 0,2 m, então ela flutua **6 m** acima do chão.
  A Rua do Pátio passa por dentro do Pátio do Festival.
- **Parque Solto:** o GPS ainda mostra o "Lago do Parque" em (876, 276), mas na cena só existem a borda de terra e o passeio de pedra,
  sem água.
- **Vila:** as casas G19, 22, 23, 51, 52, 73, 86, 98, 99 e 127 têm escada de agarrar, mas a casa não está na cena. O ponto da pracinha
  da Vila tem o nome "Praça do Vento". As bicicletas `BMX_Vermelha_oficina` e `BMX_Lilas_campinho` estão longe da oficina e do campinho.
- **Centro:**
  - O prédio `LP_residencial_a_beira-mar` fica em x −227, fora da cidade.
  - O `LP_70_commercial_building` tem 91 m, quase a altura da T1.
  - As ruas do Centro aparecem para o jogador só com códigos internos.
- **`reelo_city.json`:** o x desse arquivo é espelhado em relação ao Unity. Todas as posições deste cérebro já estão em coordenadas do
  Unity.
- **Zonas:** `07_ruas_e_avenidas.md` calculou as zonas das quadras com as caixas antigas da Praça e do Parque. Em caso de dúvida, vale
  o `inventario\casas.md`, que já usa as caixas corrigidas.
