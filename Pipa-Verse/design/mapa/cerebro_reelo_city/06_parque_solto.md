# Parque Solto (Bairro_Parque)

> Cérebro do mapa de Reelo City · bairro 06 · estado da cena `ReeloCity.unity` lida do disco em 03/12/2026.
> Coordenadas Unity: x = leste, z = norte, metros. "Local" = gerador do Blender (`tools/parque/gerar_parque.py`), com
> **Unity x = 778 + X, z = 354 + Y**.

## Resumo

O Parque Solto é o grande parque cercado da cidade. Fica ao norte da Praça do Vento (do outro lado da Avenida Central Reelo) e
a leste do Centro (do outro lado da Av. Leste). O interior tem **300 × 200 m** dentro da cerca de grade (x 628…928, z 254…454),
com centro em **(778, 354)**. Tem **6 portões**. Uma **alameda diagonal** de pedra colorida o cruza de noroeste para sudeste,
com **11 barracas** de lona colorida. A sudoeste da alameda fica o **bosque** denso, com trilhas, jacarandás e palmeiras; a
nordeste, o **campo gramado** grande com contorno pavimentado. No canto noroeste há um **palco** circular com arquibancada e
vela tensionada; no canto sudeste, o **pavilhão de apoio** e o lugar do antigo lago do parque. Em volta, depois da rua em anel,
há uma faixa de **57 prédios** coloridos de 2 a 5 andares. Ao norte, casas da Vila e **3 mansões**.

No jogo, é um parque de passeio. É o bairro com o perfil de população mais cheio no meio do dia ("MIDDLE_PARK"). A missão
antiga da demo, apagada em 19/10, mandava buscar uma rabiola caída aqui.

**Atenção à caixa:** a caixa oficial do bairro (`_bairros_hoje`: x 540…932, z 293…585) não bate com o parque real. Ela começa
em z 293, mas a cerca sul do parque fica em z 254, e a fileira sul de prédios em z ≈ 224 (dentro da caixa da Praça). A zona de
população usa o centro certo: (778, 354), meia-caixa 190 × 142 (`ZonasCidade.cs`).

## Como chegar

- **`Parque_Anel`** (coletora): rua em anel de 14 m, com cantos arredondados, em volta da cerca (x 618 / 938, z 244 / 464).
  Tem placas R-19 de 30 e 40 km/h, calçada da beira-rua (`Calcadas_Parque_beirarua`) e calçada do anel (`Calcadas_Parque_anel_rua`).
- **9 ruas de saída** (`Rua_saida_*`, tocos de 14 m entre os prédios) que viram as ligações:
  - Sul: S1 (x 688) e S2 (x 878), que são `Ligacao_Parque Solto_15` e `_16` até a **Avenida Central Reelo** (z 188; semáforos em
    688, 188 e 878, 188).
  - Oeste: W3 (z 344) e W4 (z 414), que são `_17` (z 344) e `_18` (z 407) até a **Av. Leste** (x 562; semáforos em 562, 344 e
    562, 407).
  - Leste: E5 (z 314) e E6 (z 404), que são `_19` e `_20` até a **Avenida Perimetral** leste (x 999; semáforos em 999, 314 e
    999, 404).
  - Norte: N7 (x 668), N8 (x 808) e N9 (x 878), que são `_21`, `_22` e `_23` até a **Avenida Perimetral** norte (z 559;
    semáforos em 668, 559, 808, 559 e 878, 559).
- **Vizinhos:** Praça do Vento ao sul (Avenida Central no meio); Centro a oeste (Av. Leste; o Centro vai até x 537); quadras de
  casas e mansões ao norte (até a Perimetral, z 559) e a leste (x 937…976). A Vila fica ~900 m a sudoeste.
- **GPS** (`pois_mapa.py`): "Parque Solto (portão)" (812, 256), que é o Portão Principal; "Palco do Parque" (679, 416); "Lago
  do Parque" (876, 276).

---

## 1. Portões e cerca

Cada portão tem **2 pilares de 0,9 × 0,9 × 2,7 m** com capitel de pedra e **lanterna acesa** no topo, **folhas de grade metálica
abertas para dentro** e um piso de entrada (`_pilar_1/2`, `_folha_1/2`, `_piso`).

