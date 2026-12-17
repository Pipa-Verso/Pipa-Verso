# Vila do Reelo — o bairro onde o jogador nasce

> Parte do cérebro do mapa de Reelo City (`design/mapa/cerebro_reelo_city/`). Descreve o que **existe hoje** na cena
> `PipaVerse-Unity63/Assets/PipaVerse/Cenas/ReeloCity.unity` (lida do disco em 03/12/2026).
> Coordenadas do Unity: **x = leste, z = norte, y = altura, em metros**. Caixa do bairro: x −95…90, z −110…74.
> Quando uma informação vem só do nome de um objeto da cena, isso está dito. Quando não há fonte, está escrito
> "sem descrição nas fontes".

**Outros nomes nas fontes:** "Vila do Alto" (planta geral aprovada e o código: `JogoEquipamento.cs`, `JogoPrologo.cs`),
"Vila do Relo" (memórias e a pasta `cenarios/Mapa Relo City/Vila do Relo`), "Vila Reelo"/"Vila" (lojas, POIs).
É a "área da demo" original do jogo.

## Resumo

A Vila é uma favela de morro, compacta (≈185 × 185 m), que sobe do norte para o sul em **patamares de alvenaria/pedra**:
a rua principal fica no nível 0 (z ≈ 56–74); atrás dela o morro sobe em degraus de **3 m, 6 m, 9 m e 13 m**, até o
**Mirante** no topo (0; 13; −88). São cerca de **114 casas e sobradinhos originais** (grupos `Casa_G1…G133`), de reboco
pintado em cores fortes (amarelos, azuis, rosa-salmão, verde-água, laranja), com trechos de tijolo aparente, lajes de
concreto com **caixa d'água azul**, muretas de pedra com floreiras na frente, grades escuras, fios aéreos entre postes
e escadas de agarrar para quase toda laje. Na beira da rua ficam o comércio da Vila — **Reelo Pipas, Reelo Wear,
Barbearia da Quebrada, Reelo Auto Mecânica (Oficina do Tião), Reelo Bikes e Reelo Skate** — e as casas da história:
a **casa do jogador (G131)** e a **casa do Digo (G125)**, com a oficina de pipa no quintal. No patamar de 3 m ficam o
**campinho** de futebol e o **beco**; no de 6 m, a **Pracinha da Vila**, laje plana onde a molecada empina. No pé do
morro, ao sul, há um platô no nível do chão com 7 casas copiadas (T09) e a **pista de skate da Vila**.

Para que serve no jogo: é onde o jogo começa (o jogador nasce em **(4; 0,16; 56,5)**, na calçada, de frente para a
escadaria principal), onde moram o jogador e o Digo, onde acontecem o Prólogo, o Cap. 1 e o Cap. 2 e o começo do Cap. 3,
onde ficam as primeiras lojas (nível 1–4 da Bíblia, Parte 3) e onde se aprende a empinar (Pracinha) e a recolher pipa
cortada (beco, lajes).

## Como chegar

- **Rua principal da Vila** = eixo `Vila_Avenida` (via coletora) — corre leste–oeste em z ≈ 64–66, de x −95 a x 90.
  Asfalto de z 58 a 72, calçadas de z 56 a 58 (lado das lojas) e de z 72 a 74 (lado norte, com palmeiras).
  Fonte: `eixos.json`, memória `pipa-verse-mapa-novo.md`.
- **Para o leste** a mesma rua continua como `Ligacao_Vila_0` (x 90 → 164, z 64), rumo ao Centro e à Arena.
- **Para o oeste** segue uma avenida (x −95 → −165, z 65–66) até a `Avenida Perimetral`.
- **Anel da Vila** (`Av_Anel_Vila`, avenida): desce em x −125 de z 66 até z −100, faz a curva e corre em z ≈ −124 de
  x −95 até x 180 — passa pelo sul do morro, atrás do platô das casas T09 e da pista de skate.
- **Para a Laje Nova** (norte): `Rua_local_10`, em x −102, sai da rua principal (z 66) e sobe até z 188.
- Vizinhos: Laje Nova ao norte (z 175+), Centro a nordeste, Arena a leste (x 199+). Em volta da Vila há quadras de
  casas novas (oeste 111, nordeste 70, noroeste 67, norte 60, leste 59, sudoeste 35, sudeste 26) — estão em
  `inventario/casas.md`; **dentro da caixa da Vila não há nenhuma casa nova (CasasNovas)**, só as originais `Casa_G`.
- Dentro do morro anda-se por **escadarias de rua** (6), **escadas de concreto** em lajes (21), **escadas de ferro em
  zigue-zague** (2), **escadas de agarrar** (89), vielas nos patamares e o **atalho de lajes** do lado oeste.

## Mapa mental (de norte para sul)

| Faixa | Altura do chão | z aproximado | O que tem |
|---|---|---|---|
| Calçada norte + rua | 0 | 56 a 74 | Rua principal, palmeiras, ponto de nascimento (4; 56,5), POI "Entrada" (4; 66) |
| Fileira da rua | 0 | 47 a 55 | G133, Reelo Bikes (G126), G132, **casa do jogador G131**, **casa do Digo G125** (quintal com oficina atrás), **Reelo Mecânica G129**, escadaria principal, **Reelo Wear G122**, **Reelo Pipas G121**, **Barbearia G124**, G130, **Reelo Skate G123** |
| Patamar 3 m | 3 | 8 a 42 | Topo da escadaria, encontro com o Digo (8; 31), **beco** (x 15–18), **campinho** (x 22–52, z −8…24), amarelinha, galinhas e gatos, 3 fileiras de casas (z 41, 29, 17) |
| Patamar 6 m | 6 | −42 a 6 | **Pracinha da Vila** (x −32…−20, z −32…−20), biruta, vielas, 5 fileiras de casas |
| Patamar 9 m | 9 | −46 a −71 | 3 fileiras de sobrados mais altos (3–4 pavimentos) |
| Patamar 13 m | 13 | −79 a −94 | 5 casas no topo + **Mirante** (0; −88) |
| Platô sul | 0 | −86 a −106 | 7 casas copiadas (T09) e, a leste, a **pista de skate da Vila** (72; −92) |

Medidas dos patamares (memória `pipa-verse-mapa-novo.md`): patamares em x −85…85, z −110…43, alturas 0/3/6/13 m; o
chão do campinho fica a y 3,0; a Pracinha a y 6,03; atrás do patamar de 13 m a grama sobe de 11 a 27 m (z −112…−142).
As alturas de 9 m vêm das portas das casas (`Porta_*` a y 9) e das escadas de agarrar (`chao` 9).

---

## 1. Ponto de nascimento, entrada e escadaria principal

- **Nascimento do jogador** — objeto `Pontos/spawn` em **(4; 0,16; 56,5)**, giro −180° (de frente para o sul, para a
  escadaria). É a calçada entre a Reelo Mecânica (G129, x −13…−1) e a Reelo Wear (G122, x 9…19). Hoje o jogo só usa
  este ponto em jogo sem save: quem sai do quarto aparece na **calçada da G131** (`JogoDemo.cs`, `JogoQuartoDoJogador.cs`).
- **POI "Entrada"** — `Pontos/Pois/entrada · Entrada` em (4; 0; 66), no meio da rua principal. No rascunho da demo
  era o ponto 1, "chegada pela rua principal" (`PipaVerse_Mapa_e_Referencias_ReeloCity.html`).
- **Escadaria principal** — `Vila_Mapa_EscadasBlender/Escada_1461` + `Corrimao_1461`, de x 1 a 7, z 43,2 a 47,5,
  sobe da calçada (y 0) ao patamar de 3 m. Degraus de concreto com bico chanfrado e gasto, textura fotográfica de
  concreto tingida no tom areia da cidade, piso mais polido onde se pisa, bico claro e lascado, sujeira no canto
  (`tools/escadarias_rua_blender.py`). Corrimão. POI `escadaria · Escadaria` em (4; 1,5; 45). No topo, ponto
  `escadaria_muro` (5; 43) e o NPC **"Adolescente no topo da escadaria"** (−2,5; 3; 41), parado.
  No rascunho da demo: ponto 9, "conecta rua baixa, encontro central e praça alta".
- **BMX vermelha e skate vermelho** "da oficina" — `Bicicletas/BMX_Vermelha_oficina` (9; 0,1; 56,5) e
  `Skates/Skate_BMX_Vermelha_oficina` (9,2; 0,1; 59) — na calçada, ao lado do nascimento, em frente à Reelo Wear
  (o nome vem da demo antiga, quando a "oficina" ficava aqui; hoje a mecânica está em x −7).

## 2. Rua principal (Vila_Avenida) e calçadas

- Asfalto e calçadas da malha viária (`ReeloCityBairros/MalhaViaria`): meio-fio, sarjeta e guia próprios da Vila em
  `MalhaViaria/R2_Meiofio_Vila` (trechos `R2_NORTE_00…07` e `R2_SUL_00…07`). Calçada real a y 0,16.
- **Palmeiras na calçada norte** (`ModelosCenario/arvore_palmeira`): 7 em z 73,2, nos x −76, −56, −36, −16, 32, 52 e 72.
- **Postes** de luz da Vila (`Vila_Rua/Poste_*`): 52 no bairro — 12 no nível da rua (calçada sul em z 57,2, ex.: x −80,
  −16, 32), 12 no patamar de 3 m, 10 no de 6 m, 17 no de 9 m e 1 no Mirante (`Poste_24`, (0; 13; −93,9)).
- **Fiação aérea** (`Vila_Fiacao`): 60 lances de fio (`Fios_01…46`) entre os postes e as casas, mais 106 **ramais**
  (`Ramal_Casa_G*`) que descem do poste para cada casa. Regra do Eduardo: fio sempre aéreo (a pipa enrosca).
- **Pichações** soltas na rua (`Vila_Rua/Objeto_1_Pichacao…`, 6 peças) e grafites nos muros (ver Pracinha e beco).
- `Vila_Rua` guarda ainda 96 peças `*_Pedras` (guias/meio-fio de pedra — ex.: `Objeto_4_Pedras` é o meio-fio da frente da
  mecânica), peças `Casa_C####_*` e `Objeto_##_*` (metal grafite, lajes, lisos marrom 8d6e63) — pedaços de construções
  antigas fundidas na rua; sem descrição individual nas fontes. Também ficam ali as **traves do campinho**.
- **NPCs da rua** (objetos em `Moradores`):
  - **Pedestre apressado** (modelo `rapaz`) — anda na rua em z 64,5, de x −60 a 60, rápido (1,7 m/s).
  - **Seu Zé (idoso)** (`seu_ze`) — anda devagar (0,45 m/s) em z 69, de x −40 a 20. A ficha dele é usada pelo
    "Seu Antônio" das missões diárias (`diarias.json`: `fichaAntonio = seu_ze__idoso`).
  - **Jovem descolado** (`menino_6`) — anda na calçada norte, z 73, de x 45 a −30.
  - Os carros não ficam parados na cena: vêm do tráfego (`TrafegoCidade`, memória `pipa-verse-carros-trafego.md`).

## 3. Casas especiais e lojas da fileira da rua (de oeste para leste)

Todas têm a fachada da frente em z ≈ 54–55, porta no nível da calçada (y 0,16) e laje a 3 m (1 pavimento) ou 5,8 m
(2 pavimentos). As lojas G121, G122, G124 (barbearia), G126, G129 e G123 receberam fachadas novas aprovadas pelo
Eduardo; as peças antigas que destoavam foram apagadas ou desligadas (memórias `pipa-verse-fachadas-lojas.md`,
`pipa-verse-fachada-mecanica.md`, `pipa-verse-bicicletaria-skate.md`).
Toldos de lona (`Toldo_Casa_G*_lona` + `_estrutura`) existem nas G124, G125, G126, G130, G131, G132 e G133.

### G133 — casa da esquina oeste
Ver a ficha na lista de casas (seção 14). Térreo azul-celeste e rosa-salmão, toldo, escada de agarrar 4088.

### G126 + Reelo Bikes (bicicletaria da Vila)
- **No jogo:** "Reelo Bikes". **Objetos:** casa `Casa_G126_*` (centro das aberturas (−59,5; 54,5), fachada de x −66
  a −52,5) + prefab `Lojas_Rodas/PF_loja_bikes_vila` com pivô em **(−56; 0,16; 55,27)**, ocupando o trecho x −61…−51
  da G126. Ponto de loja `Pontos/loja_bikes_vila` (−56; 0,2; 55,3).
- **Como é:** casca de loja de 10 m com parede pintada **verde e amarela**, marquise de ACM com uma **corrente** de
  bicicleta como enfeite, vitrine de vidro com **porta automática** (abre 0,82 m), loja por dentro de x −4,8 a 4,8 e 3,8 m
  de fundo, pé-direito 3 m: **5 BMX penduradas**, painel de peças, **oficina com cavalete/calibrador**, rack de rodas,
  prateleira de peças, **TV "MANOBRAS"**, balcão do caixa (virado para a rua) e **paraciclo** na calçada. Retornos de
  parede (`Retorno_Esq`/`Retorno_Dir`) fecham as laterais; 3 luzes internas (`ReeloBikes_Luz`).
  O resto da G126 (oeste, x −66…−61) continua casa: reboco verde-limão e laranja-coral, tijolo aparente, telhado de telha,
  porta `Porta_08` em x −66, toldo, caixa d'água em (−55; 49) a 5,8 m.
- **Para que serve:** vende peças de BMX (aparência + desempenho, 4 níveis), manobras de bike (31 do catálogo) e
  serviços/cores; "E" no balcão abre a loja (`JogoLojasRodas.cs`, `Inventario` modo "bicicletaria"). Preços
  300/600 Coins e 100 Rubis.
- **Quem fica:** **Vendedor da Reelo Bikes Vila** (−52,8; 0,2; 51,9), atrás do balcão — avatar Genies com a camisa da
  loja (ficha `vendedor_da_reelo_bikes_vila`; na cena o filho chama `seu_carlos`).
- Fontes: memória `pipa-verse-bicicletaria-skate.md`; `cenarios/Lojas/Lojas_Bike_Skate_aprovada_2026-10-17.blend`;
  `tools/lojas_rodas/`.

### G132 — casa da Dona Cida (vizinha do jogador)
- **Objeto:** `Casa_G132_*`, centro (−46,7; 54,9), fachada x −47,6…−45,8. Térrea (laje ≈ 3 m), reboco **amarelo-claro**
  (fada75), faixas lisas creme, grade grafite, embasamento de pedra, 1 porta (`Porta_02` em (−45,8; 0; 54,9)) e 1 janela
  com guarnição de madeira, mureta de pedra com floreira, toldo, caixa d'água em (−45; 50).
- **Para que serve:** o marcador azul **C — "Ajuda à Dona Cida"** (missões diárias, libera depois do Cap. 2) fica na
  calçada em frente, em (−45,8; 56) (`Resources/Historia/marcadores.json`). A Dona Cida usa a ficha da NPC "Moradora
  alegre" (`diarias.json`: `fichaCida = moradora_alegre`). Na lista de 01/10 a G132 era uma das lajes sem escada
  (chão irregular no pé) — memória `pipa-verse-escadas-predios.md`.

### G131 — CASA DO JOGADOR
- **Objeto:** `Casa_G131_*` (peças novas) + `ANTIGA_Casa_G131_CaixaDagua` e `ANTIGA_Casa_G131_Vidros` (antigas,
  **desligadas**). Centro das aberturas (−36,1; 54,8), fachada x ≈ −40,8…−32,7. Térrea com laje a ≈ 3 m.
- **Como é (fachada aprovada em 16/10/2026):** paredes de **tijolo aparente** (textura de tijolo pedida pelo Eduardo) com
  partes em reboco **amarelo-mostarda** (fcb554) e faixas creme; embasamento de **pedras chanfradas** (stone wall);
  **73 telhas de beiral** (`Telha_Beiral00…72`) e telhado; **calha** com condutor e saída; **eletroduto** com ramal até o
  **relógio de luz** (`Medidor_Caixa` + `Medidor_Visor`); **placa com o número 131** (`Placa_Numero` +
  `Placa_Numero_Texto`); 10 janelas e 2 portas em modelos de abertura (`AbGLB_janela_predio_*`, `AbGLB_porta_loja_*`)
  e uma `Janela`; grade grafite; toldo; mureta de pedra com floreira; caixa d'água em (−33,6; 49,7).
  A **parte oeste virou garagem**: vão de 2,27 × 2,10 m (x −40,82…−38,55, face da parede em z 54,85), **portão de
  enrolar ondulado** (`Portao_Ondulado`) com guias dos dois lados, fechadura, puxador e soleira (`Garagem_Soleira`).
  Porta de pedestre `Casa_G131_Porta_03` em (−34,5; 0; 54,6).
- **Para que serve:**
  - Entrar pelo **portão da garagem** (−39,69; 55,4) leva à sala `Interiores/Interior_casa` (garagem); de dentro, "entrar
    no quarto" leva à cena `Quarto` (ver Interiores). Sair do quarto devolve o jogador à **calçada da G131**.
  - Marcadores no mapa/GPS: "Meu quarto"/`minha_casa` (portão) e `minha_bike`.
  - **BMX do jogador** (cópia da BMX azul) começa guardada na garagem; deixar a bike a ≤ 3,5 m do portão dá "guardar a
    bike e entrar". **Skate do jogador** fica perto do portão (retirada grátis).
  - Baú/inventário completo fica no quarto (`JogoQuartoDoJogador.cs`, 02/12/2026); antes ficava na porta da casa.
  - Prólogo, cena 3: o **reencontro com o Digo no portão** da G131 (cutscene P3 "o Digo esperando na calçada").
  - Ponto `porta_jogador` (−34,5; 0,16; 57,4) e `calcada` (−31,4; 0,16; 57,4) do roteiro.
- Fontes: memória `pipa-verse-historia-relo.md` ("CASA DO JOGADOR = G131"); `cenarios/casa_jogador/Fachada_G131_APROVADO_2026-10-16.blend`;
  `tools/historia/casa/fachada_*.py`; `Resources/Historia/pontos.json`; `JogoEquipamento.cs`, `JogoBike.cs`, `JogoPrologo.cs`.

### Calçada do Digo (entre a G131 e a G125)
- Ponto `calcada_digo` **(−30,5; 0,16; 57,4)**. É onde ficam os marcadores **D** que iniciam o Cap. 1 (m1.1 "Cola aí",
  para quem escolheu explorar no fim do Prólogo) e o Cap. 2 (m2.1 "Material emprestado"), e o marcador **T** da missão
  3.2 "O moleque atrás" (Tico). Missão 1.R = "Resenha na calçada" (sentar na calçada). Fonte: `marcadores.json`,
  `cap01.json`, memória `pipa-verse-marcadores-gta.md`.

### G125 — CASA DO DIGO (com laje da resenha e quintal com oficina)
- **Objeto:** `Casa_G125_*`, centro (−23,6; 54,6), fachada x −27,5…−18,1. **Sobrado de 2 pavimentos**, laje a 5,78 m.
  Reboco **azul-royal** (1f74e9) e **laranja-coral** (fc7446), faixas creme, grade grafite, embasamento de pedra,
  2 portas (`Porta_06` em x −27,5 e `Porta_05` em x −20,1) e 4 janelas com guarnição de madeira, mureta de pedra com
  2 floreiras, toldo, caixa d'água em (−27; 51) na laje. **Escada de agarrar 4084** em (−22,9; 54,6) (22 degraus até a
  laje; ponto `laje_digo_escada` (−22,9; 0,11; 55,4)).
