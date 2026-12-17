# Pedido 1 — "o skate não sobe a rampinha": situação em 25/11 13:15 — NÃO FECHADO

**Vaga:** 25/11/2026, 12:56–13:15, no Play da praça (cidade em pedaços).
**Código:** o que já estava no jogo, nenhuma correção aplicada nesta vaga. Skate.cs, Skateboard.cs, SkateCarregar.cs, Jogador.cs, Pedalar.cs, RampaSuperficie.cs e Bicicleta.cs iguais ao commit.
**Conferência:** a pista Perto_13_1 tinha as 10 peças com colisor e chão sob o jogador, e o jogador não estava congelado.

## O skate SOBE (provado no Play, com números)

| rampa | como | chegou → mínima (m/s) | altura alcançada | resultado | contato |
|---|---|---|---|---|---|
| funbox, a rampinha de 0,8 m, sentido +x | remando (W) | 7,83 → 6,45 | 0,99 m | **sobe, passa por cima e desce do outro lado** | pé × shape 0 mm, shape 0 mm, rodas 0, juntas 0 fora, membro × corpo 0 |
| funbox, +x | rolando sem remar (4 m/s) | 3,78 → −3,27 | 0,80 m (o topo) | **sobe até o topo e volta de ré pela rampa** (sem embalo para passar) | tudo 0 |
| quarter pipe leste (1,6 m), +x | remando (W) | 7,32 → 4,37 | 1,97 m (passa do lábio e volta) | **sobe e volta pela rampa** | tudo 0 |
| quarter pipe sul (1,6 m), −z | remando devagar (W 4) | 3,48 → 0,07 | 0,70 m | **sobe até onde o embalo leva e volta pela rampa** | tudo 0 |

Nenhum dos quatro travou na base. Todos perdem velocidade subindo e ganham descendo.

## NÃO provado nesta vaga

Nenhum caso mostrou o skate falhando na rampa. Os casos abaixo não chegaram a medir a subida.

| caso | o que aconteceu |
|---|---|
| funbox +x remando, câmera "video" (o controle, que mediu na V3) | Montou e remou até 4,5 m/s, mas **caiu na pista plana** a 6,3 m antes da funbox. Entre os 16,9 e os 18,4 s do caso o teste não gravou nenhum quadro (o editor travou 1,5 s); a queda veio logo depois. **Não chegou à rampa.** |
| funbox −x remando | **Desceu do skate 0,6 s depois da partida, ainda parado** (v 0), na plana. **Não chegou à rampa.** A causa não foi isolada. |
| quarter leste, saindo devagar (W 0,5) | **Sem medida:** nenhuma amostra em 10 s depois do preparo. |
| bowl (4 casos, etapa C) | **Não rodou:** o teto da vaga chegou. A correção do bowl (`aplicar_skate_bowl.py`) **não foi aplicada**. |

## Fotos (em tamanho real, olhadas uma a uma)

- **O que aparecem:** em `production/qa/evidence/pedidos_2026-11-23/p01_skate_rampa/p01s_*` (folhas `*_SEQUENCIA.jpg` e quadros `*_NN.png`), o skatista subindo a funbox e o quarter, de lado.
- **O que não dá para conferir:** a caixa "Missão atual: Alcance o cachorro…" e a fala do Digo ("O cachorro pegou o mandado!", "Caiu! Corre, corre!") ficam na frente dos pés e do shape em quase todos os quadros (ex.: `p01s_skate_funbox_xp_W_10_lado_05.png`, `p01s_skate_quarter_leste_xp_W_10_lado_08.png`). **Os pés e o shape não podem ser conferidos nas fotos.** A prova deles é a medida por quadro: pé × shape 0 mm e juntas dentro do limite nos 4 casos que subiram.
- **Achado:** a conferência dizia "diálogo = não", mas a caixa aparecia. O que se vê não é o `Dialogo` que o script fecha, e sim a HUD da missão e o balão.

## Resumo (pedido NÃO fechado: linha P01_SKATE reposta na fila)

**No código que está no jogo, o skate sobe a funbox (rampinha de 0,8 m) e os dois quarter pipes, remando e rolando, nos dois movimentos: subida e descida.**

**Ainda sem prova:**
- a funbox no sentido −x;
- o quarter leste saindo bem devagar;
- o bowl;
- as fotos sem a caixa da missão na frente.

Esses casos não foram medidos por problemas do teste e do editor (queda na plana depois da trava, desmontar parado, falta de amostra, teto da vaga), não por falha do skate na rampa.


## Vaga P01_SKATE2 — 25/11, 13:41–13:57
**1ª tentativa:** a conferência não passou. O editor não respondeu às perguntas de pista e jogador por 150 s e o modo livre voltou "livre=False". A causa não foi isolada.

**2ª tentativa** (editor reaberto, 0 error CS, pista carregada em 12 s, tela de carregamento fechada). Os mesmos casos que antes **não chegaram à rampa** agora sobem:

| rampa | como | chegou → mínima | altura | resultado | contato |
|---|---|---|---|---|---|
| funbox +x, câmera de trás (controle) | remando | 7,87 → 6,22 m/s | 1,04 m | **sobe e cruza** | pé × shape 0, shape 0, juntas 0, membro × corpo 0, rodas 0 |
| funbox **−x** | remando | 7,77 → 6,49 m/s | 0,92 m | **sobe e cruza** | tudo 0 |
| quarter leste, saindo **devagar** | remando devagar | 3,79 → 0,10 m/s | 0,82 m | **sobe e volta pela rampa** | tudo 0 |

Desta vez nenhum dos três caiu; o diagnóstico de queda não disparou. Por isso a causa da queda na plana e do desmontar parado da vaga de 12:56 **continua sem prova**.

**Bowl (etapa C, com `aplicar_skate_bowl.py`):**
- 1 caso medido: bowl +x rolando a 5 m/s, de 5,33 a 1,91 m/s, **shape 7,8 mm dentro** (na V3, o mesmo caso tinha roda enterrada em 1 quadro e o shape em 0). **Não melhorou.**
- O 2º caso parou: o jogador ficou congelado por 20 s antes dele, sem diálogo, cena ou missão ativos. Causa **não isolada**.
- A correção foi **desfeita** (`aplicar_skate_bowl.py --desfazer`); Skate.cs e RampaSuperficie.cs estão iguais ao commit.
- **O bowl continua sem fechar**, sem mais tentativas nesta vaga.

**Fotos** (abertas em tamanho real):
- As folhas `p01s2_*` ainda mostram a barra de controles, o minimapa e, na funbox −x, o balão do Digo. **A HUD não saiu:** desligar os `Canvas` não esconde essa interface, que deve ser feita com UI Toolkit (não confirmado).
- A tela de carregamento não aparece em nenhuma.
- Na funbox −x e no quarter devagar o skatista aparece de lado, com o skate visível, sobre a rampa.
- No bowl ele aparece **deitado/agachado no fundo** em alguns quadros (0,50 s e 3,00–3,75 s). **Não está conferido** se é queda ou só o ângulo da câmera.

**As fotos refeitas** (funbox +x de lado, remando e rolando, e quarter leste de lado) **não rodaram**: a vaga parou no bowl.

**Fora do pedido** (decisão do coordenador às ~13:52): a bike e os obstáculos de bater (ledges, corrimão, plataforma, mureta) ficam **observados, fora do pedido, não medidos**.

**Situação do pedido 1:** o skate sobe a funbox (+x e −x) e os dois quarters (rápido e devagar) com o código do jogo, com os números acima.
- **Falta:** o bowl, as fotos sem HUD, e a causa das quedas da vaga de 12:56 e do congelado de 20 s.

## Vaga P01_SKATE3 — 25/11, 14:50–15:04: nada medido
- **Resultado:** nas duas tentativas a rodada parou com "pista não carregou em 150 s", porque o editor não respondeu depois de a história ser parada. A correção do bowl foi desfeita sozinha ao parar, e os arquivos do jogo estão iguais ao HEAD.
- **Bowl:** shape e roda ≤ 1 mm **sem prova**.
- **Fotos limpas** (funbox ±x, quarter leste, bowl do alto): **não rodaram**.
- **O que mudou:** o roteiro agora espera a tela de carregamento fechar, teleporta, espera a pista e só então para a história. Ele aborta em 60 s se o editor não responder.
- **Próximo passo:** volta à fila como **P01_SKATE4**, a linha que o coordenador abre.
- **Situação do pedido 1:** o skate sobe a funbox (±x) e os quarters (vaga 13:55). Faltam o bowl e as fotos limpas.

## Vaga P01_SKATE4 — 25/11, 15:19–15:39
**Tentativas:**
- 1ª: parou antes do Play. Havia 7,56 GB livres (< 9 GB) com o editor e os três processos de importação recém-abertos.
- 2ª: mediu 1 caso e parou com o jogador congelado.
- 3ª: mediu mais 2 casos, passou por 1 corte de memória (Unity reaberto, caso repetido) e parou de novo com o jogador congelado.

**Editor depois da pausa da história:** a pista carregou em 12, 3 e 2 s depois do teleporte. Depois da pausa o editor respondeu em 1–2 s, nas três vezes. É o **desfecho 1**: a pausa **não** é a causa do "editor sem resposta" das vagas anteriores.

**Bowl com a correção (S1+S2+S3):**

| caso | borda → mínima | resultado | contato |
|---|---|---|---|
| bowl +x rolando 5 m/s | 4,81 → 1,78 m/s | passou | **shape 0, pé 0**, membro 0, juntas 0 |
| bowl −x rolando 5 m/s | 4,64 → 1,55 m/s | passou | **shape 0, pé 0**, membro 0, juntas 0 |
| bowl +x remando 6 m/s | 5,82 → 0,01 m/s | passou | **shape 0, pé 0**, membro 0, juntas 0 |
| bowl −x remando 6 m/s | — | **não rodou** (congelado) | — |