| Portão | Objeto | Onde (x, z) | Lado | Vão | Leva a |
|---|---|---|---|---|---|
| **Principal** | `Portao_Principal` | (812; 254) | sul | 8 m | campo e alameda; o mais perto da Praça do Vento |
| Bosque Sul | `Portao_Bosque_Sul` | (688; 254) | sul | 6 m | `Trilha_Sul`, entra no bosque |
| Bosque Oeste | `Portao_Bosque_Oeste` | (628; 344) | oeste | 6 m | `Trilha_Oeste`, entra no bosque (lado do Centro) |
| Palco | `Portao_Palco` | (668; 454) | norte | 6 m | `Trilha_Palco`, vai à praça do palco |
| Campo Norte | `Portao_Campo_Norte` | (878; 454) | norte | 6 m | `Ligacao_portao_norte`, vai ao contorno do campo |
| Lago | `Portao_Lago` | (928; 314) | leste | 6 m | `Ligacao_portao_lago`, vai ao passeio do lago e ao pavilhão |

- **Cerca:** `Cerca_pilar_001…157`, pilares de 0,5 × 0,5 × 1,9 m com capitel de pedra, a cada ~6 m. Entre eles, `Cerca_grade_001…154`:
  grade metálica de barras a cada 0,15 m, com 1,25 m de altura. Em 02/12 (item 04) a cerca e os pilares desceram 0,08 m, depois
  que a "faixa azul" que parecia calçada foi tirada.

## 2. Alameda e barracas 01–11

- **Alameda** (`Alameda_base`, `Alameda_piso`): faixa diagonal de **40 m de largura** que vai de ≈ (696, 428), no noroeste,
  a ≈ (831, 257), no sudeste. O piso é de **pedra em grade de 2 m** com padrão geométrico em **3 tons (cinza, creme e laranja)**,
  com bordas.
- **Barracas:** cada uma tem estrutura de **madeira** de 6 × 6 m (4 pilares de 3,1 m sobre sapatas de concreto e vigas), cobertura
  em **pirâmide de lona** (7 × 7 m, sobe 1,5 m) e **2 mesas com bancos** embaixo (`_mesa_1/2`). São duas fileiras ao longo da
  alameda, girada no eixo dela.

| Barraca | Onde (x, z) | Lona | Fileira |
|---|---|---|---|
| `Barraca_01` | (730,5; 396,3) | branca | nordeste (lado do campo) |
| `Barraca_02` | (744,4; 375,5) | amarela | nordeste |
| `Barraca_03` | (758,3; 354,7) | laranja | nordeste |
| `Barraca_04` | (772,1; 333,9) | branca | nordeste |
| `Barraca_05` | (786,0; 313,1) | amarela | nordeste |
| `Barraca_06` | (799,9; 292,3) | laranja | nordeste |
| `Barraca_07` | (718,9; 374,1) | azul | sudoeste (lado do bosque) |
| `Barraca_08` | (732,8; 353,3) | turquesa | sudoeste |
| `Barraca_09` | (746,6; 332,5) | ciano | sudoeste |
| `Barraca_10` | (760,5; 311,7) | azul | sudoeste |
| `Barraca_11` | (774,4; 290,9) | turquesa | sudoeste |

(As cores vêm da regra do gerador, `CORES_LONA[(k·2 + lado) % 6]`.) As fontes não dizem o que cada barraca vende, e não há
vendedor fixo nelas. Os moradores podem ir às barracas e bancos pela agenda (`AgendaNpc` → `LugaresCidade`). As mesas das
barracas estão na tabela de objetos de rua (`TabelaObjetosRua.cs`).
- **No meio da alameda:**
  - `Canteiro_alameda_1/2/3`, com mureta, em (728,6; 379,4), (756,3; 337,8) e (784,1; 296,2);
  - `Banco_alameda_*` (×14), virados para o eixo;
  - `Poste_alameda_*` (×14), postes de praça de 3,6 m com tampa piramidal, nas duas bordas.
- `Trilha_Alameda_1` e `_2`: ligam a alameda ao bosque e ao campo.

## 3. Palco e arquibancada — `Palco`, (678; 416), canto noroeste

- `Palco_base` e `Palco_deck`: **deck circular de madeira de 11 m de raio**, a **1,5 m** de altura (8 degraus), sobre base de
  concreto.