- **Laje do Digo** (y 5,78) — "o barraco"/laje da resenha:
  - `Bairro_Vila/Cap2_Resenha_Lanche` em (−24,6; 5,78; 50,4) — **desligado** até a cena 2.R "Resenha na laje": um
    engradado servindo de mesa, **garrafa PET de guaraná 2 L**, 3 copos, **saco de pão kraft** e um pão solto (aprovado no
    Blender em 18/10, `cenarios/vila/Resenha_Laje_APROVADO_2026-10-18.blend`).
  - Pontos `laje_digo_lanche/jogador/digo/bia/pipa` (lugares de cada um na resenha). Marcador **D** da missão 3.5
    "Nome, cor e bandeira" fica na laje.
- **Cartaz do campeonato** — `Bairro_Vila/Cap2_Cartaz_Campeonato/Cartaz_Campeonato_1`, cartaz A2 no muro da frente em
  (−26; 1,16; 54,64), **desligado** até o gancho do fim do Cap. 2; o jogador o lê de (−26; 0,11; 56,6) (`cartaz_ver`).
- **Quintal com a oficina de pipa da Bia e do Digo** — `Bairro_Vila/Oficina_Quintal_G125` (aprovada em 16/10/2026,
  Cap. 2). Caixa x −28,7…−21,4, z 43,8…47,5, na grama plana atrás da casa (chão y ≈ −0,08). O NavMesh chega pelos dois
  lados da G125 (19 m desde a frente). Ponto `quintal_digo` (−22,7; 52,3). O que tem (nomes `OF_*` da cena):
  - **puxadinho** de 7 m × 3,2 m: 4 postes de eucalipto (`OF_poste_0…3`, linha z 44,4), viga, viga na parede, 6 caibros
    e **telha ondulada de fibrocimento** (`OF_telha`) caindo da parede para os postes;
  - **bancada de tábuas** (`OF_tabua_0…4`, 4 pés, prateleira de baixo) encostada na parede de trás;
  - em cima da bancada: **papel de seda** (`OF_seda`), **cola** e **cola branca** (`OF_cola`, `OF_colab`), **tesoura**,
    **cones de linha** (`OF_linha`), **rádio** (`OF_radio`);
  - **painel perfurado** de ferramentas na parede (`OF_painel`), **feixe de varetas de bambu** em pé no canto
    (`OF_varetas`), **engradado de plástico** e **engradado de madeira** (`OF_eng_pla`, `OF_eng_mad`), **banco**,
    **cesto**, **lâmpada** pendurada sob a telha (`OF_lampada`);
  - **3 pipas realistas penduradas na parede** (`PipaRealista_OF_pipa_parede_0…2`, z 47,4 — "as da Bia") e um **varal com
    9 tiras de rabiola** vermelha/amarela/azul (`OF_varal`, `Tira_OF_rabiola_0…8`) entre dois postes;
  - o filtro de barro foi tirado a pedido do Eduardo.
  - Uso: missão 2.1 (conserto da pipa rasgada no caixote: cola → papel → remendo → amarrar; pontos `oficina_varetas`,
    `oficina_conserto`, `oficina_seda`, `oficina_digo`, `oficina_bia`, `bia_vem`), 2.2 "Mede direito" (construção da
    primeira pipa) e 2.3 "A assinatura" (símbolo e nome). Marcador **B** da missão 3.4 "O pedido de desculpa" em
    `oficina_bia` (−23,6; 0; 45,6).
- Fontes: memória `pipa-verse-historia-relo.md`, `pipa-verse-missao-2-4.md`; `tools/historia/casa/q_oficina.py`;
  `cenarios/quintal_digo/Quintal_Digo_APROVADO_2026-10-16.blend`; `pontos.json`.

### G129 — Reelo Auto Mecânica ("Oficina do Tião")
- **Objetos:** casa `Casa_G129_*` (centro (−8,9; 55), fachada da frente em z 55, x −13…−1; laje 2,8…3,58; 1 pavimento,
  reboco azul-celeste) + prefab `Bairro_Vila/Lojas_Reelo/PF_Shop_ReeloMecanica`, pivô **(−7; 0; 55)**. POI
  `oficina · Oficina` e ponto `Pontos/oficina` em (−7; 0; 56,5). No arquivo antigo `reelo_city.json` o lugar se chama
  **"Oficina do Tião"**.
- **Como é (fachada aprovada e integrada em 19/10/2026, só por fora, sem interior):** **dois portões de enrolar ondulados**
  com trilhos, bandô, cadeados e puxadores; **porta de ferro com grade**; **placa 3D "REELO AUTO MECÂNICA"** com chaves
  cruzadas sobre engrenagem, pneu e xadrez; letreiro na laje **"INJEÇÃO · ELÉTRICA"** e **"FREIOS · SUSPENSÃO"**;
  faixas zebradas nos pilares; **rampas na sarjeta** para os carros (z 58,24…58,95); guia rebaixada; **pneus empilhados,
  galão e manchas de óleo realistas** na calçada. Escada de agarrar 4086 em (−1; 48) até a laje.
- **Quem fica:** **Dono da oficina (ao telefone)** — modelo `mecanico`, parado em (−8; 0; 56,8) falando ao celular.
- **Para que serve:** cenário e ponto de referência (sem loja jogável). Atenção: nos documentos de 15/10 a G129 chegou a
  ser escolhida como casa do jogador — foi corrigido: **G129 é a oficina, a casa do jogador é a G131**.
- Fontes: memória `pipa-verse-fachada-mecanica.md`; `cenarios/Lojas/Fachada_Mecanica.blend`; `tools/mecanica/`.

### Vão da escadaria (x −1…9)
Entre a G129 e a G122 fica o pé da escadaria principal (seção 1) e o ponto de nascimento.

### G122 — Reelo Wear (loja de roupas)
- **Objetos:** casa `Casa_G122_*` (centro (13,3; 55), x 9…19, 2 pavimentos, laje a 5,78 m; a casa original ainda tem a peça de reboco rosa-salmão `Paredes_f48989`) + prefab `Lojas_Reelo/PF_Shop_ReeloWear` em **(14; 0; 55)** + sala `Interiores/Interior_roupas` (loja no
  mapa). POI `loja_roupas · Loja de roupas` e ponto `lojaRoupas` (14; 0; 56,5). Nome antigo: "Modas Bela Vista".
- **Fachada (aprovada 07/10/2026):** placa 3D **"REELO"** (letras lisas) + **"WEAR"**, à esquerda (x 9,6…14,2), com
  silhuetas de camiseta e moletom; marquise de ACM brilhoso na cor da marca; **vitrine de vidro transparente** com porta
  dupla de alumínio (`Porta_Folha_0/1_aberta`); parede pintada de reboco; a sacada antiga foi removida; escada de agarrar
  4081 atrás (9; 48,5).
- **Por dentro** (x 9,2…18,8, fundo z ≈ 51,2, pé-direito 2,6 m): **araras laterais** com 10 roupas Genies (vestidos,
  camisetas, short, saias — `roupa_dress_*`, `roupa_shirt_*`, `roupa_shorts_1_es`, `roupa_skirt_*`), roupas dobradas em
  **2 mesas**, prateleiras esquerda e direita, **mural de bonés 6 × 3** (`expor_bone_0…17`) e **neon de coroa** no fundo,
  **2 mochilas** expostas (`expor_bag_0/1`), **provador** com cortina, espelho, moldura, trilho e testeira no canto
  (9,2; 51,2), **balcão do caixa** (17,6; 52,7). Entrada (15; 0,1; 54,2), porta (15; 0; 54,7).
- **Quem fica:** **Vendedora da loja de roupas** (modelo `dona_da_venda`) na calçada (14; 0; 56,6); ponto do vendedor
  dentro (16,4; 51,8).
- **Para que serve:** loja de roupas/bonés/mochilas (provar e comprar). Marcador **D** da missão 3.6 "A mochila" na
  calçada (14; 57,4).
- Fonte: memória `pipa-verse-fachadas-lojas.md`; `tools/fachadas/placa_reelo_wear_APROVADA.py`,
  `fachada_reelo_wear_APROVADA.py`.

### G121 — Reelo Pipas (loja de pipas)
- **Objetos:** casa `Casa_G121_*` (centro (24,3; 55), x 20…30, 2 pavimentos, laje a 5,78 m; a casa original ainda tem a peça de reboco amarelo-ouro `Paredes_fec350`) + prefab `Lojas_Reelo/PF_Shop_ReeloPipas` em **(25; 0; 55)** + sala `Interiores/Interior_pipas`.
  POI `loja_pipas · Loja de pipas`, ponto `lojaPipas` (25; 0; 56,5). Nome antigo: "Pipas do Zé".
- **Fachada (aprovada 07/10/2026, "Ta perfeita"):** **placa 3D de 4,6 × 2,5 m** "REELO PIPAS" (letras com bevel e
  contorno escuro, ícones), **parede azul-céu**, **marquise laranja com bandeirinhas**, mural, **vitrine de vidro** com
  porta dupla (`Porta_Folha_0/1_aberta`), **expositor de pipas na calçada** (`Collider_Expositor_Pipas`); tudo menos a
  parede em ACM brilhoso liso. Escada de agarrar 4080 atrás (20; 48,5).
- **Por dentro** (x 20,2…29,8, fundo z 51,2, pé-direito 3,0 m): **painel de pipas** à esquerda, **estante de carretéis** à
  direita, **ilha** no meio, **pipa-logo com coroa** no fundo, caixa no canto, pipas no teto. As pipas são as **pipas
  realistas aprovadas** (`Pipas_Realistas`: 5 no teto, 15 em três painéis, 3 no expositor, a do logo do fundo e a do
  ícone da placa). Balcão (21,7; 52,6), vendedor (23,1; 51,8), entrada (24,3; 0,1; 54,2), porta (26; 0; 54,7).
- **Quem fica:** **Vendedor da loja de pipas** (modelo `seu_carlos`) na calçada, (25; 0; 56,6).
- **Para que serve:** loja de pipas da Vila — pipas montadas, peças (armação, vela, cabresto, rabiola, reforços),
  linha, carretel, níveis 1–4 em Coins/Rubis (Bíblia Parte 3), completar linha, recuperar pipa cortada que foi parar na
  loja, skins; cada cartão mostra a peça isolada e o acabamento por nível (padrão, Street = grafite, Pro = cromado,
  Lendário = dourado); baú da loja próprio. É liberada no tutorial do Cap. 1.
- Fontes: memórias `pipa-verse-fachadas-lojas.md`, `pipa-verse-lojas-vitrine.md`, `pipa-verse-historia-relo.md`.

### G124 — Barbearia da Quebrada (parte oeste) + casa (parte leste)
- **Objetos:** casa `Casa_G124_*` (centro (45,7; 54,8), fachada x 37,5…51,5, 2 pavimentos, laje a 5,78 m, reboco
  rosa-salmão e amarelo-claro, tijolo aparente, 2 portas residenciais (`Porta_08` x 46,8 e `Porta_07` x 51,5) e 5 janelas
  com guarnição, mureta de pedra com 2 floreiras, toldo, escada de agarrar 4083 em (53,6; 54,5)) + prefab
  `Lojas_Reelo/PF_Shop_BarbeariaDaQuebrada` em **(38,75; 0; 54,61)** + salão real `Interiores/Interior_barbearia` +
  móveis novos `Lojas_Reelo/Barbearia_Interior_T22`. Nome antigo: "Barbearia do Tonho".
- **Fachada (aprovada 07/10/2026, "Pode implementar"):** placa 3D com **topo em arco**, **barber poles** cilíndricos,
  medalhão, tesouras e "QUEBRADA" com gotas; **laje vermelha de tijolinho**, **pilar liso azul-marinho**, **toldo listrado**,
  **cavalete "NO CAPRICHO"** na calçada (sem preço); **porta de vidro** com portal marinho (folhas em x 39,4 e 40,2) e
  **janela de vidro** na parede marinho (x 35,95…38,15, altura 0,95…2,45).
- **Por dentro** (salão x 35,75…41,55, fundo z 51,3, pé-direito 2,75 m): **espera com sofá** à esquerda de quem entra,
  **mesinha** de mármore, **planta**, **3 bancadas com gaveteiros e puxadores**, **3 espelhos ornamentados**, **cadeiras**,
  **expositor** de produtos com puxadores, **neon de coroa** (tubo, presilhas, espaçadores), **poste de barbeiro**
  (base, cúpula, braço, anel), **2 prateleiras com mão-francesa**, **TV no suporte de braço**, **painéis de luz** no teto,
  produtos (shampoo, loção, spray) e **potes de pomada de vidro com rótulo** (`T22_*`, móveis realistas da tarefa T22,
  aprovada em 22/10/2026). A **cadeira do barbeiro aprovada** fica em (38,95; 52,45), virada para a rua
  (`cadeira_barbeiro`, ponto `cena`/`assento` (39; 52,5)); balcão (38; 52,5); barbeiro/vendedor (37,8; 52,5). Piso
  corrigido sem z-fighting (T20). Entrada (39,8; 0,1; 54,1), porta (39,8; 0; 54,5); o aviso é "E entrar na Barbearia da
  Quebrada".
- **Para que serve:** cortar o cabelo — o jogador senta na cadeira (pose `barbearia_sentado`), o avatar tira a peça de
  cima e veste a **capa de barbeiro** de tecido gravado (`CapaBarbeiroGravada.cs`), a câmera fica de frente.
- Fontes: memórias `pipa-verse-fachadas-lojas.md`, `pipa-verse-barbearia.md`, `pipa-verse-tarefas-21-10.md`;
  `tools/agentes_21-10/T20_piso_barbearia`, `T21_barbearia_quadro_toalha`, `T22_barbearia_lowpoly`.

### G130 — casa
Ver a ficha na seção 14 (térrea verde-água e amarelo-claro, toldo, escada de agarrar 4087).

### G123 + Reelo Skate (loja de skate da Vila)
- **Objetos:** casa `Casa_G123_*` (centro (72,8; 54,1), x 68…77, 2 pavimentos, laje a 5,78 m, reboco azul-royal e
  amarelo-ouro, escada de agarrar 4082 em (78,6; 51,8)) + prefab `Lojas_Rodas/PF_loja_skate_vila` com pivô
  **(72,55; 0,16; 54,49)** (fachada em z 54,49). Ponto `Pontos/loja_skate_vila` (72,5; 0,2; 54,5).
- **Como é:** parede **roxa e amarela**, **marquise quadriculada**, vitrine com porta automática, **parede com 18 shapes**,
  painel de trucks, rodas, rolamentos e lixas, **balcão de vidro**, **funbox** dentro da loja, **TV "MANOBRAS"**,
  prateleira baixa; calçadas próprias dos dois lados (`Collider_CalcadaEsq/Dir_Skate`); 3 luzes (`ReeloSkate_Luz`).
- **Quem fica:** **Vendedor da Reelo Skate Vila** (75,8; 0,2; 51,1), atrás do balcão (Genies, camisa da loja).
- **Para que serve:** peças de skate (shape, lixa, estampa, trucks, rodas — 4 níveis) e o catálogo de **31 manobras de
  skate** (teclas 1–4 no skate), cores e serviços (`LojaSkate.cs`, `Inventario` modo "skate").
- Fonte: memória `pipa-verse-bicicletaria-skate.md`.

## 4. Patamar de 3 m — encontro com o Digo, beco, campinho

### Topo da escadaria e "primeiro encontro com o Digo"
- **Digo** — `Moradores/Digo` (modelo `digo_novo`; há um `Digo_antigo_desligado_digo2` inativo dentro) em **(8; 3; 31)**,
  giro −23°. POI `digo · Digo` e ponto `Pontos/digo` no mesmo lugar. No rascunho da demo: ponto 2, "patamar central junto
  à escadaria principal". O Digo é adulto desde 20/10/2026 (memória `pipa-verse-digo-adulto.md`).
- **Moradora alegre** (modelo `dona_lucia`) — anda em z 38,5 de x 9 a −3, no alto da escadaria. A mesma ficha
  ("moradora_alegre") veste a Dona Cida das missões diárias.
- **Árvores**: árvore média em (12,2; 3; 22,7) e árvore média 2 em (−6; 3; 28,5) (`ModelosCenario`).
- **Viela que desce/sobe** — ponto `viela_desce` (−8; 12) e **escadaria de rua 1462** (`Escada_1462`, x −7…−1, z 8,2…12,5),
  que sobe do patamar de 3 m para o de 6 m.

### Beco
- **POI** `beco · Beco` e ponto `Pontos/beco` em **(16,5; 3; 34)**. É a passagem estreita norte–sul entre a G107
  (x 9…15) e a G82 (x 18…), com piso próprio (`ReeloCity/obj11_f4e91a`: x 15…18, z 26…42, y 3,02 — dado de
  `tools/cena_objetos.json`, 29/09) e **grafite** na parede (x 17,98, z 33…35). Por cima, as platibandas das duas casas
  ganharam muretas grossas com colisão (`Vila_Muros_T04/Platibanda_G107_Oeste` (8,9; 8,6; 34) e `Platibanda_G82_Oeste`
  (17,9; 11,4; 34)).
- **Para que serve:** no rascunho da demo é o ponto 8, "queda da pipa cortada — beco conectado ao campinho; evento
  espontâneo". Liga a área do Digo ao campinho.

### Campinho (campo de futebol da Vila)
- **Objetos:** grama `Vila_Mapa_ChaoIrregular/grama_obj12_dfc8bc_0_0` (x 21,9…52, z −8…23,85, y ≈ 3,03), pinturas
  `Bairro_Vila/Campinho_Pinturas` (1,5 cm acima da grama), **traves** `Vila_Rua/Trave_1` (37; −7) e `Trave_2` (37; 23),
  muros `Vila_Muros_T04/Muro_Campinho_Norte`, `Muro_Campinho_Sul`, `Campinho_Interior` (37; 3; 8),
  passagens `Passagem_Campinho_Oeste` (22,1; 3; 7,9) e `Passagem_Campinho_Leste` (51,9; 3; 7,9), e ao sul o
  **canteiro de terra** com `Muro_Canteiro_Fundo` (37; 3; −11,6). POI `campinho · Campinho` e ponto `Pontos/campinho`
  em **(37; 3; 8)**.
- **Como é:** campo de **30 × 28,1 m** com gol de **5 m** (medidas reais em `tools/campinho/medidas.json`), linhas no
  padrão FIFA em escala (grande área 16,7 × 4,7 m, pequena área 8,1 × 1,6 m, círculo central de raio 2,6 m, marca do
  pênalti a 3,1 m), **14 listras de corte** na grama, 1 m de grama entre a lateral e a borda. Pinturas aprovadas em
  15/10/2026 (`tools/campinho/gerar_pinturas_aprovado_2026-10-15.py`). Muros de alvenaria com espessura real (≥ 0,15 m),
  capa chanfrada e colisão para jogador e NPC (tarefa T04, aprovada 29/10). As duas **passagens de 1,6 m** no meio das
  laterais oeste e leste ficaram por decisão do Eduardo. **O campinho fica livre, sem casas** (decisão de 29/10).
