# T28: teclas das manobras em Q, E, R, T (22–23/11/2026). FEITO e provado no Play (31/31)

**Pedido:** "Pra usar essas habilidades, tá lá na puta que pariu no teclado... Vai colocar no Q, E, R, T... como League of Legends, Dota."

## O que era
Nos quadros do vídeo aparecem os 4 círculos de manobra em volta do minimapa, com as letras J, I, K, L. As teclas vinham de 20/10, de um pedido anterior dele. Elas ficam do lado direito do teclado, e por isso a mão sai do WASD. O mesmo arco serve para bike, skate e pipa.

As 4 teclas vêm de um lugar só: `Entrada.TECLAS_MANOBRAS`. O HUD, os seletores, o inventário, a ajuda (H) e as dicas leem as letras dali. Por isso, todos os textos passaram a mostrar Q E R T sozinhos.

## O que mudou
- **`Entrada.cs`:** `TECLAS_MANOBRAS = { Q, E, R, T }`, nesta ordem (vagas 1–4).
- **Conflitos resolvidos, só no modo em que batiam:**
  - **E na bike e no skate:** antes o E servia para DESCER. Descer foi para o **F**, que em cima da bike ou do skate não fazia nada. Subir continua no E, porque a pé o E não é vaga. No controle (X) e no toque ("interagir") nada mudou, porque lá não há vagas. Código: `JogoDemo.DescerApertado` e os textos "F  descer da bike/do skate".
  - **E empinando ou na porta do elevador de bike:** quando a tela mostra "E  ação" (loja, missão, resgate, elevador), o E faz a ação e a vaga 2 não dispara. Fora disso, o E é a manobra. Assim nenhuma missão ou loja perde o E. Código: `JogoManobras.EDaInteracao`.
  - **Q dos moradores ("Q falar"):** de bike, de skate ou empinando, o Q é a vaga 1, e o "Q falar" fica só a pé. Código: `VidaNpc.cs`, que agora também confere `EsporteTeclas.Manobras`.
  - **R e T:** não tinham nenhum uso no jogo; procurei em todos os scripts de jogo de Assets. O Z continua recolhendo e o F continua soltando e recolhendo a pipa.
  - **J e K da luta:** a guarda de 20/10 ficou como estava. De bike, de skate ou empinando, a luta continua sem pegar objeto (J) e sem coronhada (K). A pé, J e K seguem como sempre.
- **Textos:**
  - a ajuda (H) agora diz "E interagir / subir na bike ou no skate · F descer deles" e, nas manobras, "com "E  ação" na tela, o E faz a ação";
  - as dicas de subir na bike e no skate dizem "F  descer";
  - os comentários "J I K L" viraram "Q E R T" em Skate.cs, JogoSkate.cs, BarraManobras.cs, InventarioManobrasBag.cs, AjustesBike.cs, Inventario.cs, JogoDicaPipaCeu.cs, Jogo.cs, EsporteTeclas.cs, Arremesso.cs, EntradaLuta.cs e dica_pipa_ceu.json. Só comentários: o código desses arquivos não mudou.

**Arquivos alterados** (em `PipaVerse-Unity63/Assets/PipaVerse/`):
- Scripts: Entrada.cs, JogoManobras.cs, JogoDemo.cs, Mundo/VidaNpc.cs, UI/HudUI.cs, Jogo.cs;
- só comentários: Skate.cs, JogoSkate.cs, UI/BarraManobras.cs, Demo/InventarioManobrasBag.cs, Bike/AjustesBike.cs, Demo/Inventario.cs, JogoDicaPipaCeu.cs, Basquete/EsporteTeclas.cs, GTA4/Luta/Arremesso.cs, GTA4/Luta/EntradaLuta.cs, Resources/Hud/dica_pipa_ceu.json.

As cópias de antes estão em `tools/pedidos_2026-11-22/t28_teclas_manobras/antes/`. Mexi no Skate.cs só nos comentários, com a trava de código e por troca pontual (`troca.py`).

## Prova no Play (por setores, na cidade)
Script: `tools/pedidos_2026-11-22/t28_teclas_manobras/t28_prova.cs`. As teclas são apertadas de verdade no Input System, e o jogo lê pelo caminho normal: Entrada → JogoManobras → Pedalar, Skate e ManobraPipa. Resultado completo em `prova.txt`: **31 OK, 0 FALHA**.

| teste | resultado |
|---|---|
| HUD da bike, do skate e da pipa | os 4 círculos aparecem com **Q E R T** |
| Bike (vagas: hop_180, endo, one_hander, manual) | Q → hop_180, E → endo, R → one_hander, T segurado → manual, a 4,5 m/s; continua na bike |
| Skate (vagas: kickflip, pop_shove_it, heelflip, manual) | Q → kickflip, E → pop shove-it, R → heelflip, T → manual; continua no skate |
| Pipa (vagas: dar_tapa, braçada, retão, cabeçada) | Q → dar tapa, E → braçada, R → retão, T → cabeçada; pipa voando |
| J, I, K, L nos 3 modos | nada acontece |
| E na bike e no skate | faz a manobra e NÃO desce |
| F na bike e no skate | desce, e a pipa não sai da mochila |
| E a pé perto da bike ou do skate | sobe, como antes |
| Empinando com um ponto de interação perto | o E faz a ação e não faz manobra; sem o ponto, o E faz a braçada |
| R e T a pé | sem efeito: 0,00 m andados, sem gesto, pipa guardada |
| "Q falar" | desligado empinando e de volta a pé |

**Fotos** em `production/qa/evidence/pedidos_2026-11-22/t28_teclas_manobras/`:
- `t28_hud_bike.png`, `t28_hud_skate.png`, `t28_hud_pipa.png` (tela inteira) e `*_zoom4x.png` (o arco ampliado, com as letras Q E R T legíveis);
- `t28_bike_Q_hop_180.png`, `t28_skate_Q_kickflip.png`, `t28_pipa_Q_dar_tapa.png`.

O cartão "Clique para jogar" aparece nas fotos porque o editor não estava em foco durante o teste. No jogo ele some no primeiro clique.

**Rodadas que falharam antes** (`prova_rodada1..4.txt`): as falhas eram do roteiro de teste, não do jogo.
- O skate saiu da reta.
- O F simulado no editor chegava duas vezes e recolhia a pipa.
- Dar linha frouxa derrubava a pipa.
- A pipa perdida numa rodada foi para a loja, só na memória, e as rodadas seguintes não tinham pipa.

Corrigi o roteiro e reiniciei o Play. A rodada final passou inteira.

**Save do Eduardo:** devolvido idêntico. `cmp` deu igual e o md5 é 5e2f9d401ff689a8586e90df1911060b. Os testes rodaram com `EstadoDemo.SemGravar`. O ProjectSettings não mudou.

## Falha minha de processo
Gravei os 16 .cs e o .json em Assets entre 20:26 e 20:31 de 22/11 só com a `.trava_codigo`, sem a `.trava_unity`, enquanto o T23 estava com ela. Já avisei o coordenador. Depois disso, gravei e testei só com a trava do Unity, pela fila. Ao soltar a trava, apaguei a linha do T28 de `tools/.fila_unity.txt`.

## O que sobrou
- Nada do pedido.
- A tela de "como comprar" e as fotos antigas da loja podem ainda mostrar J I K L em imagens prontas. As que vêm de código já mostram Q E R T.