- `Palco_parede_fundo`: parede de fundo **em arco, de pedra**, com 2,2 m acima do deck, na metade noroeste.
- `Arquibancada`: **7 degraus semicirculares** de concreto (espelho 0,1875, piso 0,9 m) descendo do deck para a praça. Servem de
  plateia sentada.
- `Palco_escada_central`: escada de uso de 1,8 m, com 8 degraus (0,1875 / 0,27), embutida no eixo.
- `Palco_rampa`: rampa lateral sem degrau, de **1:12 e 18 m**, com 1,8 m de largura e muretas de pedra (lado nordeste).
- `Palco_mastros` e `Palco_vela`: **4 mastros metálicos** com uma **vela de lona tensionada em sela** (paraboloide). As pontas
  ficam a 10,5 / 5 / 5 / 9 m acima do deck e cobrem o palco.
- `Praca_palco`: piso de pedra creme em volta do anfiteatro (x 651…705, z 389…443), com `Poste_palco_1…5` e `Banco_palco_1…5`
  em semicírculo.
- **Uso:** palco de shows e eventos (nome do GPS: "Palco do Parque"). As fontes não citam evento programado.

## 4. Bosque

É a região a sudoeste da alameda, mais uma faixa em volta do contorno do campo.
- **Árvores:** `Arvore_bosque_*` ×239. São árvores GLB de `Elementos Cenario/Arvores` (`arvore_tree1/2`, `teste_arvore_2/4`).
- **Palmeiras:** `Palmeira_bosque_*` ×91.
- **Jacarandás de folha roxa:** `Jacaranda_1` em (696; 346) e `Jacaranda_2` em (653; 306). O gerador previa 3; a cena tem 2.
- `Trilha_bosque_circuito`: circuito fechado de **3,5 m** em pedra creme com borda terracota (x 638…751, z 274…417). Liga-se a
  `Trilha_Oeste`, `Trilha_Sul` e `Trilha_Palco` (3 m).
- Ao longo da trilha: `Banco_bosque_*` ×10, nos recuos e virados para a trilha, e `Poste_bosque_*` ×5.
- `Canteiro_bosque_1/2/3`: canteiros floridos com mureta, em (718; 304), (643; 374) e (758; 279).

## 5. Campo (gramado grande)

- `Gramado_campo`: gramado aberto de ≈ 190 × 136 m (x 726…916, z 304…440), a nordeste da alameda. É o espaço livre do parque.
- `Contorno_campo`: caminho pavimentado de **6 m** em pedra creme, com borda **terracota** de 0,5 m dos dois lados, em volta do
  gramado (x 718…922, z 298…446).
- `Palmeira_contorno_*` ×22 e `Poste_contorno_*` ×21: fileira alternada a 2,5 m por fora do caminho.

## 6. Pavilhão de apoio — `Pavilhao_apoio`, (912; 282), canto sudeste

- `Pavilhao_corpo`: térreo de **14 × 9 × 3,6 m** em reboco. `Pavilhao_laje`: laje com platibanda (com vão para a escada).
- `Pavilhao_porta_1/2/3`: **3 portas na face oeste**, em x 905 e z 279,2 / 282,0 / 284,8. Duas são **amarelas** e uma é **cinza**.
- `Pavilhao_janela_1…4`: janelas de 1,2 × 1,15 m nas faces sul (z 277,5) e norte (z 286,5).
- `Pavilhao_casa_maquinas`: casa de máquinas na laje.
- `Pavilhao_EscadaMao`: **escada de agarrar** na face leste, em (919,2; 280), para subir na laje.
- `Pavilhao_piso`: calçada em volta. `Ligacao_pavilhao` liga o pavilhão ao passeio.
- **Uso:** as fontes só dizem "pavilhão de apoio". Não há interior.

## 7. O lago do parque (e o lago da cidade)

- O gerador do Parque (`etapa_lago`, 05/10) criou um **lago com ilha** centrado no local (98, −78), que no Unity é
  **(876, 276)**. Tinha fundo em rampa, mureta de pedra, ilha com rochas e plantas, rochas na margem, canteiros, palmeiras,
  postes e bancos em volta. A água tinha o shader `AguaLago`.