- **Para que serve:** pelada de futebol com NPCs (`PeladaPES`): ao chegar no campinho aparecem os botões para jogar
  com eles (memória `pipa-verse-basquete-unity.md`). No rascunho da demo: ponto 7, "missão principal · campinho".
- **Em volta (patamar 3 m):**
  - **Crianças na amarelinha 1 e 2** (modelos `menino_1` e `menina_1`) em (31; 3; 26) e (27,5; 3; 26,5), com a
    amarelinha pintada no chão (reta, aprovada em 29/10 — T05). A ficha da criança 1 é o "Lucas" das diárias.
  - **Adolescente do campinho** (`menino_2`) anda em z 25,6 de x 54 a 22, na beira norte do campo.
  - **Galinhas**: 3 terreiros com 2 galinhas cada — (44; 27), (20; −9) e (51,6; −5,4) (`Resources/Animais/galinhas_pontos.json`).
  - **Gatos**: 5 — laranjado (34; −9), branco (46; 21), preto (22,4; 13,4), siamês (50; 1), laranjado (36; 7)
    (`gatos_pontos.json`).
- Fontes: `tools/campinho/`, memória `pipa-verse-tarefas-21-10.md`, `tools/agentes_21-10/T04_muros/`.

### Casas do patamar de 3 m
Três fileiras (z ≈ 41, 29, 17) a oeste do campinho e um grupo a leste (x 60–80). Ver as fichas na seção 14.
Escadas de rua que saem deste patamar: **1462** (x −4, z 10 → patamar 6) e **1463** (x 57,5…62,5, z −13,8…−9,5, do lado
leste do campinho → patamar 6).

---

## 5. Patamar de 6 m — Pracinha da Vila e vielas

### Pracinha da Vila (laje de empinar)
- **Objetos:** piso liso **azul-marinho** de 12 × 12 m (`ReeloCity/obj18_1c2241`, x −32…−20, z −32…−20, y 6,03 —
  chamado de "quadra" nas fontes), muretas `Vila_Muros_T04/Mureta_P6` (−38,2; 6; −26,2) e `Mureta_P6_Sul_b` (−14; 6; −40,2),
  **biruta** num poste de 6 m (`ReeloCity/obj37_*`, (−42; 6…12,3; −36); ponto `Pontos/windsock` (−42; 6; −36)).
  **Atenção ao nome:** o POI da cena chama `praca · Praça do Vento` (herança da demo, onde a "Praça do Vento" era esta
  laje) e o ponto `Pontos/praca` fica em **(−26; 6; −26)**; no jogo e na história o lugar é a **Pracinha da Vila**
  (`reelo_city.json`: "Pracinha da Vila"; `pontos.json`: `pracinha` (−24; 6,03; −24)). A Praça do Vento de verdade é
  outro bairro (x 547…925).
- **Como é:** laje plana e aberta no alto, cercada por casas de 2–4 pavimentos, boa para empinar; **grafites** no paredão
  do lado sul (z ≈ −46, x −9…−7, −19…−17, −45…−42, a 6–9 m de altura — `cena_objetos.json`); **2 árvores grandes**
  em (−8; 6; −20) e (−43; 6; −34); um poste no meio dos fios.
- **Pistas do vento (Cap. 1, evento de "ler o vento"):** `Bairro_Vila/Cap1_PistasVento` —
  **varal** balançando em (−38,5; 6; −36,5), **folhas secas** em (−25; 6; −29) e uma **sacola presa no fio** (desligada
  hoje) em (−24,9; 15,8; −47). Aprovadas em 15/10 (`cenarios/vila/Pistas_Vento_APROVADO_2026-10-15.blend`).
  Pontos `pracinha_sacola`, `pracinha_varal`, `pracinha_folhas`, `pracinha_pipas` (−18; 6,03; −26), `pracinha_voo`.
- **Cap. 1, evento do "mandado" (provavelmente a missão 1.2 "Caiu!"):** a pipa cai do céu (`mandado_ceu` (−20; 28; −30)) num telhado
  (`mandado_telhado` (−25; 13,4; −8)), desce no portão (`mandado_portao` (−25; 6; −4)); um cachorro vem de (−45; 6; −4) e
  foge por (−55; 6; −4) → (−55; 6; 8); o empinador **Marreco** vem de (−10; 6; −4). Isso acontece na **viela de trás da
  Pracinha** (y 6, z −12 a −4).
- **Quem fica (objetos em `Moradores`):**
  - **Rival** (modelo `menino_6`) em (−36; 6; −32) — empinador rival da Pracinha.
  - **Gari varrendo** (modelo `noiado`, com vassoura) em (−32; 6; −24) — anima a varrição aprovada no Blender
    direto nos ossos (memória `pipa-verse-gari-praca.md`).
  - **Malandro da praça** (`malandro`) — anda de (−40; 6; −20) a (−16; 6; −30).
  - **Passeante da praça** (`tia_marcia`) — dá a volta num quadrado x −12…−42, z −16…−36, parando para olhar.
  - **Rapaz bebendo refrigerante** (`menino_5`, com lata) em (−21; 6; −13,5).
  - **Morador sentado** (`menino_3`, num banquinho) em (−8; 6; −27).
  - **Molecada empinando**: 20 a 30 empinadores NPC na Pracinha (grupo 1 do `Missao.cs`, "mundo vivo"), com cortes entre
    eles e gente correndo atrás de pipa cortada (memórias `pipa-verse-empinadores-lotados.md`, `pipa-verse-missoes-demo.md`).
- **Bike e skate soltos:** `BMX_Azul_inicio` (−28; 6; −20) e `Skate_BMX_Azul_inicio` (−30,4; 6,1; −19,1).
- **Missões:** marcador **M** (3.1 "Marreco não solta") em `pracinha`; 3.7 "Treino que não parece treino" em
  `pracinha_voo`. Fim do Prólogo: `Missao.SairDoConvite` povoa a Pracinha.
- **Atenção (01/12/2026):** o Eduardo caiu através do piso da Pracinha e ficou preso 6 m abaixo; a lei nova manda a
  colisão do chão ser a malha do visual (memória `feedback-chao-colisao-exata.md`).

### Vielas e casas do patamar de 6 m
- Cinco fileiras de casas (z ≈ 5, −5, −13, −22, −35). Escadas de rua que saem daqui para o patamar de 9 m:
  **1464** (x −28,5…−23,5, z −45,8…−41,5, atrás da Pracinha) e **1465** (x 57,5…62,5, z −45,8…−41,5, lado leste).
- **Atalho de lajes** — POI `lajes · Atalho de lajes` em **(−62; 6; 0)**: rota pelos telhados do lado oeste. As escadas de
  concreto **2018** (x −57,5, z 13 → 10, de 3 a 4,95 m), **2019** (z −7,6 → −10,3, de 6 a 7,65 m), **2020** (z −14,6 → −18,6,
  de 6 a 8,55 m) e **2021** (x −65 → −57,5, z ≈ −62, de 9 a 13,95 m) sobem de laje em laje nesse corredor. No rascunho
  da demo: ponto 10, "atalhos por lajes e mirante".

---

## 6. Patamar de 9 m
Três fileiras de sobrados mais altos (z ≈ −46, −58, −70), muitos com 3–4 pavimentos e lajes a 14,8–17,6 m — as lajes mais
altas do bairro, alcançadas por escadas de agarrar de 22 e 33 degraus e por duas escadas de ferro. Postes: 17.
Escada de rua **1466** (x −3…3, z −79,6…−73,5) sobe daqui (y 8,8) para o Mirante (y 13–14). Escada de ferro **3002**
(79,6; −72,5) vai de 9 a 17,6 m no canto sudeste. Fichas na seção 14.

## 7. Topo do morro — Mirante (13 m)
- **POI** `mirante · Mirante` e ponto `Pontos/mirante` em **(0; 13; −88)**; mureta `Vila_Muros_T04/Mureta_P13`
  (0; 13; −88,2) na beira; poste `Poste_24` (0; 13; −93,9); **palmeira** (−24,5; 13; −88,4) e **árvore grande**
  (22,6; 13; −91,3).
- **Como é:** o ponto mais alto da Vila; atrás dele a grama sobe até 27 m (z −112…−142). Rascunho da demo: ponto 11,
  "ponto de vista no alto do morro" / "ponto alto para observar o bairro".
- **Quem fica:** **Moça no mirante** (modelo `menina_3`) parada em (−3; 13; −90).
- **Bike solta:** `BMX_Preta_mirante` (2; 13; −88).
- **Casas do topo:** G3, G2, G16, G1, G15 (z ≈ −79), seção 14.

## 8. Platô sul (nível do chão) — casas T09 e pista de skate

### Casas T09 (pedido T09 "platô da Vila", 26/11/2026)
- **Objeto:** `Bairro_Vila/Vila_Casas_T09` — 7 casas **copiadas de casas originais** e postas no platô de chão
  (y ≈ −0,13) ao sul do morro, giradas 180°, com as portas viradas para o sul (−z, para a rua do anel):