- **Sobre a roda (≤ 1 mm):** o shape e o pé ficaram em 0 nos três casos medidos, contra 7,8 mm na vaga 13:55. O avaliador não tem coluna própria de roda; ele dá "ent 0" e não marcou roda enterrada.
- **A correção não ficou:** a etapa não chegou ao julgamento fica/desfaz, e o `fim()` a **desfez** ao parar. Skate.cs e RampaSuperficie.cs estão iguais ao HEAD.
- **Não rodaram:** a regressão (funbox +x, quarter sul) e as fotos limpas (F3).

**Quem congela o jogador** (diagnóstico novo `p01_quem_congela.cs`, nas duas paradas):
- O jogador fica no **fundo do bowl** (y −1,86) com `Pedalar{fase=Montando, Ativo=False}`. O dono do congelado é **Pedalar.cs:426** (`Montar` da bike), que põe `j.congelado = true` e não termina de montar.
- **Quem chama o `Montar` da bike depois do caso de skate não foi isolado.**
- É o mesmo congelado de 20 s da vaga 13:55, também logo depois de um caso do bowl.

**Fotos do bowl do alto** (folha `p01s4_skate_bowl_xp_vel_5_alto_SEQUENCIA.jpg`, aberta em tamanho real):
- Skatista e skate visíveis em todos os 16 quadros, sem a borda na frente.
- Sem balão, sem cartão de missão e sem tela de carregamento.
- **A HUD continua na tela:** barra de controles, minimapa, moedas e o retrato no canto. Religar só depois do PNG **não** resolveu.
- A causa da HUD continua desconhecida e precisa de investigação: os componentes da HUD podem não ser Canvas raiz, ou outra coisa desenha a HUD.

**Situação do pedido 1:** o skate sobe a funbox ±x e os quarters (vaga 13:55) e entra e sai do bowl com 0 mm em 3 de 4 casos, com a correção aplicada só durante o teste. Faltam:
- o 4º caso do bowl e a regressão, para a correção poder **ficar** no jogo;
- as fotos sem HUD;
- quem chama o `Pedalar.Montar` depois do caso de skate (o congelado).

## 25/11, 19:21–19:29 — um editor, um Play (correção do bowl já em Assets desde 15:57)
| caso | resultado | números |
|---|---|---|
| bowl +x rolando 5 m/s (15:39) | passou | borda 4,81 → mín 1,78 m/s; shape 0, pé 0 |
| bowl −x rolando 5 m/s (15:39) | passou | 4,64 → 1,55 m/s; shape 0, pé 0 |
| bowl +x remando 6 m/s (15:39) | passou | 5,82 → 0,01 m/s; shape 0, pé 0 |
| **bowl −x remando 6 m/s** | **passou** (99 quadros) | 5,82 → 0,09 m/s; shape 0, pé 0, membro 0, juntas 0 |
| funbox +x remando (regressão) | cruzou, passou | 7,21 → 5,79 m/s, 0,92 m |
| funbox +x rolando 4 m/s | voltou, passou | 3,68 m/s, 0,79 m |
| funbox −x remando | cruzou, passou | 7,13 → 5,61 m/s, 1,02 m |
| quarter leste remando | voltou, passou | 7,55 → 5,03 m/s, 1,81 m |
| **quarter sul W 4 (regressão)** | **falhou sem medida** | 8 quadros em 15,6 s, v = 0 em todos e s parado em −3,98 |

- **Queda no bowl:** nenhuma nos 4 casos. Os logs não têm nenhuma linha "QUEDA —" nem CAIU.
- **Quarter sul:**
  - O caso registrou só 8 quadros em 15,6 s, e o skate não saiu do lugar depois do "subir -> True" e da "partida W 4". Na rodada das 12:56 o mesmo caso subiu 0,70 m e voltou.
  - Causa provável: o jogo travou durante o caso (8 quadros em 15,6 s), não a rampa.
  - Não foi medido de novo no mesmo Play: a ordem chegou depois de o Play ter terminado.
- **Fotos sem HUD:** mandar a HUD para o monitor 8 só no quadro da foto funcionou. Conferi as folhas em tamanho real: sem HUD, sem balão, sem carregamento, com o skatista e o skate visíveis.
- **Correção do bowl:** **não commitada como pronta**, porque o quarter sul não passou. Ela continua aplicada em Assets desde 15:57.

## 25/11 20:18–20:24 — quarter sul, um Play (correção do bowl em Assets)
| tentativa | resultado | números |
|---|---|---|
| câmera de lado | sobe e volta, passou (66 quadros) | borda 4,36 → mín 0,06 m/s, altura 1,03 m |
| câmera de trás | sobe e volta, passou (76 quadros) | 3,15 → 0,17 m/s, 0,57 m |

- Nas duas: shape 0, pé 0, membro 0, juntas 0. Maior intervalo entre quadros 0,12 s; nenhuma TRAVADA, nenhuma QUEDA.
- A folha `p01s6_skate_quarter_sul_zn_W_4_lado_SEQUENCIA.jpg` saiu sem HUD, com o skatista e o skate visíveis.
- Com isso, a correção do bowl (S1+S2+S3, em Skate.cs e RampaSuperficie.cs) foi **commitada**.
- Pedido 1: o skate sobe e desce a funbox (±x), os dois quarters (leste e sul) e o bowl (±x, rolando e remando) com contato 0 mm e sem queda.