- **Na cena de hoje restam do lago:**
  - `Terreno_borda_lago`: borda de terra que desce até −1,0 m, em x 852…900, z 259…293;
  - `Passeio_lago`: anel de pedra creme com borda terracota, em x 849…904, z 256…296;
  - as ligações `Ligacao_lago_contorno` (com o campo) e `Ligacao_portao_lago` (com o **Portão do Lago**, a leste).
- **Não há objeto de água no Bairro_Parque.** Na união da cidade (`tools/uniao/unity/cidade.json`, 05/10) só foi exportado o
  `Lago_agua` geral da cidade. O GPS ainda tem o ponto "**Lago do Parque**" em (876, 276), que aponta para essa bacia e esse passeio.
- **O lago de verdade do jogo** é o **lago grande da cidade** (`Lago_agua`, `Fundo_lago` com plantas e pedras, `Riacho_agua`,
  peixes), centrado em ≈ (−95, −236), depois da Vila. Fica ~1,05 km a sudoeste do Parque. É lá que a fala antiga do Digo manda
  mergulhar ("Ele afundou no lago grande, lá depois da Vila").

## 8. Prédios da borda (faixa urbana em volta do anel)

**57 prédios** `Predio_001…057`, todos no Bairro_Parque. Cada um é uma **caixa de reboco colorido** em tons pastel (coral, mostarda,
azul-claro, laranja, creme, rosa, verde-claro, pêssego, terracota ou azul-bebê) com **2 a 5 andares** de 3,2 m. Têm laje com
platibanda, janelas de 1,2 × 1,15 m em todas as faces e **porta cinza** de 1,21 × 2,27 m de frente para a rua do anel.

- **Escadas de agarrar:** todos têm uma nos fundos (`Predio_xxx_EscadaMao`), no vão entre janelas. Os de 3 andares ou mais
  (47 prédios) têm uma 2ª na fachada da rua (`_EscadaMao_frente`). São 104 no total, com padrão aprovado de vergalhão rente à
  laje e degraus a cada 0,25 m (`tools/parque/escadas_mao_parque.json`). Os dados de interação dos bairros novos foram medidos
  em `escadas_mao.json`, ids 5001+ (05/10).
- **Fileiras:**
  - **Sul** (001–018): z ≈ 223–227, x 615…933. Ficam entre a Avenida Central e o anel e formam a vista do Parque a partir da
    Praça do Vento.
  - **Norte** (019–033): z ≈ 481–485, x 615…943.
  - **Oeste** (034–045): x ≈ 597–601, z 243…467, voltados para a Av. Leste e o Centro.
  - **Leste** (046–057): x ≈ 955–959, z 241…468.
- **Interior e lojas:** nenhum. São volumes urbanos de borda, como pedia o desenho do parque.
- Em 02/12 o piso da faixa dos prédios (`Piso_quarteiroes`) e o anel junto da cerca (`Calcada_interna`) foram **apagados**. Eram
  a "faixa azul" que o Eduardo mandou tirar ("isso não deveria nem existir"). Hoje o chão ali é a grama da cidade, e os prédios
  desceram 0,10 m. **Não recriar.**
- **Rua:** `Arvore_rua_*` ×28, `Palmeira_rua_*` ×32 e `Poste_rua_*` ×32 (poste brasileiro de 9 m, braço sobre a rua). Rede
  elétrica com `PosteRE_simples_canteiro_*`.

## 9. Casas e mansões ao norte e a leste

As casas comuns estão listadas uma a uma em `inventario/casas.md`, zona "Parque Solto" (51 casas). Ficam ao norte dos prédios,
z 504…541:
- Avenida Perimetral 19, Ligacao_21 9, Ligacao_22 7, Ligacao_23 7, Av. Leste 5 e Parque_Anel 4.
- São casas da Vila tipos 1, 2 e 3, nas 5 cores e na original.
- "Quadras ao leste de Parque Solto" (8, x 937…976) e "ao nordeste" (3) completam o entorno.

**As 3 mansões do Parque** (casa especial, modelo `Praca_Casa2_LP`): terreno murado de 37 × 30 m com piscina e gramado.