| Casa | Cópia de | Centro (x; z) | Pegada x / z | Portas (x) |
|---|---|---|---|---|
| `Casa_T09_1_G81` | G81 | (−88,1; −102) | −94,2…−81,9 / −105,7…−98,3 | −84 |
| `Casa_T09_2_G89` | G89 | (−74,1; −101,9) | −80,1…−68,1 / −105,7…−98,1 | −75,9 e −70,2 |
| `Casa_T09_3_G87` | G87 | (−60,3; −101,5) | −66,2…−54,4 / −105,7…−97,3 | −64,5 e −58,7 (+ sacada) |
| `Casa_T09_4_G78` | G78 | (−48,7; −102,8) | −52,6…−44,8 / −105,7…−100 | −50,4 |
| `Casa_T09_5_G113` | G113 | (−79; −90,2) | −84,7…−73,3 / −93,7…−86,6 | −81,7 e −75,3 |
| `Casa_T09_6_G105` | G105 | (−65,8; −90) | −71,4…−60,3 / −93,7…−86,3 | −70 e −62,1 |
| `Casa_T09_7_G115` | G115 | (−53,1; −89,4) | −58,4…−47,8 / −93,7…−85,1 | −56,1 e −49,3 |

  Cada uma tem as mesmas cores e peças da original (paredes, laje, vidros, pedras, caixa d'água, guarnições).
  Fonte: `tools/pedidos_2026-11-26b/t09_plato_vila/casas_t09.csv` e `aplicar_log.txt` (o registro também troca o material
  dos paredões de patamar `Vila_Patamares_pedra` de pedra para concreto).

### Pista de skate da Vila
- **Objeto:** `Lojas_Rodas/PF_pista_skate_vila` em **(72; −0,08; −92)**, ponto `Pontos/pista_skate_vila`.
- **Como é:** pista de concreto (textura Concrete034) com metal (Metal032), sem low poly, aprovada em 17/10/2026:
  **2 quarter pipes** (leste e oeste, com coping), **bank**, **escada com corrimão e borda**, **ledge**, **manual pad**,
  **funbox** com ledges e **rail**, **flatbar** — **13 trilhos de grind** (`Grind/Grind_*`). A chapa xadrez da frente das
  rampas foi apagada (19/10). `Obstaculo_Moradores` afasta os NPCs da pista. Subida 6 cm para não piscar.
- **Para que serve:** andar de skate/BMX e treinar manobras e grinds.
- Fonte: memória `pipa-verse-bicicletaria-skate.md`, `cenarios/Pistas/Pistas_Skate.blend`, `tools/lojas_rodas/gerar_pista.py`.

## 9. Escadas, muros e chão do bairro

Regra do Eduardo (01/10/2026): **todo telhado da Vila tem de ser alcançável**, para buscar pipa caída em qualquer laje.
Subida de 6 m ou mais = escada de ferro; menos de 6 m = escada de concreto; onde nenhuma cabe = escada de agarrar.
Todas as escadas novas têm o degrau padrão (piso 0,27 m, espelho 0,1875 m). Em 02/10, 110 das 133 lajes eram alcançáveis;
ficaram sem acesso 19 lajes de telha e as G128, G131, G132 (memória `pipa-verse-escadas-predios.md`).

### 9.1 Escadarias de rua (ligam os patamares) — `Bairro_Vila/Vila_Mapa_EscadasBlender`
Degraus de concreto com bico chanfrado e gasto, textura de concreto tingida em tom areia, corrimão (`Corrimao_14xx`).
Fonte das posições: `tools/cena_objetos.json`; gerador `tools/escadarias_rua_blender.py`.

| Escada | Onde (x; z) | De → para | Uso |
|---|---|---|---|
| 1461 | x 1…7, z 43,2…47,5 | rua (0) → patamar 3 | **Escadaria principal**, ao lado do nascimento |
| 1462 | x −7…−1, z 8,2…12,5 | 3 → 6 | Viela central (ponto `viela_desce`) |
| 1463 | x 57,5…62,5, z −13,8…−9,5 | 3 → 6 | Lado leste, perto do campinho |
| 1464 | x −28,5…−23,5, z −45,8…−41,5 | 6 → 9 | Atrás da Pracinha |
| 1465 | x 57,5…62,5, z −45,8…−41,5 | 6 → 9 | Lado leste |
| 1466 | x −3…3, z −79,6…−73,5 | 9 → 13 | Sobe para o **Mirante** |

### 9.2 Escadas de concreto em lajes (2001–2021)
Visual em `Bairro_Vila/Vila_Mapa_EscadasLaje` (21 conjuntos alvenaria + piso + ferro/guarda-corpo) e colisão na raiz
`EscadasLaje/EscadaLaje_20xx/colisao` (degraus, grades e guias). Largura 0,9 m. Fonte: `tools/escadas_laje_plano.json`.

| Escada | Pé (x; z) | Alturas | Casa vizinha |
|---|---|---|---|
| 2001 | (−70,6; 40,2) | 3 → 8,78 (2 lances, 30 degraus) | G106/G117 |
| 2002 | (74; 10,6) | 3 → 8,78 (2 lances) | G85 |
| 2003 | (−20; 21,9) | 3 → 5,98 | G112 |
| 2004 | (−32,7; −0,6) | 6 → 8,98 | G92 |
| 2005 | (8,9; −32,5) | 6 → 8,98 | G94 |
| 2006 | (−67,8; −20,4) | 6 → 8,98 | G95 |
| 2007 | (−76,4; −38,5) | 6 → 8,98 | G96 |
| 2008 | (13; −31) | 6 → 8,98 | G94 |
| 2009 | (56,2; −53,1) | 9 → 11,98 | G21 |
| 2010 | (3,8; −53,8) | 9 → 11,98 | G25/G4 |
| 2011 | (−32,4; −47,6) | 9 → 11,98 | G49 |
| 2012 | (42,4; −60,8) | 9 → 14,78 (2 lances) | G58 |
| 2013 | (−52,9; −64,5) | 9 → 11,98 | G14 |
| 2014 | (−67,8; −59,7) | 9 → 11,98 | G57 |
| 2015 | (−24,4; −71,9) | 9 → 11,98 | G61 |
| 2016 | (−66,2; −71) | 9 → 14,78 (2 lances) | G33 |
| 2017 | (−81,7; −76,8) | 9 → 11,98 | G62 |
| 2018 | (−57,5; 13,4) | 3 → 4,95 | atalho de lajes |
| 2019 | (−57,5; −7,6) | 6 → 7,65 | atalho de lajes |
| 2020 | (−57,5; −14,6) | 6 → 8,55 | atalho de lajes |
| 2021 | (−65; −62,5) | 9 → 13,95 (2 lances) | atalho de lajes / G57 |

### 9.3 Escadas de ferro em zigue-zague (3001, 3002)
Visual em `Bairro_Vila/Vila_Mapa_EscadasFerro`, colisão em `EscadasFerro/EscadaFerro_300x`. Faixa de 0,9 m, 6 lances.
- **3001** — centro (−29,1; 34,1), de 3 a 11,58 m: sobe a lateral da **G89** (patamar 3 m, fileira z ≈ 29).
- **3002** — centro (79,6; −72,5), de 9 a 17,58 m: canto sudeste, ao lado da **G9**.
Fonte: `tools/escadas_ferro_plano.json`.

### 9.4 Escadas de agarrar (4001–4089)
- Raiz `EscadasMao` — 89 escadas `EscadaMao_40xx` (com laterais) + `VaoMureta_40xx` (abertura na mureta da laje por onde
  se passa) — e peças `Casa_G*_EscadaMao_*`/`Casa_G*_VaoMureta_*` dentro das casas. Uma por casa (o número do "grupo" é
  o número G). Degrau a cada 0,25 m, encostada na parede (0,18 m). Tamanhos: 11 degraus (laje de 1 pavimento acima do
  pé), 22 (2) e 33 (3). **Shift** sobe rápido (animação aprovada em 08/10).
- Lista completa com posições em `tools/escadas_mao_plano.json`; cada ficha da seção 14 diz qual é a da casa.
- Escadas cujo número de casa **não tem mais peças `Casa_G` na cena**: 4014 (grupo 19), 4016 (22), 4017 (23),
  4034 (51), 4035 (52), 4049 (73), 4057 (86), 4063 (98), 4064 (99) e 4085 (127). Sem descrição nas fontes de onde foram
  parar essas casas (a escada continua).

### 9.5 Paredões, muros e frentes
- **Paredões dos patamares** — `Bairro_Vila/Vila_Patamares_pedra` (uma malha só, `inst24_1_tri_pedra_fff4e0`, x −85…85,
  z −110…43, até 13 m): os muros de arrimo que formam os degraus do morro. Originalmente de pedra; o pedido T09
  (26/11/2026) registra a troca do material para concreto.
- **Muros e muretas grossos com colisão (T04)** — `Bairro_Vila/Vila_Muros_T04`: muros do campinho (norte, sul,
  interior), muro do canteiro do fundo, as 2 passagens do campinho, `Mureta_P6` e `Mureta_P6_Sul_b` (Pracinha),
  `Mureta_P13` (Mirante), platibandas oeste da G107 e da G82 (beco).
- **Frentes de pedra** — `Bairro_Vila/Vila_FrentesPedra/FrentePedra_G##` (110 casas): mureta baixa (≈ 1,05 m) de pedra
  na frente de cada casa, com **capa de granito**, painéis, pontas, cantos, "dentes", **soleira** na porta e
  **floreiras de pedra** (algumas com planta, ex.: monstera na G72). A maior é a da G21 (152 peças).
- **Guarnições** — `Bairro_Vila/Vila_Guarnicoes/Guarnicao_G##_porta|janela` (634): molduras de **madeira** em volta de
  portas e janelas, com 3 níveis de detalhe (LOD0–2).
- **Toldos** de lona nas G124–G126 e G130–G133; **ramais elétricos** em 106 casas.

### 9.6 Chão
- `Bairro_Vila/Vila_Mapa_ChaoIrregular`: 6 placas de **asfalto** (`asfalto_obj3_*`), a **grama** do campinho (`grama_obj12_*`) e 2 placas de
  **terra** (`terra_obj13_*`, `terra_obj14_*`).
- Calçadas da rua em concreto (y 0,16); patamares com piso de concreto/pedra; quintais em grama (y ≈ −0,08).
- Lei de 02/12/2026: colisão de chão = a malha do visual, nunca simplificada.

### 9.7 Vasos e plantas
- `Bairro_Vila/Vila_Mapa_Vasos` está vazio hoje: os vasos (arbusto, palmeirinha, folhagem) são instâncias. A lista
  antiga do jogo em Three.js (`reelo_city.json`) tinha 794 vasos, a maioria nas lajes e calçadas dos patamares 3, 6, 9 e 12 m.
- **Não há vasos na frente das lojas** (o Eduardo mandou tirar em 08/10).
- Árvores: 7 palmeiras na calçada da rua, 1 palmeira e 1 árvore grande no Mirante, 2 árvores grandes na Pracinha, 2 árvores
  médias no patamar de 3 m (perto do Digo).

---

## 10. Interiores da Vila

| Interior | Objeto | Onde fica | O que tem |
|---|---|---|---|
| Loja de pipas | `Interiores/Interior_pipas` | **No mapa**, dentro da G121 (marcador `no_mapa`) | colisões (chão, fundo, frente, laterais, teto, estante, ilha, balcão do caixa), pontos entrada/porta/balcão/vendedor/cena/reflexo — ver G121 |
| Loja de roupas | `Interiores/Interior_roupas` | No mapa, dentro da G122 | provador, 10 roupas Genies, 18 bonés, 2 mochilas, mesas, prateleiras — ver G122 |
| Barbearia | `Interiores/Interior_barbearia` + `Lojas_Reelo/Barbearia_Interior_T22` | No mapa, dentro da G124 | cadeira do barbeiro aprovada, sofá, mesinha, planta, expositor, bancadas — ver G124 |
| Garagem da casa do jogador | `Interiores/Interior_casa` | **Sala separada** em (−800; 300; −740), entra-se por teleporte pelo portão da G131 | piso, teto, paredes, **portão de enrolar** de 30 lâminas com trilhos e puxador, **prateleira** (4 pés, 3 tábuas), **4 caixas**, faixas da **vaga da bike**, lâmpada e luminária, porta de madeira para o quarto. O quarto antigo que ficava aqui foi apagado em 02/12/2026 |
| Quarto do jogador | sala `Interior_prologo_crianca` da cena **`Quarto`** | Cena própria (só ela carrega) | cama, guarda-roupa com espelho de verdade, mesa com caderno, janela, porta de madeira e o **baú** (inventário completo). É o quarto do Prólogo; o jogo sempre recomeça aqui. Marcador "Meu quarto" no portão da G131 |

Os três interiores de loja ficam **desligados** na cena e são ligados pelo código quando o jogador entra
(`JogoInteriores.cs`, `salaNoMapa`: não apaga o sol). Fontes: memória `pipa-verse-fachadas-lojas.md`,
`JogoQuartoDoJogador.cs`, memória `pipa-verse-historia-relo.md`.

---

## 11. Moradores da Vila (NPCs fixos da cena)

Posições do Unity tiradas de `Moradores/*` na cena; rotas de `reelo_city.json` convertidas para o Unity (x espelhado).

| Nome no jogo | Modelo | Onde | O que faz |
|---|---|---|---|
| Digo | `digo_novo` | (8; 3; 31), topo da escadaria | personagem principal da história |
| Adolescente no topo da escadaria | `menino_4` | (−2,5; 3; 41) | parado |
| Moradora alegre | `dona_lucia` | z 38,5, x 9 → −3 | anda; ficha usada pela Dona Cida |
| Pedestre apressado | `rapaz` | rua, z 64,5, x −60 ↔ 60 | anda rápido |
| Seu Zé (idoso) | `seu_ze` | rua, z 69, x −40 ↔ 20 | anda devagar; ficha do Seu Antônio (diárias) |
| Jovem descolado | `menino_6` | calçada norte, z 73, x 45 ↔ −30 | anda |
| Vendedor da loja de pipas | `seu_carlos` | (25; 0; 56,6) | vende na Reelo Pipas |
| Vendedora da loja de roupas | `dona_da_venda` | (14; 0; 56,6) | vende na Reelo Wear |
| Dono da oficina (ao telefone) | `mecanico` | (−8; 0; 56,8) | fala ao celular na frente da Reelo Mecânica |
| Vendedor da Reelo Bikes Vila | Genies (`seu_carlos`) | (−52,8; 0,2; 51,9) | atrás do balcão |
| Vendedor da Reelo Skate Vila | Genies (`seu_carlos`) | (75,8; 0,2; 51,1) | atrás do balcão |
| Criança na amarelinha 1 | `menino_1` | (31; 3; 26) | pula amarelinha; ficha do Lucas (diárias) |
| Criança na amarelinha 2 | `menina_1` | (27,5; 3; 26,5) | pula amarelinha |
| Adolescente do campinho | `menino_2` | z 25,6, x 54 ↔ 22 | anda na beira do campinho |
| Rival | `menino_6` | (−36; 6; −32), Pracinha | empinador rival |
| Gari varrendo | `noiado` + vassoura | (−32; 6; −24), Pracinha | varre |
| Malandro da praça | `malandro` | (−40; 6; −20) ↔ (−16; 6; −30) | anda |
| Passeante da praça | `tia_marcia` | volta em x −12…−42, z −16…−36 | passeia e olha |
| Rapaz bebendo refrigerante | `menino_5` + lata | (−21; 6; −13,5) | bebe |
| Morador sentado | `menino_3` + banquinho | (−8; 6; −27) | sentado |
| Moça no mirante | `menina_3` | (−3; 13; −90) | parada olhando |

Além deles: os **moradores com vida própria** (`VidaNpc`/`PovoarCidade`: 93 moradores na cidade, 4 a mais na Vila na rodada de
09/10; agenda de sentar, olhar vitrine, entrar em casa, brincar — memória `pipa-verse-npcs-vida.md`), a molecada empinando
na Pracinha, os NPCs da pelada no campinho e os personagens da história que aparecem nas missões: **Bia**, **Bruninho**,
**Os da Vila** (hist_vila_1…4), **Marreco**, **Tico**, **Lekinho**, **Dona Cida**, **Seu Antônio**, **Lucas**
(memórias `pipa-verse-historia-relo.md`, `pipa-verse-marcadores-gta.md`, `diarias.json`). Animais: 6 galinhas e
5 gatos no patamar de 3 m (ver campinho) e cães da cidade (memória `pipa-verse-animais.md`).

## 12. Bicicletas e skates soltos na Vila

| Objeto | Posição | Onde é |
|---|---|---|
| `Bicicletas/BMX_Vermelha_oficina` | (9; 0,1; 56,5) | calçada em frente à Reelo Wear, ao lado do nascimento |
| `Skates/Skate_BMX_Vermelha_oficina` | (9,2; 0,1; 59) | idem |
| `Bicicletas/BMX_Azul_inicio` | (−28; 6; −20) | Pracinha |
| `Skates/Skate_BMX_Azul_inicio` | (−30,4; 6,1; −19,1) | Pracinha |
| `Bicicletas/BMX_Lilas_campinho` | (−35,6; 3; 9,4) | patamar 3 m, lado oeste (o nome é da demo, quando o campinho ficava em x −37) |
| `Skates/Skate_BMX_Lilas_campinho` | (−32,4; 3,1; 9,2) | idem |
| `Bicicletas/BMX_Preta_mirante` | (2; 13; −88) | Mirante |

Mais a **BMX do jogador** (guardada na garagem da G131) e o **skate do jogador** (perto do portão da G131), criados pelo
código (`JogoBike.cs`, `JogoSkate.cs`).

## 13. Pontos e POIs da Vila (`Pontos` e `Pontos/Pois`)

| Ponto | Posição | O que é |
|---|---|---|
| `spawn` | (4; 0,16; 56,5) | nascimento do jogador (giro −180°) |
| `entrada · Entrada` | (4; 0; 66) | rua principal |
| `escadaria · Escadaria` | (4; 1,5; 45) | escadaria principal (1461) |
| `digo · Digo` / `digo` | (8; 3; 31) | encontro com o Digo |
| `beco · Beco` / `beco` | (16,5; 3; 34) | beco entre G107 e G82 |
| `campinho · Campinho` / `campinho` | (37; 3; 8) | centro do campinho |
| `praca · Praça do Vento` / `praca` | (−26; 6; −26) | **Pracinha da Vila** (nome antigo no POI) |
| `windsock` | (−42; 6; −36) | biruta da Pracinha |
| `lajes · Atalho de lajes` | (−62; 6; 0) | rota pelas lajes do oeste |
| `mirante · Mirante` / `mirante` | (0; 13; −88) | topo do morro |
| `oficina · Oficina` / `oficina` | (−7; 0; 56,5) | Reelo Mecânica (G129) |
| `loja_pipas · Loja de pipas` / `lojaPipas` | (25; 0; 56,5) | Reelo Pipas |
| `loja_roupas · Loja de roupas` / `lojaRoupas` | (14; 0; 56,5) | Reelo Wear |
| `loja_bikes_vila` | (−56; 0,2; 55,3) | Reelo Bikes |
| `loja_skate_vila` | (72,5; 0,2; 54,5) | Reelo Skate |
| `pista_skate_vila` | (72; 0; −92) | pista de skate |

Pontos da história em `Resources/Historia/pontos.json` (Unity): `porta_jogador` (−34,5; 0,16; 57,4), `calcada` (−31,4; 57,4),
`calcada_digo` (−30,5; 57,4), `quintal_digo` (−22,7; 52,3), `escadaria_muro` (5; 43), `viela_desce` (−8; 12),
`pracinha` (−24; 6,03; −24) e os da Pracinha, do mandado, da oficina, da laje do Digo e do cartaz (citados acima).
Marcadores de missão (`marcadores.json`): D (1.1 e 2.1, calçada do Digo), M (3.1, Pracinha), T (3.2, calçada do Digo),
B (3.4, oficina), D (3.5, laje do Digo), D (3.6, Reelo Wear), D (3.7, Pracinha), C azul (Dona Cida, frente da G132).
A barbearia não tem POI próprio na cena; no `reelo_city.json` antigo ela é "Barbearia da Quebrada" em (38,7; 56,5).

## 14. Ficha de cada casa original (G1–G133)

**De onde vêm os dados de cada ficha:**
- **Posição** = centro das portas e janelas da casa medidas em `tools/aberturas.json` (Blender: x = x do Unity, y = z do
  Unity); "fachada de x … a …" = de onde a onde vão essas aberturas.
- **Nível da porta** = altura das peças `Casa_G##_Porta_##` na cena (0, 3, 6, 9 ou 13 m).
- **Pavimentos e altura da laje** = pela escada de agarrar da casa (`tools/escadas_mao_plano.json`: altura do topo − altura
  do pé, ÷ 2,85 m por andar) ou, sem escada, pela janela mais alta. É uma estimativa.
- **Cores** = peças da cena: `Paredes_<cor>` = **reboco pintado** (material `tri_reboco_<cor>`); `Liso_<cor>` = partes
  lisas pintadas (faixas, platibandas, beirais, portas de enrolar); `Madeira_<cor>` = madeira pintada; `Metal_<cor>` =
  metal pintado (grades, portões; "grafite" = 2a2d31). `Tijolo` = tijolo aparente; `Telhado` = telha;
  `Laje` = laje de concreto; `Pedras` = embasamento de pedra; `PortaSacada` = porta de sacada; `Pichacao` = pichação.
- **Guarnições** = `Vila_Guarnicoes` (molduras de madeira das portas e janelas de hoje); **caixa d'água** = posição da
  peça `CaixaDagua`; **frente de pedra** = `Vila_FrentesPedra/FrentePedra_G##`.
- O que **não** há nas fontes para as casas comuns: nome de morador, interior (as casas não têm interior jogável; os
  NPCs com agenda "entram em casa e somem" pelas portas de térreo).

**Resumo das 114 casas com peças na cena:** 30 casas térreas/1 pavimento, 46 sobrados de 2 pavimentos, 34 de 3 e 3 de 4
(G4, G5 e G34, que vencem dois patamares). A G48 é só um bloco de paredes. Cores de reboco mais comuns: amarelo-claro (22 casas), branco-gelo
(15), azul-celeste, rosa-salmão e azul-royal (13 cada), verde-água (11), amarelo-mostarda, laranja-coral e verde-turquesa
(10), verde-limão, pêssego, amarelo-ouro e vermelho-alaranjado (9). 38 casas têm tijolo aparente, 35 têm parte em telha,
19 têm porta de sacada, todas têm caixa d'água azul. Pichação de parede nas G4 e G82.
Números que **não existem** como casa hoje: G11, 17, 19, 22, 23, 24, 42, 46, 51, 52, 56, 60, 73, 86, 93, 98, 99, 127 e 128.

#### Fileira da rua principal (nível 0, fachadas em z ≈ 54–55) — ver também a seção de lojas e casas especiais — 11 casas

- **G133** — `Casa_G133_*` — centro das aberturas (−75, 54), aberturas de x −79 a −71. Porta de entrada no nível da rua (y 0); térreo comercial/residencial na beira da rua, laje a 3,0 m. Reboco pintado: azul-celeste (2fa7f4), rosa-salmão (f48989). Acabamentos: partes lisas creme; metal grafite. Tem laje de concreto no alto, embasamento/rodapé de pedra. 2 porta(s) e 2 janela(s) com guarnição de madeira. Caixa d’água azul em (−73, 50) a 2,8 m. Escada de agarrar 4088 em (−70, 53), 11 degraus até a laje. Frente de pedra (mureta baixa de pedra com capa de granito, 2 floreira(s)).
- **G126** — ver “Casas especiais e lojas” abaixo (centro (−60, 54)).
- **G132** — ver “Casas especiais e lojas” abaixo (centro (−47, 55)).
- **G131** — ver “Casas especiais e lojas” abaixo (centro (−36, 55)).
- **G125** — ver “Casas especiais e lojas” abaixo (centro (−24, 55)).
- **G129** — ver “Casas especiais e lojas” abaixo (centro (−9, 55)).
- **G122** — ver “Casas especiais e lojas” abaixo (centro (13, 55)).
- **G121** — ver “Casas especiais e lojas” abaixo (centro (24, 55)).
- **G124** — ver “Casas especiais e lojas” abaixo (centro (46, 55)).
- **G130** — `Casa_G130_*` — centro das aberturas (60, 55), aberturas de x 57 a 64. Porta de entrada no nível da rua (y 0); térreo comercial/residencial na beira da rua, laje a 3,0 m. Reboco pintado: verde-água (43d4c4), amarelo-claro (fada75). Acabamentos: partes lisas cinza-médio, cinza-claro, creme; metal grafite. Tem laje de concreto no alto, embasamento/rodapé de pedra. 2 porta(s) e 2 janela(s) com guarnição de madeira. Caixa d’água azul em (63, 49) a 3,0 m. Escada de agarrar 4087 em (55, 52), 11 degraus até a laje. Frente de pedra (mureta baixa de pedra com capa de granito, 2 floreira(s)).
- **G123** — ver “Casas especiais e lojas” abaixo (centro (73, 54)).

#### Patamar 3 m — fileira de z ≈ 41 (logo atrás das lojas; portas viradas para o norte, para a rua de cima do patamar) — 13 casas

- **G106** — `Casa_G106_*` — centro das aberturas (−74, 41), aberturas de x −75 a −73. Porta de entrada no patamar de 3 m; sobrado de 2 pavimentos, laje a 8,8 m. Reboco pintado: amarelo-claro (fada75). Acabamentos: partes lisas quase preto. Tem laje de concreto no alto, embasamento/rodapé de pedra. 1 porta(s) e 3 janela(s) com guarnição de madeira. Caixa d’água azul em (−75, 38) a 8,8 m. Escada fixa ao lado: concreto 2001 (sobe de 3 a 8,8 m). Frente de pedra (mureta baixa de pedra com capa de granito, 1 floreira(s)).
- **G117** — `Casa_G117_*` — centro das aberturas (−67, 41), aberturas de x −68 a −66. Porta de entrada no patamar de 3 m; casa térrea, laje a 5,9 m. Sem peça de reboco pintado (parede no tom da pedra/tijolo). Acabamentos: partes lisas cinza-claro, creme; metal grafite. Tem trechos de tijolo aparente, parte coberta por telhado de telha, embasamento/rodapé de pedra. 1 porta(s) e 1 janela(s) com guarnição de madeira. Caixa d’água azul em (−68, 39) a 5,9 m. Escada fixa ao lado: concreto 2001 (sobe de 3 a 8,8 m). Frente de pedra (mureta baixa de pedra com capa de granito, 1 floreira(s)).
- **G81** — `Casa_G81_*` — centro das aberturas (−58, 41), aberturas de x −62 a −54. Porta de entrada no patamar de 3 m; sobrado/prediozinho de 3 pavimentos, laje a 11,6 m. Reboco pintado: azul-celeste (2fa7f4), branco-gelo (e3ddd2). Acabamentos: partes lisas preto, quase preto, cinza-médio, creme; madeira pintada verde-escuro; metal grafite. Tem laje de concreto no alto, embasamento/rodapé de pedra, peça de detalhe na fachada. 1 porta(s) e 9 janela(s) com guarnição de madeira. Caixa d’água azul em (−57, 36) a 11,6 m. Escada de agarrar 4054 em (−52, 41), 33 degraus até a laje. Frente de pedra (mureta baixa de pedra com capa de granito, 3 floreira(s)).
- **G80** — `Casa_G80_*` — centro das aberturas (−43, 42), aberturas de x −48 a −38. Porta de entrada no patamar de 3 m; sobrado/prediozinho de 3 pavimentos, laje a 11,6 m. Reboco pintado: amarelo-mostarda (fcb554). Acabamentos: partes lisas quase preto, creme; metal grafite. Tem trechos de tijolo aparente, laje de concreto no alto, embasamento/rodapé de pedra. 3 porta(s) e 7 janela(s) com guarnição de madeira. Caixa d’água azul em (−38, 36) a 11,6 m. Escada de agarrar 4053 em (−37, 35), 33 degraus até a laje. Frente de pedra (mureta baixa de pedra com capa de granito, 2 floreira(s)).
- **G79** — `Casa_G79_*` — centro das aberturas (−29, 42), aberturas de x −34 a −21. Porta de entrada no patamar de 3 m; sobrado/prediozinho de 3 pavimentos, laje a 11,6 m. Reboco pintado: verde-turquesa (27caaf), verde-limão (96d94a), amarelo-mostarda (fcb554). Acabamentos: partes lisas quase preto, creme; metal grafite, azul. Tem laje de concreto no alto, embasamento/rodapé de pedra. 3 porta(s) e 8 janela(s) com guarnição de madeira. Caixa d’água azul em (−29, 38) a 11,6 m. Escada fixa ao lado: ferro em zigue-zague 3001 (3→11,6 m). Frente de pedra (mureta baixa de pedra com capa de granito, 3 floreira(s)).
- **G116** — `Casa_G116_*` — centro das aberturas (−14, 42), aberturas de x −15 a −14. Porta de entrada no patamar de 3 m; casa térrea, laje a 6,0 m. Reboco pintado: vermelho-alaranjado (f14727). Acabamentos: partes lisas creme; metal grafite. Tem laje de concreto no alto, embasamento/rodapé de pedra. 1 porta(s) e 1 janela(s) com guarnição de madeira. Caixa d’água azul em (−14, 36) a 6,0 m. Escada de agarrar 4077 em (−12, 41), 11 degraus até a laje. Frente de pedra (mureta baixa de pedra com capa de granito, 1 floreira(s)).
- **G107** — `Casa_G107_*` — centro das aberturas (12, 36), aberturas de x 9 a 15. Porta de entrada no patamar de 3 m; sobrado de 2 pavimentos, laje a 8,8 m. Reboco pintado: verde-água (43d4c4). Acabamentos: partes lisas quase preto, marrom; madeira pintada creme. Tem laje de concreto no alto, embasamento/rodapé de pedra. 1 porta(s) e 11 janela(s) com guarnição de madeira. Caixa d’água azul em (12, 28) a 8,8 m. Escada de agarrar 4069 em (15, 41), 22 degraus até a laje. Frente de pedra (mureta baixa de pedra com capa de granito).
- **G82** — `Casa_G82_*` — centro das aberturas (20, 38), aberturas de x 18 a 23. Porta de entrada no patamar de 3 m; sobrado/prediozinho de 3 pavimentos, laje a 11,6 m. Reboco pintado: vermelho-alaranjado (f14727). Acabamentos: partes lisas quase preto, cinza-médio, cinza-claro, creme; madeira pintada verde-escuro; metal grafite. Tem laje de concreto no alto, pichação na parede, embasamento/rodapé de pedra. 1 porta(s) e 11 janela(s) com guarnição de madeira. Caixa d’água azul em (20, 28) a 11,6 m. Escada de agarrar 4055 em (26, 41), 33 degraus até a laje. Frente de pedra (mureta baixa de pedra com capa de granito, 1 floreira(s)).
- **G78** — `Casa_G78_*` — centro das aberturas (35, 41), aberturas de x 33 a 37. Porta de entrada no patamar de 3 m; sobrado/prediozinho de 3 pavimentos, laje a 11,6 m. Sem peça de reboco pintado (parede no tom da pedra/tijolo). Acabamentos: partes lisas quase preto, creme; metal grafite. Tem trechos de tijolo aparente, laje de concreto no alto, embasamento/rodapé de pedra. 1 porta(s) e 5 janela(s) com guarnição de madeira. Caixa d’água azul em (34, 38) a 11,4 m. Escada de agarrar 4052 em (31, 37), 33 degraus até a laje. Frente de pedra (mureta baixa de pedra com capa de granito, 1 floreira(s)).
- **G105** — `Casa_G105_*` — centro das aberturas (44, 42), aberturas de x 40 a 48. Porta de entrada no patamar de 3 m; sobrado de 2 pavimentos, laje a 8,8 m. Reboco pintado: rosa-salmão (f48989), amarelo-claro (fada75). Acabamentos: partes lisas quase preto, cinza-médio, cinza-claro, creme; metal grafite. Tem laje de concreto no alto, embasamento/rodapé de pedra. 2 porta(s) e 3 janela(s) com guarnição de madeira. Caixa d’água azul em (47, 37) a 8,8 m. Escada de agarrar 4068 em (49, 36), 22 degraus até a laje. Frente de pedra (mureta baixa de pedra com capa de granito, 1 floreira(s)).
- **G77** — `Casa_G77_*` — centro das aberturas (52, 41), aberturas de x 51 a 54. Porta de entrada no patamar de 3 m; sobrado/prediozinho de 3 pavimentos, laje a 11,6 m. Sem peça de reboco pintado (parede no tom da pedra/tijolo). Acabamentos: partes lisas quase preto; metal grafite. Tem trechos de tijolo aparente, laje de concreto no alto, porta de sacada no andar de cima, embasamento/rodapé de pedra. 1 porta(s) e 5 janela(s) com guarnição de madeira. Caixa d’água azul em (52, 38) a 11,6 m. Escada de agarrar 4051 em (55, 36), 33 degraus até a laje. Frente de pedra (mureta baixa de pedra com capa de granito, 2 floreira(s)).
- **G104** — `Casa_G104_*` — centro das aberturas (65, 42), aberturas de x 57 a 70. Porta de entrada no patamar de 3 m; sobrado de 2 pavimentos, laje a 8,7 m. Reboco pintado: amarelo-mostarda (fcb554), amarelo-ouro (fec350). Acabamentos: partes lisas quase preto, creme; metal grafite. Tem trechos de tijolo aparente, laje de concreto no alto, parte coberta por telhado de telha, porta de sacada no andar de cima, embasamento/rodapé de pedra. 3 porta(s) e 4 janela(s) com guarnição de madeira. Caixa d’água azul em (69, 38) a 8,7 m. Frente de pedra (mureta baixa de pedra com capa de granito, 3 floreira(s)).
- **G76** — `Casa_G76_*` — centro das aberturas (75, 41), aberturas de x 74 a 77. Porta de entrada no patamar de 3 m; sobrado/prediozinho de 3 pavimentos, laje a 11,5 m. Reboco pintado: amarelo-claro (fada75). Acabamentos: partes lisas cinza-médio, cinza-claro, creme; metal grafite. Tem parte coberta por telhado de telha, embasamento/rodapé de pedra. 1 porta(s) e 5 janela(s) com guarnição de madeira. Caixa d’água azul em (74, 39) a 11,5 m. Frente de pedra (mureta baixa de pedra com capa de granito, 1 floreira(s)).

#### Patamar 3 m — fileira de z ≈ 29 — 9 casas

- **G120** — `Casa_G120_*` — centro das aberturas (−73, 29), aberturas de x −74 a −72. Porta de entrada no patamar de 3 m; casa térrea, laje a 6,0 m. Reboco pintado: branco-gelo (e3ddd2). Tem laje de concreto no alto, embasamento/rodapé de pedra. 1 porta(s) e 1 janela(s) com guarnição de madeira. Caixa d’água azul em (−71, 23) a 6,0 m. Escada de agarrar 4079 em (−69, 29), 11 degraus até a laje. Frente de pedra (mureta baixa de pedra com capa de granito, 1 floreira(s)).
- **G91** — `Casa_G91_*` — centro das aberturas (−50, 30), aberturas de x −50 a −48. Porta de entrada no patamar de 3 m; sobrado/prediozinho de 3 pavimentos, laje a 11,6 m. Reboco pintado: rosa-salmão (f48989). Acabamentos: partes lisas creme; metal grafite. Tem laje de concreto no alto, embasamento/rodapé de pedra. 1 porta(s) e 3 janela(s) com guarnição de madeira. Caixa d’água azul em (−50, 23) a 11,6 m. Escada de agarrar 4061 em (−47, 29), 33 degraus até a laje. Frente de pedra (mureta baixa de pedra com capa de granito, 1 floreira(s)).
- **G90** — `Casa_G90_*` — centro das aberturas (−42, 30), aberturas de x −43 a −40. Porta de entrada no patamar de 3 m; sobrado/prediozinho de 3 pavimentos, laje a 11,5 m. Sem peça de reboco pintado (parede no tom da pedra/tijolo). Acabamentos: partes lisas cinza-médio. Tem trechos de tijolo aparente, parte coberta por telhado de telha, embasamento/rodapé de pedra. 1 porta(s) e 5 janela(s) com guarnição de madeira. Caixa d’água azul em (−43, 26) a 11,5 m. Frente de pedra (mureta baixa de pedra com capa de granito, 1 floreira(s)).
- **G89** — `Casa_G89_*` — centro das aberturas (−31, 30), aberturas de x −36 a −28. Porta de entrada no patamar de 3 m; sobrado/prediozinho de 3 pavimentos, laje a 11,6 m. Reboco pintado: amarelo-ouro (fec350). Acabamentos: partes lisas creme; madeira pintada creme; metal grafite. Tem trechos de tijolo aparente, laje de concreto no alto, parte coberta por telhado de telha, embasamento/rodapé de pedra. 2 porta(s) e 7 janela(s) com guarnição de madeira. Caixa d’água azul em (−31, 26) a 11,6 m. Escada de agarrar 4060 em (−27, 30), 33 degraus até a laje. Escada fixa ao lado: ferro em zigue-zague 3001 (3→11,6 m). Frente de pedra (mureta baixa de pedra com capa de granito, 2 floreira(s)).
- **G118** — `Casa_G118_*` — centro das aberturas (−23, 29), aberturas de x −24 a −22. Porta de entrada no patamar de 3 m; casa térrea, laje a 6,0 m. Reboco pintado: amarelo-claro (fada75). Acabamentos: partes lisas cinza-médio, cinza-claro, creme; madeira pintada creme; metal grafite. Tem laje de concreto no alto, embasamento/rodapé de pedra. 1 porta(s) e 1 janela(s) com guarnição de madeira. Caixa d’água azul em (−24, 26) a 6,0 m. Escada fixa ao lado: concreto 2003 (sobe de 3 a 6,0 m); ferro em zigue-zague 3001 (3→11,6 m). Frente de pedra (mureta baixa de pedra com capa de granito, 1 floreira(s)).
- **G88** — `Casa_G88_*` — centro das aberturas (−17, 29), aberturas de x −18 a −16. Porta de entrada no patamar de 3 m; sobrado/prediozinho de 3 pavimentos, laje a 11,6 m. Reboco pintado: laranja-coral (fc7446). Acabamentos: partes lisas cinza-médio, cinza-claro, creme; metal grafite. Tem laje de concreto no alto, embasamento/rodapé de pedra. 1 porta(s) e 5 janela(s) com guarnição de madeira. Caixa d’água azul em (−17, 24) a 11,6 m. Escada de agarrar 4059 em (−14, 28), 33 degraus até a laje. Escada fixa ao lado: concreto 2003 (sobe de 3 a 6,0 m). Frente de pedra (mureta baixa de pedra com capa de granito, 1 floreira(s)).
- **G84** — `Casa_G84_*` — centro das aberturas (63, 29). Porta de entrada no patamar de 3 m; sobrado/prediozinho de 3 pavimentos, laje a 11,5 m. Reboco pintado: laranja-coral (fc7446). Acabamentos: partes lisas cinza-médio, cinza-claro, creme; metal grafite. Tem parte coberta por telhado de telha, embasamento/rodapé de pedra. 1 porta(s) e 2 janela(s) com guarnição de madeira. Caixa d’água azul em (62, 26) a 11,5 m. Frente de pedra (mureta baixa de pedra com capa de granito).
- **G83** — `Casa_G83_*` — centro das aberturas (69, 30). Porta de entrada no patamar de 3 m; sobrado/prediozinho de 3 pavimentos, laje a 11,6 m. Sem peça de reboco pintado (parede no tom da pedra/tijolo). Acabamentos: madeira pintada verde-escuro. Tem trechos de tijolo aparente, parte coberta por telhado de telha, embasamento/rodapé de pedra. 1 porta(s) e 2 janela(s) com guarnição de madeira. Caixa d’água azul em (70, 27) a 11,6 m. Frente de pedra (mureta baixa de pedra com capa de granito).
- **G108** — `Casa_G108_*` — centro das aberturas (75, 30), aberturas de x 74 a 76. Porta de entrada no patamar de 3 m; sobrado de 2 pavimentos, laje a 8,8 m. Sem peça de reboco pintado (parede no tom da pedra/tijolo). Acabamentos: partes lisas creme; madeira pintada creme; metal grafite. Tem trechos de tijolo aparente, laje de concreto no alto, embasamento/rodapé de pedra. 1 porta(s) e 3 janela(s) com guarnição de madeira. Caixa d’água azul em (74, 24) a 8,8 m. Escada de agarrar 4070 em (78, 29), 22 degraus até a laje. Frente de pedra (mureta baixa de pedra com capa de granito, 1 floreira(s)).

#### Patamar 3 m — fileira de z ≈ 17 — 6 casas

- **G115** — `Casa_G115_*` — centro das aberturas (−74, 17), aberturas de x −78 a −71. Porta de entrada no patamar de 3 m; sobrado de 2 pavimentos, laje a 8,8 m. Reboco pintado: branco-gelo (e3ddd2). Acabamentos: partes lisas creme; metal grafite. Tem trechos de tijolo aparente, laje de concreto no alto, embasamento/rodapé de pedra. 2 porta(s) e 5 janela(s) com guarnição de madeira. Caixa d’água azul em (−72, 11) a 8,8 m. Escada de agarrar 4076 em (−69, 16), 22 degraus até a laje. Frente de pedra (mureta baixa de pedra com capa de granito, 2 floreira(s)).
- **G114** — `Casa_G114_*` — centro das aberturas (−50, 18), aberturas de x −51 a −49. Porta de entrada no patamar de 3 m; sobrado de 2 pavimentos, laje a 8,8 m. Reboco pintado: laranja-coral (fc7446). Acabamentos: partes lisas cinza-claro, creme; madeira pintada creme; metal grafite, cinza-gelo. Tem laje de concreto no alto, embasamento/rodapé de pedra. 1 porta(s) e 3 janela(s) com guarnição de madeira. Caixa d’água azul em (−50, 12) a 8,8 m. Escada de agarrar 4075 em (−53, 12), 22 degraus até a laje. Escada fixa ao lado: concreto 2018 (sobe de 3 a 5,0 m). Frente de pedra (mureta baixa de pedra com capa de granito, 1 floreira(s)).
- **G119** — `Casa_G119_*` — centro das aberturas (−44, 17). Porta de entrada no patamar de 3 m; casa térrea, laje a 6,0 m. Reboco pintado: amarelo-claro (fada75). Acabamentos: partes lisas cinza-médio, cinza-claro, creme; metal grafite. Tem laje de concreto no alto, embasamento/rodapé de pedra. 1 porta(s) e 0 janela(s) com guarnição de madeira. Caixa d’água azul em (−44, 12) a 6,0 m. Escada de agarrar 4078 em (−42, 16), 11 degraus até a laje. Frente de pedra (mureta baixa de pedra com capa de granito).
- **G113** — `Casa_G113_*` — centro das aberturas (−34, 18), aberturas de x −38 a −30. Porta de entrada no patamar de 3 m; sobrado de 2 pavimentos, laje a 8,8 m. Reboco pintado: azul-royal (1f74e9), branco-gelo (e3ddd2). Acabamentos: partes lisas cinza-médio, cinza-claro; madeira pintada verde-escuro. Tem laje de concreto no alto, embasamento/rodapé de pedra. 2 porta(s) e 3 janela(s) com guarnição de madeira. Caixa d’água azul em (−38, 13) a 8,8 m. Escada de agarrar 4074 em (−40, 12), 22 degraus até a laje. Frente de pedra (mureta baixa de pedra com capa de granito, 2 floreira(s)).
- **G112** — `Casa_G112_*` — centro das aberturas (−23, 18), aberturas de x −27 a −17. Porta de entrada no patamar de 3 m; sobrado de 2 pavimentos, laje a 8,8 m. Reboco pintado: verde-água (43d4c4). Acabamentos: partes lisas cinza-médio, cinza-claro, creme; metal grafite. Tem trechos de tijolo aparente, laje de concreto no alto, parte coberta por telhado de telha, embasamento/rodapé de pedra. 2 porta(s) e 4 janela(s) com guarnição de madeira. Caixa d’água azul em (−24, 14) a 8,8 m. Escada de agarrar 4073 em (−23, 12), 22 degraus até a laje. Escada fixa ao lado: concreto 2003 (sobe de 3 a 6,0 m). Frente de pedra (mureta baixa de pedra com capa de granito, 2 floreira(s)).
- **G109** — `Casa_G109_*` — centro das aberturas (70, 18), aberturas de x 62 a 77. Porta de entrada no patamar de 3 m; sobrado de 2 pavimentos, laje a 8,8 m. Reboco pintado: rosa-salmão (f48989), pêssego (f9ac7c). Acabamentos: partes lisas cinza-médio, cinza-claro, creme; madeira pintada creme; metal grafite. Tem trechos de tijolo aparente, laje de concreto no alto, porta de sacada no andar de cima, embasamento/rodapé de pedra. 3 porta(s) e 7 janela(s) com guarnição de madeira. Caixa d’água azul em (74, 12) a 8,8 m. Escada fixa ao lado: concreto 2002 (sobe de 3 a 8,8 m). Frente de pedra (mureta baixa de pedra com capa de granito, 3 floreira(s)).

#### Patamar 3 m — ponta leste (x 60–80, z −5 a 6) e G34 no oeste — 5 casas

- **G34** — `Casa_G34_*` — centro das aberturas (−74, 6), aberturas de x −76 a −70. Porta de entrada no patamar de 3 m; sobrado/prediozinho de 4 pavimentos, laje a 14,6 m. Reboco pintado: azul-royal (1f74e9), rosa-salmão (f48989). Acabamentos: partes lisas quase preto, cinza-médio, cinza-claro, creme; metal grafite. Tem trechos de tijolo aparente, laje de concreto no alto, parte coberta por telhado de telha, embasamento/rodapé de pedra. 3 porta(s) e 4 janela(s) com guarnição de madeira. Caixa d’água azul em (−75, 0) a 14,4 m. Escada de agarrar 4026 em (−78, −1), 33 degraus até a laje. Frente de pedra (mureta baixa de pedra com capa de granito, 1 floreira(s)).
- **G87** — `Casa_G87_*` — centro das aberturas (61, 5), aberturas de x 58 a 66. Porta de entrada no patamar de 3 m; sobrado/prediozinho de 3 pavimentos, laje a 11,6 m. Sem peça de reboco pintado (parede no tom da pedra/tijolo). Acabamentos: partes lisas creme; metal grafite. Tem trechos de tijolo aparente, laje de concreto no alto, porta de sacada no andar de cima, embasamento/rodapé de pedra. 2 porta(s) e 5 janela(s) com guarnição de madeira. Caixa d’água azul em (60, −1) a 11,6 m. Escada de agarrar 4058 em (56, −1), 33 degraus até a laje. Frente de pedra (mureta baixa de pedra com capa de granito, 2 floreira(s)).
- **G111** — `Casa_G111_*` — centro das aberturas (68, −5). Porta de entrada no patamar de 3 m; sobrado de 2 pavimentos, laje a 8,8 m. Reboco pintado: verde-água (43d4c4). Acabamentos: partes lisas creme; metal grafite. Tem laje de concreto no alto, embasamento/rodapé de pedra. 1 porta(s) e 1 janela(s) com guarnição de madeira. Caixa d’água azul em (69, −10) a 8,8 m. Escada de agarrar 4072 em (70, −5), 22 degraus até a laje. Frente de pedra (mureta baixa de pedra com capa de granito).
- **G85** — `Casa_G85_*` — centro das aberturas (74, 6), aberturas de x 71 a 78. Porta de entrada no patamar de 3 m; sobrado/prediozinho de 3 pavimentos, laje a 11,6 m. Reboco pintado: vermelho-alaranjado (f14727), amarelo-ouro (fec350). Acabamentos: partes lisas cinza-médio, cinza-claro, creme; metal grafite. Tem laje de concreto no alto, embasamento/rodapé de pedra. 2 porta(s) e 5 janela(s) com guarnição de madeira. Caixa d’água azul em (77, 1) a 11,6 m. Escada de agarrar 4056 em (80, 4), 33 degraus até a laje. Escada fixa ao lado: concreto 2002 (sobe de 3 a 8,8 m). Frente de pedra (mureta baixa de pedra com capa de granito, 1 floreira(s)).
- **G110** — `Casa_G110_*` — centro das aberturas (75, −4), aberturas de x 74 a 76. Porta de entrada no patamar de 3 m; sobrado de 2 pavimentos, laje a 8,8 m. Reboco pintado: verde-água (43d4c4). Acabamentos: partes lisas creme; metal grafite. Tem laje de concreto no alto, embasamento/rodapé de pedra. 1 porta(s) e 3 janela(s) com guarnição de madeira. Caixa d’água azul em (74, −9) a 8,8 m. Escada de agarrar 4071 em (78, −5), 22 degraus até a laje. Frente de pedra (mureta baixa de pedra com capa de granito, 1 floreira(s)).

#### Patamar 6 m — fileira de z ≈ 5–6 (de frente para a beira do patamar de 3 m) — 6 casas

- **G38** — `Casa_G38_*` — centro das aberturas (−44, 6), aberturas de x −52 a −39. Porta de entrada no patamar de 6 m; sobrado/prediozinho de 3 pavimentos, laje a 14,5 m. Reboco pintado: azul-celeste (2fa7f4), amarelo-claro (fada75). Acabamentos: partes lisas quase preto; metal grafite. Tem trechos de tijolo aparente, laje de concreto no alto, parte coberta por telhado de telha, porta de sacada no andar de cima, embasamento/rodapé de pedra. 3 porta(s) e 5 janela(s) com guarnição de madeira. Caixa d’água azul em (−46, 2) a 14,5 m. Frente de pedra (mureta baixa de pedra com capa de granito, 2 floreira(s)).
- **G92** — `Casa_G92_*` — centro das aberturas (−33, 5), aberturas de x −34 a −32. Porta de entrada no patamar de 6 m; casa térrea, laje a 9,0 m. Sem peça de reboco pintado (parede no tom da pedra/tijolo). Acabamentos: partes lisas creme; metal grafite. Tem trechos de tijolo aparente, laje de concreto no alto, embasamento/rodapé de pedra. 1 porta(s) e 1 janela(s) com guarnição de madeira. Caixa d’água azul em (−34, 2) a 9,0 m. Escada fixa ao lado: concreto 2004 (sobe de 6 a 9,0 m). Frente de pedra (mureta baixa de pedra com capa de granito, 1 floreira(s)).
- **G37** — `Casa_G37_*` — centro das aberturas (−27, 6), aberturas de x −29 a −26. Porta de entrada no patamar de 6 m; sobrado/prediozinho de 3 pavimentos, laje a 14,6 m. Sem peça de reboco pintado (parede no tom da pedra/tijolo). Acabamentos: partes lisas quase preto. Tem trechos de tijolo aparente, laje de concreto no alto, embasamento/rodapé de pedra. 1 porta(s) e 5 janela(s) com guarnição de madeira. Caixa d’água azul em (−27, 2) a 14,4 m. Escada de agarrar 4028 em (−24, 5), 33 degraus até a laje. Escada fixa ao lado: concreto 2004 (sobe de 6 a 9,0 m). Frente de pedra (mureta baixa de pedra com capa de granito, 1 floreira(s)).
- **G36** — `Casa_G36_*` — centro das aberturas (−18, 6), aberturas de x −21 a −14. Porta de entrada no patamar de 6 m; sobrado/prediozinho de 3 pavimentos, laje a 14,6 m. Reboco pintado: amarelo-claro (fada75). Acabamentos: partes lisas quase preto, creme; metal grafite. Tem trechos de tijolo aparente, laje de concreto no alto, parte coberta por telhado de telha, embasamento/rodapé de pedra. 2 porta(s) e 6 janela(s) com guarnição de madeira. Caixa d’água azul em (−15, 2) a 14,6 m. Escada de agarrar 4027 em (−13, 5), 33 degraus até a laje. Frente de pedra (mureta baixa de pedra com capa de granito, 2 floreira(s)).
- **G35** — `Casa_G35_*` — centro das aberturas (0, 6), aberturas de x −1 a 2. Porta de entrada no patamar de 6 m; sobrado/prediozinho de 3 pavimentos, laje a 14,6 m. Reboco pintado: amarelo-mostarda (fcb554). Acabamentos: partes lisas quase preto, cinza-médio, cinza-claro, creme; metal grafite. Tem parte coberta por telhado de telha, embasamento/rodapé de pedra. 1 porta(s) e 5 janela(s) com guarnição de madeira. Caixa d’água azul em (−1, 3) a 14,6 m. Frente de pedra (mureta baixa de pedra com capa de granito, 1 floreira(s)).
- **G63** — `Casa_G63_*` — centro das aberturas (7, 6), aberturas de x 6 a 8. Porta de entrada no patamar de 6 m; sobrado de 2 pavimentos, laje a 11,8 m. Reboco pintado: amarelo-mostarda (fcb554). Tem laje de concreto no alto, embasamento/rodapé de pedra. 1 porta(s) e 3 janela(s) com guarnição de madeira. Caixa d’água azul em (6, 1) a 11,8 m. Escada de agarrar 4041 em (10, 5), 22 degraus até a laje. Frente de pedra (mureta baixa de pedra com capa de granito, 1 floreira(s)).

#### Patamar 6 m — fileira de z ≈ −5 (viela de trás da Pracinha) — 4 casas

- **G41** — `Casa_G41_*` — centro das aberturas (−74, −6), aberturas de x −79 a −70. Porta de entrada no patamar de 6 m; sobrado/prediozinho de 3 pavimentos, laje a 14,6 m. Reboco pintado: azul-royal (1f74e9), branco-gelo (e3ddd2). Acabamentos: partes lisas creme; metal grafite. Tem laje de concreto no alto, parte coberta por telhado de telha, porta de sacada no andar de cima, embasamento/rodapé de pedra. 2 porta(s) e 9 janela(s) com guarnição de madeira. Caixa d’água azul em (−71, −12) a 14,6 m. Escada de agarrar 4031 em (−68, −8), 33 degraus até a laje. Frente de pedra (mureta baixa de pedra com capa de granito, 3 floreira(s)).
- **G68** — `Casa_G68_*` — centro das aberturas (−37, −4), aberturas de x −46 a −31. Porta de entrada no patamar de 6 m; sobrado de 2 pavimentos, laje a 11,8 m. Reboco pintado: verde-água (43d4c4), verde-limão (96d94a). Acabamentos: partes lisas cinza-médio, cinza-claro, creme; metal grafite. Tem trechos de tijolo aparente, laje de concreto no alto, parte coberta por telhado de telha, embasamento/rodapé de pedra. 3 porta(s) e 5 janela(s) com guarnição de madeira. Caixa d’água azul em (−33, −7) a 11,8 m. Escada fixa ao lado: concreto 2004 (sobe de 6 a 9,0 m). Frente de pedra (mureta baixa de pedra com capa de granito, 3 floreira(s)).
- **G67** — `Casa_G67_*` — centro das aberturas (−25, −5), aberturas de x −27 a −23. Porta de entrada no patamar de 6 m; sobrado de 2 pavimentos, laje a 11,8 m. Reboco pintado: branco-gelo (e3ddd2). Acabamentos: partes lisas cinza-médio, cinza-claro, creme; metal grafite. Tem parte coberta por telhado de telha, embasamento/rodapé de pedra. 1 porta(s) e 4 janela(s) com guarnição de madeira. Caixa d’água azul em (−25, −7) a 11,8 m. Escada fixa ao lado: concreto 2004 (sobe de 6 a 9,0 m). Frente de pedra (mureta baixa de pedra com capa de granito, 2 floreira(s)).
- **G66** — `Casa_G66_*` — centro das aberturas (−16, −5), aberturas de x −18 a −14. Porta de entrada no patamar de 6 m; sobrado de 2 pavimentos, laje a 11,8 m. Sem peça de reboco pintado (parede no tom da pedra/tijolo). Acabamentos: partes lisas cinza-claro; metal cinza-gelo. Tem trechos de tijolo aparente, laje de concreto no alto, embasamento/rodapé de pedra. 1 porta(s) e 4 janela(s) com guarnição de madeira. Caixa d’água azul em (−16, −9) a 11,6 m. Escada de agarrar 4044 em (−13, −5), 22 degraus até a laje. Frente de pedra (mureta baixa de pedra com capa de granito, 2 floreira(s)).

#### Patamar 6 m — fileira de z ≈ −12 a −15 — 4 casas

- **G39** — `Casa_G39_*` — centro das aberturas (4, −12), aberturas de x 1 a 8. Porta de entrada no patamar de 6 m; sobrado/prediozinho de 3 pavimentos, laje a 14,6 m. Reboco pintado: verde-água (43d4c4), vermelho-alaranjado (f14727). Acabamentos: partes lisas cinza-médio, cinza-claro, creme; madeira pintada verde-bandeira; metal grafite, cinza-gelo. Tem laje de concreto no alto, parte coberta por telhado de telha, porta de sacada no andar de cima, embasamento/rodapé de pedra. 2 porta(s) e 13 janela(s) com guarnição de madeira. Caixa d’água azul em (6, −16) a 14,6 m. Escada de agarrar 4029 em (10, −12), 33 degraus até a laje. Frente de pedra (mureta baixa de pedra com capa de granito, 1 floreira(s)).
- **G72** — `Casa_G72_*` — centro das aberturas (24, −14), aberturas de x 15 a 30. Porta de entrada no patamar de 6 m; sobrado de 2 pavimentos, laje a 11,8 m. Reboco pintado: verde-turquesa (27caaf), branco-gelo (e3ddd2). Acabamentos: partes lisas creme; metal grafite. Tem trechos de tijolo aparente, laje de concreto no alto, porta de sacada no andar de cima, embasamento/rodapé de pedra. 3 porta(s) e 5 janela(s) com guarnição de madeira. Caixa d’água azul em (30, −21) a 11,8 m. Escada de agarrar 4048 em (32, −15), 22 degraus até a laje. Frente de pedra (mureta baixa de pedra com capa de granito, 4 floreira(s)).
- **G71** — `Casa_G71_*` — centro das aberturas (51, −14), aberturas de x 46 a 54. Porta de entrada no patamar de 6 m; sobrado de 2 pavimentos, laje a 11,8 m. Reboco pintado: verde-água (43d4c4), pêssego (f9ac7c). Tem laje de concreto no alto, embasamento/rodapé de pedra. 2 porta(s) e 4 janela(s) com guarnição de madeira. Caixa d’água azul em (53, −20) a 11,6 m. Escada de agarrar 4047 em (56, −15), 22 degraus até a laje. Frente de pedra (mureta baixa de pedra com capa de granito, 1 floreira(s)).
- **G97** — `Casa_G97_*` — centro das aberturas (73, −14), aberturas de x 69 a 78. Porta de entrada no patamar de 6 m; casa térrea, laje a 9,0 m. Reboco pintado: verde-turquesa (27caaf), amarelo-claro (fada75). Acabamentos: partes lisas cinza-médio, cinza-claro, creme; metal grafite. Tem laje de concreto no alto, embasamento/rodapé de pedra. 2 porta(s) e 2 janela(s) com guarnição de madeira. Caixa d’água azul em (76, −20) a 9,0 m. Escada de agarrar 4062 em (79, −15), 11 degraus até a laje. Frente de pedra (mureta baixa de pedra com capa de granito, 1 floreira(s)).

#### Patamar 6 m — fileira de z ≈ −20 a −25 — 9 casas

- **G70** — `Casa_G70_*` — centro das aberturas (−79, −20), aberturas de x −81 a −77. Porta de entrada no patamar de 6 m; sobrado de 2 pavimentos, laje a 11,8 m. Reboco pintado: verde-limão (96d94a). Acabamentos: partes lisas cinza-médio, cinza-claro, creme; metal grafite. Tem laje de concreto no alto, embasamento/rodapé de pedra. 1 porta(s) e 4 janela(s) com guarnição de madeira. Caixa d’água azul em (−80, −26) a 11,8 m. Escada de agarrar 4046 em (−76, −21), 22 degraus até a laje. Frente de pedra (mureta baixa de pedra com capa de granito, 2 floreira(s)).
- **G95** — `Casa_G95_*` — centro das aberturas (−71, −20), aberturas de x −72 a −70. Porta de entrada no patamar de 6 m; casa térrea, laje a 9,0 m. Reboco pintado: verde-turquesa (27caaf). Acabamentos: partes lisas creme; metal grafite. Tem laje de concreto no alto, embasamento/rodapé de pedra. 1 porta(s) e 1 janela(s) com guarnição de madeira. Caixa d’água azul em (−71, −24) a 9,0 m. Escada fixa ao lado: concreto 2006 (sobe de 6 a 9,0 m). Frente de pedra (mureta baixa de pedra com capa de granito, 1 floreira(s)).
- **G40** — `Casa_G40_*` — centro das aberturas (−50, −20), aberturas de x −53 a −48. Porta de entrada no patamar de 6 m; sobrado/prediozinho de 3 pavimentos, laje a 14,6 m. Reboco pintado: verde-turquesa (27caaf). Acabamentos: partes lisas creme; metal grafite. Tem laje de concreto no alto, porta de sacada no andar de cima, embasamento/rodapé de pedra. 1 porta(s) e 11 janela(s) com guarnição de madeira. Caixa d’água azul em (−51, −27) a 14,6 m. Escada de agarrar 4030 em (−48, −27), 33 degraus até a laje. Frente de pedra (mureta baixa de pedra com capa de granito, 1 floreira(s)).
- **G64** — `Casa_G64_*` — centro das aberturas (4, −22), aberturas de x 1 a 8. Porta de entrada no patamar de 6 m; sobrado de 2 pavimentos, laje a 11,8 m. Reboco pintado: rosa-salmão (f48989), amarelo-mostarda (fcb554). Acabamentos: partes lisas cinza-médio, cinza-claro, creme; madeira pintada verde-bandeira, creme; metal grafite, azul. Tem laje de concreto no alto, parte coberta por telhado de telha, porta de sacada no andar de cima, embasamento/rodapé de pedra. 2 porta(s) e 6 janela(s) com guarnição de madeira. Caixa d’água azul em (8, −26) a 11,8 m. Escada de agarrar 4042 em (10, −21), 22 degraus até a laje. Frente de pedra (mureta baixa de pedra com capa de granito, 1 floreira(s)).
- **G101** — `Casa_G101_*` — centro das aberturas (17, −24), aberturas de x 15 a 18. Porta de entrada no patamar de 6 m; casa térrea, laje a 8,8 m. Reboco pintado: amarelo-claro (fada75). Acabamentos: partes lisas cinza-médio, cinza-claro, creme; madeira pintada verde-bandeira; metal grafite. Tem laje de concreto no alto, embasamento/rodapé de pedra. 1 porta(s) e 2 janela(s) com guarnição de madeira. Caixa d’água azul em (17, −28) a 8,8 m. Escada fixa ao lado: concreto 2008 (sobe de 6 a 9,0 m). Frente de pedra (mureta baixa de pedra com capa de granito, 2 floreira(s)).
- **G74** — `Casa_G74_*` — centro das aberturas (23, −24), aberturas de x 22 a 24. Porta de entrada no patamar de 6 m; sobrado de 2 pavimentos, laje a 11,7 m. Reboco pintado: azul-celeste (2fa7f4). Acabamentos: partes lisas cinza-médio, cinza-claro, creme; metal grafite. Tem laje de concreto no alto, parte coberta por telhado de telha, porta de sacada no andar de cima, embasamento/rodapé de pedra. 1 porta(s) e 2 janela(s) com guarnição de madeira. Caixa d’água azul em (21, −28) a 11,7 m. Frente de pedra (mureta baixa de pedra com capa de granito, 1 floreira(s)).
- **G100** — `Casa_G100_*` — centro das aberturas (29, −24). Porta de entrada no patamar de 6 m; casa térrea, laje a 9,0 m. Reboco pintado: azul-celeste (2fa7f4). Acabamentos: partes lisas cinza-médio, cinza-claro, creme; metal grafite. Tem laje de concreto no alto, embasamento/rodapé de pedra. 1 porta(s) e 0 janela(s) com guarnição de madeira. Caixa d’água azul em (29, −30) a 9,0 m. Escada de agarrar 4065 em (31, −25), 11 degraus até a laje. Frente de pedra (mureta baixa de pedra com capa de granito).
- **G45** — `Casa_G45_*` — centro das aberturas (50, −24), aberturas de x 44 a 56. Porta de entrada no patamar de 6 m; sobrado/prediozinho de 3 pavimentos, laje a 14,6 m. Reboco pintado: vermelho-alaranjado (f14727), pêssego (f9ac7c). Acabamentos: partes lisas cinza-médio, creme; metal grafite. Tem trechos de tijolo aparente, laje de concreto no alto, parte coberta por telhado de telha, embasamento/rodapé de pedra. 3 porta(s) e 9 janela(s) com guarnição de madeira. Caixa d’água azul em (52, −29) a 14,6 m. Escada de agarrar 4033 em (57, −31), 33 degraus até a laje. Frente de pedra (mureta baixa de pedra com capa de granito, 2 floreira(s)).
- **G44** — `Casa_G44_*` — centro das aberturas (71, −24), aberturas de x 60 a 78. Porta de entrada no patamar de 6 m; sobrado/prediozinho de 3 pavimentos, laje a 14,6 m. Reboco pintado: verde-limão (96d94a), branco-gelo (e3ddd2), vermelho-alaranjado (f14727), rosa-salmão (f48989). Acabamentos: partes lisas cinza-médio, cinza-claro, creme; metal grafite. Tem laje de concreto no alto, embasamento/rodapé de pedra. 4 porta(s) e 13 janela(s) com guarnição de madeira. Caixa d’água azul em (77, −29) a 14,6 m. Escada de agarrar 4032 em (79, −25), 33 degraus até a laje. Frente de pedra (mureta baixa de pedra com capa de granito, 3 floreira(s)).

#### Patamar 6 m — fileira de z ≈ −32 a −42 (encostada no paredão do patamar de 9 m) — 12 casas

- **G96** — `Casa_G96_*` — centro das aberturas (−78, −33). Porta de entrada no patamar de 6 m; casa térrea, laje a 9,0 m. Reboco pintado: azul-celeste (2fa7f4). Acabamentos: partes lisas creme; metal grafite. Tem laje de concreto no alto, embasamento/rodapé de pedra. 1 porta(s) e 0 janela(s) com guarnição de madeira. Caixa d’água azul em (−78, −34) a 9,0 m. Escada fixa ao lado: concreto 2007 (sobe de 6 a 9,0 m). Frente de pedra (mureta baixa de pedra com capa de granito).
- **G5** — `Casa_G5_*` — centro das aberturas (−75, −45), aberturas de x −80 a −70. Porta de entrada no patamar de 6 m; sobrado/prediozinho de 4 pavimentos, laje a 17,6 m. Reboco pintado: azul-celeste (2fa7f4), rosa-salmão (f48989), pêssego (f9ac7c). Acabamentos: partes lisas quase preto, cinza-médio, cinza-claro, creme; metal grafite. Tem trechos de tijolo aparente, laje de concreto no alto, parte coberta por telhado de telha, porta de sacada no andar de cima, embasamento/rodapé de pedra. 3 porta(s) e 10 janela(s) com guarnição de madeira. Caixa d’água azul em (−79, −50) a 17,6 m. Escada de agarrar 4003 em (−81, −51), 33 degraus até a laje. Escada fixa ao lado: concreto 2007 (sobe de 6 a 9,0 m). Frente de pedra (mureta baixa de pedra com capa de granito, 2 floreira(s)).
- **G43** — `Casa_G43_*` — centro das aberturas (−71, −33), aberturas de x −72 a −69. Porta de entrada no patamar de 6 m; sobrado/prediozinho de 3 pavimentos, laje a 14,5 m. Reboco pintado: verde-água (43d4c4). Acabamentos: partes lisas creme; metal grafite. Tem parte coberta por telhado de telha, embasamento/rodapé de pedra. 1 porta(s) e 5 janela(s) com guarnição de madeira. Caixa d’água azul em (−72, −38) a 14,5 m. Escada fixa ao lado: concreto 2007 (sobe de 6 a 9,0 m). Frente de pedra (mureta baixa de pedra com capa de granito, 1 floreira(s)).
- **G65** — `Casa_G65_*` — centro das aberturas (−50, −33), aberturas de x −53 a −48. Porta de entrada no patamar de 6 m; sobrado de 2 pavimentos, laje a 11,8 m. Sem peça de reboco pintado (parede no tom da pedra/tijolo). Acabamentos: partes lisas cinza-claro, creme; metal grafite, cinza-gelo. Tem trechos de tijolo aparente, laje de concreto no alto, porta de sacada no andar de cima, embasamento/rodapé de pedra. 1 porta(s) e 7 janela(s) com guarnição de madeira. Caixa d’água azul em (−53, −39) a 11,8 m. Escada de agarrar 4043 em (−48, −30), 22 degraus até a laje. Frente de pedra (mureta baixa de pedra com capa de granito, 1 floreira(s)).
- **G49** — `Casa_G49_*` — centro das aberturas (−36, −43), aberturas de x −37 a −34. Porta de entrada no patamar de 6 m; sobrado de 2 pavimentos, laje a 12,0 m. Reboco pintado: azul-royal (1f74e9), laranja-coral (fc7446). Tem laje de concreto no alto, embasamento/rodapé de pedra. 2 porta(s) e 3 janela(s) com guarnição de madeira. Caixa d’água azul em (−36, −48) a 12,0 m. Escada fixa ao lado: concreto 2011 (sobe de 9 a 12,0 m). Frente de pedra (mureta baixa de pedra com capa de granito, 1 floreira(s)).
- **G4** — `Casa_G4_*` — centro das aberturas (−9, −46), aberturas de x −17 a 6. Porta de entrada no patamar de 6 m; sobrado/prediozinho de 4 pavimentos, laje a 17,6 m. Reboco pintado: branco-gelo (e3ddd2), pêssego (f9ac7c), amarelo-claro (fada75), amarelo-mostarda (fcb554). Acabamentos: partes lisas quase preto; metal grafite. Tem laje de concreto no alto, parte coberta por telhado de telha, porta de sacada no andar de cima, pichação na parede, embasamento/rodapé de pedra. 6 porta(s) e 9 janela(s) com guarnição de madeira. Caixa d’água azul em (−8, −50) a 17,6 m. Escada de agarrar 4089 em (−11, −52), 33 degraus até a laje. Frente de pedra (mureta baixa de pedra com capa de granito, 1 floreira(s)).
- **G69** — `Casa_G69_*` — centro das aberturas (0, −32), aberturas de x −1 a 1. Porta de entrada no patamar de 6 m; sobrado de 2 pavimentos, laje a 11,8 m. Reboco pintado: amarelo-claro (fada75). Tem laje de concreto no alto, embasamento/rodapé de pedra. 1 porta(s) e 2 janela(s) com guarnição de madeira. Caixa d’água azul em (1, −38) a 11,8 m. Escada de agarrar 4045 em (−2, −39), 22 degraus até a laje. Escada fixa ao lado: concreto 2005 (sobe de 6 a 9,0 m). Frente de pedra (mureta baixa de pedra com capa de granito, 1 floreira(s)).
- **G94** — `Casa_G94_*` — centro das aberturas (6, −32), aberturas de x 5 a 7. Porta de entrada no patamar de 6 m; casa térrea, laje a 9,0 m. Reboco pintado: azul-royal (1f74e9). Acabamentos: partes lisas cinza-médio, cinza-claro, creme; madeira pintada verde-escuro; metal grafite. Tem laje de concreto no alto, embasamento/rodapé de pedra. 1 porta(s) e 1 janela(s) com guarnição de madeira. Caixa d’água azul em (6, −35) a 9,0 m. Escada fixa ao lado: concreto 2005 (sobe de 6 a 9,0 m); concreto 2008 (sobe de 6 a 9,0 m). Frente de pedra (mureta baixa de pedra com capa de granito, 1 floreira(s)).
- **G47** — `Casa_G47_*` — centro das aberturas (28, −36), aberturas de x 27 a 29. Porta de entrada no patamar de 6 m; sobrado/prediozinho de 3 pavimentos, laje a 14,5 m. Reboco pintado: amarelo-claro (fada75). Acabamentos: madeira pintada verde-escuro; metal grafite. Tem laje de concreto no alto, parte coberta por telhado de telha, porta de sacada no andar de cima, embasamento/rodapé de pedra. 1 porta(s) e 4 janela(s) com guarnição de madeira. Caixa d’água azul em (28, −38) a 14,5 m. Frente de pedra (mureta baixa de pedra com capa de granito, 1 floreira(s)).
- **G103** — `Casa_G103_*` — centro das aberturas (44, −36), aberturas de x 42 a 46. Porta de entrada no patamar de 6 m; casa térrea, laje a 9,0 m. Reboco pintado: amarelo-claro (fada75). Acabamentos: partes lisas cinza-médio, cinza-claro; madeira pintada verde-escuro. Tem laje de concreto no alto, embasamento/rodapé de pedra. 1 porta(s) e 2 janela(s) com guarnição de madeira. Caixa d’água azul em (45, −40) a 9,0 m. Escada de agarrar 4067 em (48, −37), 11 degraus até a laje. Frente de pedra (mureta baixa de pedra com capa de granito, 2 floreira(s)).
- **G102** — `Casa_G102_*` — centro das aberturas (53, −37), aberturas de x 52 a 54. Porta de entrada no patamar de 6 m; casa térrea, laje a 9,0 m. Reboco pintado: amarelo-ouro (fec350). Acabamentos: partes lisas creme; metal grafite. Tem laje de concreto no alto, embasamento/rodapé de pedra. 1 porta(s) e 1 janela(s) com guarnição de madeira. Caixa d’água azul em (53, −42) a 9,0 m. Escada de agarrar 4066 em (56, −37), 11 degraus até a laje. Frente de pedra (mureta baixa de pedra com capa de granito, 1 floreira(s)).
- **G75** — `Casa_G75_*` — centro das aberturas (72, −36), aberturas de x 68 a 77. Porta de entrada no patamar de 6 m; sobrado de 2 pavimentos, laje a 11,8 m. Reboco pintado: vermelho-alaranjado (f14727), laranja-coral (fc7446). Acabamentos: partes lisas cinza-médio, cinza-claro, creme; metal grafite. Tem laje de concreto no alto, parte coberta por telhado de telha, porta de sacada no andar de cima, embasamento/rodapé de pedra. 2 porta(s) e 6 janela(s) com guarnição de madeira. Caixa d’água azul em (74, −40) a 11,8 m. Escada de agarrar 4050 em (66, −41), 22 degraus até a laje. Frente de pedra (mureta baixa de pedra com capa de granito, 3 floreira(s)).

#### Patamar 9 m — fileira de z ≈ −46 — 5 casas

- **G7** — `Casa_G7_*` — centro das aberturas (−47, −46), aberturas de x −54 a −42. Porta de entrada no patamar de 9 m; sobrado/prediozinho de 3 pavimentos, laje a 17,6 m. Reboco pintado: branco-gelo (e3ddd2), amarelo-claro (fada75). Acabamentos: partes lisas quase preto, cinza-médio, creme; metal grafite. Tem trechos de tijolo aparente, laje de concreto no alto, embasamento/rodapé de pedra. 3 porta(s) e 9 janela(s) com guarnição de madeira. Caixa d’água azul em (−43, −51) a 17,6 m. Escada de agarrar 4005 em (−40, −48), 33 degraus até a laje. Frente de pedra (mureta baixa de pedra com capa de granito, 2 floreira(s)).
- **G20** — `Casa_G20_*` — centro das aberturas (11, −47). Porta de entrada no patamar de 9 m; sobrado de 2 pavimentos, laje a 14,8 m. Reboco pintado: branco-gelo (e3ddd2). Acabamentos: partes lisas quase preto. Tem laje de concreto no alto, embasamento/rodapé de pedra. 1 porta(s) e 1 janela(s) com guarnição de madeira. Caixa d’água azul em (10, −51) a 14,8 m. Escada de agarrar 4015 em (13, −48), 22 degraus até a laje. Frente de pedra (mureta baixa de pedra com capa de granito).
- **G6** — `Casa_G6_*` — centro das aberturas (23, −46), aberturas de x 17 a 31. Porta de entrada no patamar de 9 m; sobrado/prediozinho de 3 pavimentos, laje a 17,6 m. Reboco pintado: verde-água (43d4c4), branco-gelo (e3ddd2), rosa-salmão (f48989). Acabamentos: partes lisas quase preto, creme; metal grafite. Tem laje de concreto no alto, porta de sacada no andar de cima, embasamento/rodapé de pedra. 3 porta(s) e 8 janela(s) com guarnição de madeira. Caixa d’água azul em (26, −52) a 17,6 m. Escada de agarrar 4004 em (21, −53), 33 degraus até a laje. Frente de pedra (mureta baixa de pedra com capa de granito, 1 floreira(s)).
- **G50** — `Casa_G50_*` — centro das aberturas (51, −46), aberturas de x 47 a 54. Porta de entrada no patamar de 9 m; casa térrea, laje a 12,0 m. Reboco pintado: amarelo-claro (fada75). Acabamentos: partes lisas cinza-médio, cinza-claro, creme; metal grafite. Tem trechos de tijolo aparente, laje de concreto no alto, embasamento/rodapé de pedra. 2 porta(s) e 1 janela(s) com guarnição de madeira. Caixa d’água azul em (51, −52) a 12,0 m. Escada fixa ao lado: concreto 2009 (sobe de 9 a 12,0 m). Frente de pedra (mureta baixa de pedra com capa de granito, 1 floreira(s)).
- **G18** — `Casa_G18_*` — centro das aberturas (72, −46), aberturas de x 68 a 77. Porta de entrada no patamar de 9 m; sobrado de 2 pavimentos, laje a 14,8 m. Reboco pintado: azul-royal (1f74e9), pêssego (f9ac7c). Acabamentos: partes lisas quase preto, cinza-médio, cinza-claro, creme; metal grafite. Tem laje de concreto no alto, embasamento/rodapé de pedra. 2 porta(s) e 6 janela(s) com guarnição de madeira. Caixa d’água azul em (74, −52) a 14,8 m. Escada de agarrar 4013 em (79, −47), 22 degraus até a laje. Frente de pedra (mureta baixa de pedra com capa de granito, 2 floreira(s)).

#### Patamar 9 m — fileira de z ≈ −58 — 11 casas

- **G28** — `Casa_G28_*` — centro das aberturas (−79, −59), aberturas de x −80 a −78. Porta de entrada no patamar de 9 m; sobrado de 2 pavimentos, laje a 14,8 m. Sem peça de reboco pintado (parede no tom da pedra/tijolo). Tem trechos de tijolo aparente, laje de concreto no alto, embasamento/rodapé de pedra. 1 porta(s) e 3 janela(s) com guarnição de madeira. Caixa d’água azul em (−78, −63) a 14,8 m. Escada de agarrar 4021 em (−76, −59), 22 degraus até a laje. Frente de pedra (mureta baixa de pedra com capa de granito, 1 floreira(s)).
- **G57** — `Casa_G57_*` — centro das aberturas (−71, −59), aberturas de x −72 a −70. Porta de entrada no patamar de 9 m; casa térrea, laje a 12,0 m. Reboco pintado: verde-água (43d4c4). Tem laje de concreto no alto, embasamento/rodapé de pedra. 1 porta(s) e 1 janela(s) com guarnição de madeira. Caixa d’água azul em (−70, −62) a 12,0 m. Escada fixa ao lado: concreto 2014 (sobe de 9 a 12,0 m); concreto 2021 (sobe de 9 a 13,9 m). Frente de pedra (mureta baixa de pedra com capa de granito, 1 floreira(s)).
- **G48** — `Casa_G48_*`: só paredes (reboco em 7 cores: azul-royal, verde-turquesa, azul-celeste, verde-limão, rosa-salmão, pêssego, amarelo-ouro), laje e caixa d’água em (−62, −60) a 13,9 m; não tem porta, janela, guarnição nem frente de pedra medidas — é o bloco/paredão colorido entre G57 e G14, no patamar de 9 m.
- **G55** — `Casa_G55_*` — centro das aberturas (−46, −58), aberturas de x −51 a −39. Porta de entrada no patamar de 9 m; casa térrea, laje a 12,0 m. Reboco pintado: azul-royal (1f74e9), branco-gelo (e3ddd2), amarelo-claro (fada75). Acabamentos: partes lisas creme; metal grafite, azul. Tem laje de concreto no alto, embasamento/rodapé de pedra. 3 porta(s) e 1 janela(s) com guarnição de madeira. Caixa d’água azul em (−40, −65) a 12,0 m. Escada de agarrar 4038 em (−40, −66), 11 degraus até a laje. Frente de pedra (mureta baixa de pedra com capa de granito, 1 floreira(s)).
- **G27** — `Casa_G27_*` — centro das aberturas (−35, −58), aberturas de x −36 a −34. Porta de entrada no patamar de 9 m; sobrado de 2 pavimentos, laje a 14,8 m. Reboco pintado: verde-turquesa (27caaf). Tem laje de concreto no alto, embasamento/rodapé de pedra. 1 porta(s) e 3 janela(s) com guarnição de madeira. Caixa d’água azul em (−34, −63) a 14,8 m. Escada de agarrar 4020 em (−33, −64), 22 degraus até a laje. Frente de pedra (mureta baixa de pedra com capa de granito, 1 floreira(s)).
- **G54** — `Casa_G54_*` — centro das aberturas (−30, −59), aberturas de x −30 a −29. Porta de entrada no patamar de 9 m; casa térrea, laje a 12,0 m. Sem peça de reboco pintado (parede no tom da pedra/tijolo). Acabamentos: partes lisas creme; metal grafite. Tem trechos de tijolo aparente, laje de concreto no alto, embasamento/rodapé de pedra. 1 porta(s) e 1 janela(s) com guarnição de madeira. Caixa d’água azul em (−30, −63) a 12,0 m. Escada de agarrar 4037 em (−28, −65), 11 degraus até a laje. Frente de pedra (mureta baixa de pedra com capa de granito, 1 floreira(s)).
- **G26** — `Casa_G26_*` — centro das aberturas (−22, −59), aberturas de x −25 a −17. Porta de entrada no patamar de 9 m; sobrado de 2 pavimentos, laje a 14,8 m. Reboco pintado: amarelo-mostarda (fcb554). Acabamentos: partes lisas cinza-médio, cinza-claro, creme; metal grafite. Tem trechos de tijolo aparente, laje de concreto no alto, embasamento/rodapé de pedra. 2 porta(s) e 5 janela(s) com guarnição de madeira. Caixa d’água azul em (−22, −65) a 14,8 m. Escada de agarrar 4019 em (−20, −66), 22 degraus até a laje. Frente de pedra (mureta baixa de pedra com capa de granito, 3 floreira(s)).
- **G53** — `Casa_G53_*` — centro das aberturas (−9, −58), aberturas de x −11 a −8. Porta de entrada no patamar de 9 m; casa térrea, laje a 12,0 m. Sem peça de reboco pintado (parede no tom da pedra/tijolo). Acabamentos: partes lisas creme; metal grafite. Tem trechos de tijolo aparente, laje de concreto no alto, embasamento/rodapé de pedra. 1 porta(s) e 1 janela(s) com guarnição de madeira. Caixa d’água azul em (−8, −63) a 12,0 m. Escada de agarrar 4036 em (−7, −59), 11 degraus até a laje. Frente de pedra (mureta baixa de pedra com capa de granito, 1 floreira(s)).
- **G25** — `Casa_G25_*` — centro das aberturas (12, −58), aberturas de x 11 a 13. Porta de entrada no patamar de 9 m; sobrado de 2 pavimentos, laje a 14,8 m. Reboco pintado: pêssego (f9ac7c). Acabamentos: partes lisas cinza-médio, cinza-claro. Tem laje de concreto no alto, embasamento/rodapé de pedra. 1 porta(s) e 3 janela(s) com guarnição de madeira. Caixa d’água azul em (13, −64) a 14,8 m. Escada de agarrar 4018 em (15, −59), 22 degraus até a laje. Frente de pedra (mureta baixa de pedra com capa de granito, 1 floreira(s)).
- **G8** — `Casa_G8_*` — centro das aberturas (23, −59), aberturas de x 19 a 28. Porta de entrada no patamar de 9 m; sobrado/prediozinho de 3 pavimentos, laje a 17,6 m. Reboco pintado: branco-gelo (e3ddd2). Acabamentos: partes lisas creme; metal grafite. Tem trechos de tijolo aparente, laje de concreto no alto, parte coberta por telhado de telha, embasamento/rodapé de pedra. 2 porta(s) e 8 janela(s) com guarnição de madeira. Caixa d’água azul em (19, −65) a 17,6 m. Escada de agarrar 4006 em (16, −66), 33 degraus até a laje. Frente de pedra (mureta baixa de pedra com capa de granito, 2 floreira(s)).
- **G21** — `Casa_G21_*` — centro das aberturas (59, −58), aberturas de x 44 a 77. Porta de entrada no patamar de 9 m; sobrado de 2 pavimentos, laje a 14,8 m. Reboco pintado: azul-royal (1f74e9), verde-turquesa (27caaf), verde-limão (96d94a), amarelo-claro (fada75). Acabamentos: partes lisas cinza-médio; metal grafite. Tem laje de concreto no alto, parte coberta por telhado de telha, embasamento/rodapé de pedra. 6 porta(s) e 14 janela(s) com guarnição de madeira. Caixa d’água azul em (63, −63) a 14,8 m. Escada fixa ao lado: concreto 2009 (sobe de 9 a 12,0 m). Frente de pedra (mureta baixa de pedra com capa de granito, 6 floreira(s)).

#### Patamar 9 m — fileira de z ≈ −70 — 14 casas

- **G62** — `Casa_G62_*` — centro das aberturas (−78, −70), aberturas de x −80 a −77. Porta de entrada no patamar de 9 m; casa térrea, laje a 12,0 m. Reboco pintado: vermelho-alaranjado (f14727). Acabamentos: partes lisas creme; metal grafite. Tem laje de concreto no alto, embasamento/rodapé de pedra. 1 porta(s) e 2 janela(s) com guarnição de madeira. Caixa d’água azul em (−79, −72) a 12,0 m. Escada fixa ao lado: concreto 2017 (sobe de 9 a 12,0 m). Frente de pedra (mureta baixa de pedra com capa de granito, 2 floreira(s)).
- **G33** — `Casa_G33_*` — centro das aberturas (−71, −70), aberturas de x −73 a −70. Porta de entrada no patamar de 9 m; sobrado de 2 pavimentos, laje a 14,8 m. Reboco pintado: azul-celeste (2fa7f4). Acabamentos: partes lisas cinza-médio, cinza-claro, creme; metal grafite. Tem laje de concreto no alto, embasamento/rodapé de pedra. 1 porta(s) e 4 janela(s) com guarnição de madeira. Caixa d’água azul em (−72, −75) a 14,6 m. Escada de agarrar 4025 em (−68, −70), 22 degraus até a laje. Escada fixa ao lado: concreto 2016 (sobe de 9 a 14,8 m). Frente de pedra (mureta baixa de pedra com capa de granito, 2 floreira(s)).
- **G14** — `Casa_G14_*` — centro das aberturas (−55, −71), aberturas de x −64 a −46. Porta de entrada no patamar de 9 m; sobrado/prediozinho de 3 pavimentos, laje a 17,6 m. Reboco pintado: azul-royal (1f74e9), verde-turquesa (27caaf), amarelo-ouro (fec350). Acabamentos: metal grafite. Tem laje de concreto no alto, parte coberta por telhado de telha, porta de sacada no andar de cima, embasamento/rodapé de pedra. 4 porta(s) e 9 janela(s) com guarnição de madeira. Caixa d’água azul em (−52, −73) a 17,6 m. Escada fixa ao lado: concreto 2013 (sobe de 9 a 12,0 m). Frente de pedra (mureta baixa de pedra com capa de granito, 4 floreira(s)).
- **G32** — `Casa_G32_*` — centro das aberturas (−38, −71), aberturas de x −42 a −35. Porta de entrada no patamar de 9 m; sobrado de 2 pavimentos, laje a 14,8 m. Reboco pintado: vermelho-alaranjado (f14727), laranja-coral (fc7446). Acabamentos: partes lisas cinza-médio, cinza-claro. Tem laje de concreto no alto, parte coberta por telhado de telha, embasamento/rodapé de pedra. 2 porta(s) e 3 janela(s) com guarnição de madeira. Caixa d’água azul em (−36, −75) a 14,8 m. Escada de agarrar 4024 em (−34, −76), 22 degraus até a laje. Frente de pedra (mureta baixa de pedra com capa de granito, 2 floreira(s)).
- **G13** — `Casa_G13_*` — centro das aberturas (−30, −70), aberturas de x −31 a −28. Porta de entrada no patamar de 9 m; sobrado/prediozinho de 3 pavimentos, laje a 17,6 m. Reboco pintado: branco-gelo (e3ddd2). Acabamentos: metal grafite. Tem laje de concreto no alto, porta de sacada no andar de cima, embasamento/rodapé de pedra. 1 porta(s) e 4 janela(s) com guarnição de madeira. Caixa d’água azul em (−30, −75) a 17,6 m. Escada de agarrar 4010 em (−26, −71), 33 degraus até a laje. Escada fixa ao lado: concreto 2015 (sobe de 9 a 12,0 m). Frente de pedra (mureta baixa de pedra com capa de granito, 1 floreira(s)).
- **G61** — `Casa_G61_*` — centro das aberturas (−21, −70), aberturas de x −22 a −20. Porta de entrada no patamar de 9 m; casa térrea, laje a 12,0 m. Sem peça de reboco pintado (parede no tom da pedra/tijolo). Acabamentos: partes lisas cinza-médio, cinza-claro, creme; metal grafite. Tem trechos de tijolo aparente, laje de concreto no alto, embasamento/rodapé de pedra. 1 porta(s) e 1 janela(s) com guarnição de madeira. Caixa d’água azul em (−22, −74) a 12,0 m. Escada fixa ao lado: concreto 2015 (sobe de 9 a 12,0 m). Frente de pedra (mureta baixa de pedra com capa de granito, 1 floreira(s)).
- **G31** — `Casa_G31_*` — centro das aberturas (−16, −70), aberturas de x −17 a −15. Porta de entrada no patamar de 9 m; sobrado de 2 pavimentos, laje a 14,8 m. Reboco pintado: azul-royal (1f74e9). Acabamentos: partes lisas cinza-claro. Tem laje de concreto no alto, embasamento/rodapé de pedra. 1 porta(s) e 2 janela(s) com guarnição de madeira. Caixa d’água azul em (−16, −75) a 14,8 m. Escada de agarrar 4023 em (−15, −76), 22 degraus até a laje. Escada fixa ao lado: concreto 2015 (sobe de 9 a 12,0 m). Frente de pedra (mureta baixa de pedra com capa de granito, 1 floreira(s)).
- **G12** — `Casa_G12_*` — centro das aberturas (−10, −71), aberturas de x −11 a −9. Porta de entrada no patamar de 9 m; sobrado/prediozinho de 3 pavimentos, laje a 17,6 m. Reboco pintado: azul-celeste (2fa7f4). Tem laje de concreto no alto, embasamento/rodapé de pedra. 1 porta(s) e 5 janela(s) com guarnição de madeira. Caixa d’água azul em (−10, −76) a 17,6 m. Escada de agarrar 4009 em (−7, −71), 33 degraus até a laje. Frente de pedra (mureta baixa de pedra com capa de granito, 1 floreira(s)).
- **G59** — `Casa_G59_*` — centro das aberturas (10, −70), aberturas de x 7 a 14. Porta de entrada no patamar de 9 m; casa térrea, laje a 12,0 m. Reboco pintado: amarelo-ouro (fec350). Acabamentos: partes lisas cinza-médio, cinza-claro, creme; metal grafite. Tem trechos de tijolo aparente, laje de concreto no alto, parte coberta por telhado de telha, embasamento/rodapé de pedra. 2 porta(s) e 1 janela(s) com guarnição de madeira. Caixa d’água azul em (10, −76) a 11,8 m. Escada de agarrar 4040 em (16, −71), 11 degraus até a laje. Frente de pedra (mureta baixa de pedra com capa de granito, 1 floreira(s)).
- **G30** — `Casa_G30_*` — centro das aberturas (24, −70), aberturas de x 20 a 29. Porta de entrada no patamar de 9 m; sobrado de 2 pavimentos, laje a 14,8 m. Reboco pintado: verde-turquesa (27caaf), laranja-coral (fc7446). Acabamentos: partes lisas cinza-médio, cinza-claro. Tem laje de concreto no alto, parte coberta por telhado de telha, embasamento/rodapé de pedra. 2 porta(s) e 6 janela(s) com guarnição de madeira. Caixa d’água azul em (22, −75) a 14,8 m. Escada de agarrar 4022 em (30, −71), 22 degraus até a laje. Frente de pedra (mureta baixa de pedra com capa de granito, 2 floreira(s)).
- **G58** — `Casa_G58_*` — centro das aberturas (47, −71). Porta de entrada no patamar de 9 m; casa térrea, laje a 12,0 m. Reboco pintado: verde-limão (96d94a). Acabamentos: partes lisas creme; metal grafite. Tem laje de concreto no alto, embasamento/rodapé de pedra. 1 porta(s) e 0 janela(s) com guarnição de madeira. Caixa d’água azul em (47, −76) a 11,8 m. Escada de agarrar 4039 em (50, −71), 11 degraus até a laje. Frente de pedra (mureta baixa de pedra com capa de granito).
- **G10** — `Casa_G10_*` — centro das aberturas (58, −70), aberturas de x 54 a 62. Porta de entrada no patamar de 9 m; sobrado/prediozinho de 3 pavimentos, laje a 17,6 m. Reboco pintado: azul-celeste (2fa7f4), laranja-coral (fc7446). Acabamentos: partes lisas cinza-médio, cinza-claro, creme; metal grafite. Tem laje de concreto no alto, embasamento/rodapé de pedra. 2 porta(s) e 10 janela(s) com guarnição de madeira. Caixa d’água azul em (61, −74) a 17,6 m. Escada de agarrar 4007 em (64, −71), 33 degraus até a laje. Frente de pedra (mureta baixa de pedra com capa de granito, 2 floreira(s)).
- **G29** — `Casa_G29_*` — centro das aberturas (69, −70), aberturas de x 68 a 70. Porta de entrada no patamar de 9 m; sobrado de 2 pavimentos, laje a 14,7 m. Sem peça de reboco pintado (parede no tom da pedra/tijolo). Acabamentos: partes lisas cinza-médio, cinza-claro, creme; metal grafite. Tem trechos de tijolo aparente, parte coberta por telhado de telha, embasamento/rodapé de pedra. 1 porta(s) e 3 janela(s) com guarnição de madeira. Caixa d’água azul em (68, −73) a 14,7 m. Frente de pedra (mureta baixa de pedra com capa de granito, 1 floreira(s)).
- **G9** — `Casa_G9_*` — centro das aberturas (76, −70). Porta de entrada no patamar de 9 m; sobrado/prediozinho de 3 pavimentos, laje a 17,6 m. Reboco pintado: rosa-salmão (f48989). Acabamentos: partes lisas creme; metal grafite. Tem laje de concreto no alto, embasamento/rodapé de pedra. 1 porta(s) e 2 janela(s) com guarnição de madeira. Caixa d’água azul em (76, −74) a 17,6 m. Escada fixa ao lado: ferro em zigue-zague 3002 (9→17,6 m). Frente de pedra (mureta baixa de pedra com capa de granito).

#### Patamar 13 m (topo do morro, ao lado do Mirante) — fileira de z ≈ −79 — 5 casas

- **G3** — `Casa_G3_*` — centro das aberturas (−36, −78). Porta de entrada no patamar de 13 m; sobrado de 2 pavimentos, laje a 18,8 m. Reboco pintado: amarelo-mostarda (fcb554). Tem parte coberta por telhado de telha, embasamento/rodapé de pedra. 1 porta(s) e 1 janela(s) com guarnição de madeira. Caixa d’água azul em (−37, −84) a 18,8 m. Frente de pedra (mureta baixa de pedra com capa de granito).
- **G2** — `Casa_G2_*` — centro das aberturas (−24, −79), aberturas de x −31 a −19. Porta de entrada no patamar de 13 m; sobrado de 2 pavimentos, laje a 18,8 m. Reboco pintado: verde-limão (96d94a), pêssego (f9ac7c), amarelo-claro (fada75). Acabamentos: partes lisas creme. Tem laje de concreto no alto, parte coberta por telhado de telha, embasamento/rodapé de pedra. 3 porta(s) e 4 janela(s) com guarnição de madeira. Caixa d’água azul em (−18, −84) a 18,8 m. Escada de agarrar 4002 em (−17, −80), 22 degraus até a laje. Escada fixa ao lado: concreto 2015 (sobe de 9 a 12,0 m). Frente de pedra (mureta baixa de pedra com capa de granito, 3 floreira(s)).
- **G16** — `Casa_G16_*` — centro das aberturas (23, −79), aberturas de x 21 a 24. Porta de entrada no patamar de 13 m; casa térrea, laje a 16,0 m. Reboco pintado: azul-celeste (2fa7f4). Acabamentos: partes lisas cinza-médio, cinza-claro, creme; metal grafite. Tem laje de concreto no alto, embasamento/rodapé de pedra. 1 porta(s) e 1 janela(s) com guarnição de madeira. Caixa d’água azul em (23, −86) a 16,0 m. Escada de agarrar 4012 em (26, −80), 11 degraus até a laje. Frente de pedra (mureta baixa de pedra com capa de granito, 1 floreira(s)).
- **G1** — `Casa_G1_*` — centro das aberturas (30, −79). Porta de entrada no patamar de 13 m; sobrado de 2 pavimentos, laje a 18,8 m. Reboco pintado: amarelo-claro (fada75). Tem laje de concreto no alto, embasamento/rodapé de pedra. 1 porta(s) e 1 janela(s) com guarnição de madeira. Caixa d’água azul em (29, −85) a 18,8 m. Escada de agarrar 4001 em (27, −85), 22 degraus até a laje. Frente de pedra (mureta baixa de pedra com capa de granito).
- **G15** — `Casa_G15_*` — centro das aberturas (35, −78), aberturas de x 34 a 36. Porta de entrada no patamar de 13 m; casa térrea, laje a 16,0 m. Sem peça de reboco pintado (parede no tom da pedra/tijolo). Tem trechos de tijolo aparente, laje de concreto no alto, embasamento/rodapé de pedra. 1 porta(s) e 1 janela(s) com guarnição de madeira. Caixa d’água azul em (36, −86) a 15,8 m. Escada de agarrar 4011 em (38, −80), 11 degraus até a laje. Frente de pedra (mureta baixa de pedra com capa de granito, 1 floreira(s)).


---

## 15. O que não está claro / lacunas

- **Moradores das casas comuns:** as fontes não dão nome a quem mora em cada casa G (só G131 = jogador, G125 = Digo,
  G132 = em frente fica a Dona Cida). As casas não têm interior.
- **Casas sumidas:** G19, G22, G23, G51, G52, G73, G86, G98, G99 e G127 ainda têm escada de agarrar na cena, mas nenhuma
  peça `Casa_G` — sem fonte que explique.
- **Peças `Casa_C####` e `Objeto_##` de `Vila_Rua`:** pedaços de construção fundidos na rua; sem descrição individual.
- **Pavimentos** são estimativa pela escada de agarrar ou pela janela mais alta, não medidos na malha.
- **Nome do POI da Pracinha** ainda é "Praça do Vento" na cena (`Pontos/Pois/praca · Praça do Vento`), o que confunde
  com o bairro Praça do Vento.
- **Bikes "da oficina" e "do campinho"** estão longe dos lugares que o nome diz (nomes da demo antiga).
- **Pista de skate da Vila** está no nível do chão (y ≈ 0) em (72; −92), no sul do bairro; as fontes não descrevem o
  entorno exato (o platô sul só está descrito para as casas T09, no oeste).
- **Paredões dos patamares:** o registro do T09 diz que o material passou de pedra a concreto; não conferido visualmente.

## Fontes consultadas

Cena (extraída em 03/12/2026):
- `C:\Users\USURIO~2\AppData\Local\Temp\claude\9755f735e9a4ba49\d65b26cd-65d9-4517-8167-c597bfb7a556\scratchpad\mapa\arvore.txt`
- `C:\Users\USURIO~2\AppData\Local\Temp\claude\9755f735e9a4ba49\d65b26cd-65d9-4517-8167-c597bfb7a556\scratchpad\mapa\por_bairro\Vila.txt`
- `C:\Users\USURIO~2\AppData\Local\Temp\claude\9755f735e9a4ba49\d65b26cd-65d9-4517-8167-c597bfb7a556\scratchpad\mapa\cena.json`
- `C:\Users\USURIO~2\AppData\Local\Temp\claude\9755f735e9a4ba49\d65b26cd-65d9-4517-8167-c597bfb7a556\scratchpad\mapa\eixos.json`
- `D:\Pipa Verse\Pipa-Verse\design\mapa\cerebro_reelo_city\inventario\casas.md` e `casas.json`

Dados do projeto:
- `D:\Pipa Verse\Pipa-Verse\tools\aberturas.json` (portas e janelas de cada casa G)
- `D:\Pipa Verse\Pipa-Verse\tools\cena_objetos.json` (caixas de objetos: escadarias, beco, Pracinha, biruta, grafites)
- `D:\Pipa Verse\Pipa-Verse\tools\blocos_colisao.json`
- `D:\Pipa Verse\Pipa-Verse\tools\escadas_laje_plano.json`, `escadas_ferro_plano.json`, `escadas_mao_plano.json`
- `D:\Pipa Verse\Pipa-Verse\tools\escadarias_rua_blender.py`
- `D:\Pipa Verse\Pipa-Verse\tools\campinho\medidas.json`, `gerar_pinturas_aprovado_2026-10-15.py`, `montar_campinho.py`
- `D:\Pipa Verse\Pipa-Verse\tools\historia\casa\q_oficina.py` (oficina do quintal da G125)
- `D:\Pipa Verse\Pipa-Verse\tools\pedidos_2026-11-26b\t09_plato_vila\casas_t09.csv`, `aplicar_log.txt`, `casas.py`
- `D:\Pipa Verse\Pipa-Verse\tools\agentes_21-10\T04_muros\` (PEDIDO.txt, REPROVACAO.md, campinho.txt)
- `D:\Pipa Verse\Pipa-Verse\tools\agentes_21-10\T20_piso_barbearia\PEDIDO.txt`, `T21_barbearia_quadro_toalha\PEDIDO.txt`, `T22_barbearia_lowpoly\` (PEDIDO.txt, REPROVACAO.md)
- `D:\Pipa Verse\Pipa-Verse\PipaVerse-Unity63\Assets\PipaVerse\Mundo\reelo_city.json` (pontos, POIs, moradores, vasos — coordenadas do Three.js, x espelhado)
- `D:\Pipa Verse\Pipa-Verse\PipaVerse-Unity63\Assets\PipaVerse\Resources\Historia\pontos.json`, `marcadores.json`, `diarias.json`, `capitulos\cap01.json`, `capitulos\cap02.json`
- `D:\Pipa Verse\Pipa-Verse\PipaVerse-Unity63\Assets\PipaVerse\Resources\Animais\galinhas_pontos.json`, `gatos_pontos.json`
- `D:\Pipa Verse\Pipa-Verse\PipaVerse-Unity63\Assets\PipaVerse\Scripts\JogoQuartoDoJogador.cs`, `JogoEquipamento.cs`, `JogoPrologo.cs`, `JogoDemo.cs`, `JogoInteriores.cs`, `Animais\GalinhasMundo.cs`, `Animais\GatosMundo.cs`
- `D:\Pipa Verse\Pipa-Verse\PipaVerse_Mapa_e_Referencias_ReeloCity.html` (rascunho do mapa da demo, pontos 1–11)
- `D:\Pipa Verse\Pipa-Verse\cenarios\Mapa Relo City\Reelo-City-Planta-Geral-Aprovada-para-3D.html` ("Vila do Alto")
- `D:\Pipa Verse\Pipa-Verse\.claude\cerebro\PROJETO.md`

Memórias (`C:\Users\Usuário\.claude\projects\D--Pipa-Verse-Pipa-Verse\memory\`):
- `pipa-verse-fachadas-lojas.md`, `pipa-verse-fachada-mecanica.md`, `pipa-verse-barbearia.md`, `pipa-verse-lojas-vitrine.md`,
  `pipa-verse-bicicletaria-skate.md`, `pipa-verse-missoes-demo.md`, `pipa-verse-historia-relo.md`, `pipa-verse-marcadores-gta.md`,
  `pipa-verse-missao-2-4.md`, `pipa-verse-npcs-vida.md`, `pipa-verse-escadas-predios.md`, `pipa-verse-mapa-novo.md`,
  `pipa-verse-tarefas-21-10.md`, `pipa-verse-galinhas.md`, `pipa-verse-gatos.md`, `pipa-verse-gari-praca.md`,
  `pipa-verse-empinadores-lotados.md`, `pipa-verse-basquete-unity.md`, `pipa-verse-esportes-rodas.md`, `pipa-verse-bikes.md`,
  `feedback-chao-colisao-exata.md`, `feedback-fios-sempre-aereos.md`, `MEMORY.md`