| Mansão | Onde (x, z) | Cor | Rua |
|---|---|---|---|
| `CasaNova_Quadras_0435_Praca_Casa2_LP_c2` | (718,4; 520,8) | amarelo-mostarda | Avenida Perimetral |
| `CasaNova_Quadras_0436_Praca_Casa2_LP_c5` | (783,4; 525,2) | rosa | Ligacao_Parque Solto_22 |
| `CasaNova_Quadras_0437_Praca_Casa2_LP_c3` | (849,7; 528,1) | azul-claro | Ligacao_Parque Solto_23 |

Quem mora: sem descrição nas fontes. A 4ª mansão igual fica na esquina sudoeste da Praça do Vento (`05_praca_do_vento.md`).

## 10. Quem fica no Parque (NPCs e vida)

- **Moradores, carros e cães** (`PovoarCidade.cs`): Parque com 6 moradores + 6 novos, 12 carros e 4 cães.
- **Perfil de população** (`PopCiclo.cs`): "MIDDLE_PARK". Os pedestres vão de 20–25 de madrugada a **55 no meio do dia**; é o
  bairro mais cheio à tarde.
- **Agenda dos moradores:** sentam nos bancos (alameda, bosque, palco) e vão às barracas (`AgendaNpc`).
- **Fauna:** borboletas e pássaros (`FaunaCidade`).
- **Missões:** nenhuma missão ativa usa o Parque hoje. A missão da demo ("o vento levou uma rabiola minha e ela caiu em algum
  canto aqui do Parque Solto", fala m4_2 gravada em `VozDigo.cs`) foi apagada em 19/10.
- As fontes não citam NPC fixo (vendedor, guarda) no Parque.

---

## Lacunas e observações

- **Lago do Parque:** o GPS aponta para um lago que não tem água na cena. Só sobraram a bacia de terra e o passeio. **Conferir
  no Play** o que o jogador vê ali (bacia seca, grama da cidade por cima ou buraco).
- **Barracas:** cores na cena e produtos vendidos: sem descrição nas fontes.
- **Pavilhão de apoio** e prédios da borda: sem interior.
- O gerador previa 3 jacarandás e arbustos soltos no bosque. A cena tem 2 jacarandás e nenhum `Arbusto_bosque`.
- A caixa oficial do bairro (z 293…585) corta a metade sul do parque. O parque real é x 618…938, z 244…464 (até a rua), e os
  prédios vão de z 216 a 497.

## Fontes consultadas

- `C:\Users\USURIO~2\AppData\Local\Temp\claude\9755f735e9a4ba49\d65b26cd-65d9-4517-8167-c597bfb7a556\scratchpad\mapa\por_bairro\Parque_Solto.txt`, `Praça_do_Vento.txt`, `Entre_bairros.txt`, `arvore.txt`, `cena.json`, `eixos.json`
- `D:\Pipa Verse\Pipa-Verse\tools\parque\gerar_parque.py`, `texturizar_parque.py`, `escadas_mao_parque.json`
- `D:\Pipa Verse\Pipa-Verse\tools\uniao\unity\cidade.json` (limites e materiais das malhas)
- `D:\Pipa Verse\Pipa-Verse\tools\pedidos_2026-12-02\04_mancha_azul\RELATORIO.md`
- `D:\Pipa Verse\Pipa-Verse\tools\malha\unity\malha_viaria.json`
- `D:\Pipa Verse\Pipa-Verse\tools\mapa\pois_mapa.py`
- `D:\Pipa Verse\Pipa-Verse\PipaVerse-Unity63\Assets\PipaVerse\Scripts\Mundo\PovoarCidade.cs`, `Mundo\AgendaNpc.cs`, `GTA4\Populacao\PopCiclo.cs`, `GTA4\Populacao\ZonasCidade.cs`, `GTA4\Mundo\TabelaObjetosRua.cs`, `Demo\VozDigo.cs`
- `D:\Pipa Verse\Pipa-Verse\design\mapa\cerebro_reelo_city\inventario\casas.md` e `casas.json`
- Memórias em `C:\Users\Usuário\.claude\projects\D--Pipa-Verse-Pipa-Verse\memory\`: `pipa-verse-parque-solto.md`, `pipa-verse-reelo-unity-integracao.md`, `pipa-verse-reelo-city-unida.md`, `pipa-verse-casas-novas.md`, `pipa-verse-missoes-demo.md`, `pipa-verse-mapa-gps.md`, `pipa-verse-npcs-vida.md`
