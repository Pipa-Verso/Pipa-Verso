# T7 — ACEITE (CORRETOR) — Tirar TODO o Modo História / capítulos e toda missão com o Digo

## Fala do Eduardo (é a régua)
1. (10ª vez) "eu te mandei tirar todas as missões do começo que tem o digo, o digo fica só na porra da praça do vento, não é pra ter
   tutorial nem missão nenhuma com ele... ainda tem missão obrigatória com ele na compilação 27... Não quero mais essa porra de missão com o digo."
2. (escopo ampliado) "pode tirar todos os capítulos, essas missões não vão mais existir, tudo o que tiver de capítulo é pra tirar fora".

Prova do defeito (ANTES): 1.1.27, `referencias/v1_01.jpg` — HUD "MISSÃO ATUAL — Entre no Hall com o Digo" (= `cap01.json` l.248, missão 1.4
"O Hall") e dica "Segure Espaço para recolher a pipa — a missão continua com a pipa guardada" (`JogoCapitulo1.cs:228`, só aparece com
`historia.TemMissao` e `campanha.capitulo == "cap01"`). Ou seja: na 1.1.27 o MotorHistoria **carregou os capítulos**.

## Por que a tentativa de 11/12 (b1187471f, `tools/pedidos_2026-12-11/sem_digo/`) falhou — o que o CORRETOR já mediu
- Foi um **interruptor**, não remoção: `ModoJogo.MissoesDoDigo = false` / `SemCampanhaDigo`. cap01/cap02.json, JogoCapitulo1/2*, JogoPrologo*,
  JogoHall, MotorHistoria, marcadores "historia" continuaram no projeto e na build (`resources.assets` da 1.1.27 contém "Entre no Hall com o Digo").
- **Manteve de propósito o tutorial do Digo** (`JogoTutorialDigo.cs`, `Missao.PerguntarTutorialAposPrologo`, HUD "Fale com o Digo",
  `JogoDemo.cs:737` e `:976`, `JogoPrologo.cs:1419`) — o Eduardo disse "não é pra ter tutorial nem missão nenhuma com ele".
- A migração do save (`ModoJogo.TirarMissoesDoDigo`) só limpa na memória ao carregar; o save real do PC continua `cap01 / 1.2 / passo 1`
  (`jogador.json`, 12/12 21:10). Qualquer caminho que ligue os capítulos de novo retoma a missão.
- A 1.1.27 TEM o código novo (`global-metadata.dat` contém `TirarMissoesDoDigo`, `ComecarJogoNovo`, `IniciarDepoisDaCriacao`) e mesmo assim
  mostrou a 1.4. **A causa exata ainda não está provada** → item A0 abaixo obriga o FAZEDOR a achar e escrever a causa (arquivo:linha + log).
- Conclusão para o aceite: **interruptor/flag NÃO serve**. Tem que APAGAR (LEI "tirar = apagar"; LEI "sem remendo").

---

## A0. Causa escrita (obrigatório no PLANO/relatório do FAZEDOR)
- [ ] Explicar, com log (`[Historia] começa cap01/1.4 …` ou equivalente) e arquivo:linha, **por que a 1.1.27 carregou cap01** apesar de
      `MissoesDoDigo=false`. Sem causa escrita = REPROVADO (não aceito "agora apagou tudo, então some").

## A. Código e dados — grep sem resto (em `PipaVerse-Unity63/Assets`, rodado DEPOIS da mudança, saída colada no relatório)
Arquivos que têm de **não existir mais** (com os .meta):
- [ ] `Resources/Historia/capitulos/` (cap01.json, cap02.json) — pasta inteira.
- [ ] `Scripts/Historia/MotorHistoria.cs`, `EscolhaUI.cs` e o que for só da campanha (`EstadoCampanha.cs` só se nada mais usar; se ficar por
      causa do save, só com os campos de leitura para migração).
- [ ] `JogoCapitulo1.cs`, `JogoCapitulo2.cs`, `JogoCapitulo2Assinatura/Construcao/Corre/Desafio/Resenha.cs`.
- [ ] `JogoPrologo.cs`, `JogoPrologoCarretel.cs`, `JogoPrologoInstrucao.cs`, `JogoHall.cs` (a parte de missão; se o Hall for prédio da cidade,
      o prédio fica, a missão sai).
- [ ] `JogoTutorialDigo.cs` e `Missao.PerguntarTutorialAposPrologo` / `aoTutorialDigo` (o tutorial do Digo sai INTEIRO).
- [ ] Cutscenes da história (`JogoCutscenesIntro.cs`, `JogoCutscene.cs`, `Resources/Cutscenes/Cutscene1.mp4`, `Intro_21*.mp4`) — se o
      FAZEDOR achar que alguma não é da história, tem de dizer qual e por quê no PLANO (decisão do coordenador, não dele).
- [ ] `ModoJogo.MissoesDoDigo` / `SemCampanhaDigo` / `TirarMissoesDoDigo` (o interruptor) — substituído = apagado; no lugar só a migração do save (item C).
- [ ] `Resources/Historia/marcadores.json`: nenhum marcador `"tipo": "historia"` (hoje m1.1, m2.1, m3.1–m3.7) e nenhum `requer` "prologo"/"capNN".
- [ ] Assets só da campanha (cenário `Cenario/Prologo/`, sala `Interior_prologo_crianca` do Prólogo, falas/vozes só dos capítulos em
      `Demo/VozDigo.cs`/Resources) — lista no PLANO do que sai e do que fica com o motivo. O quarto do JOGADOR (`JogoQuartoDoJogador.cs`) FICA.
- [ ] Menu/HUD: nenhum botão/cartão "História", "Capítulo", "Continuar história", "Prólogo"; `HudUI` sem texto fixo de capítulo.

Greps que têm de voltar VAZIOS (fora de comentário de histórico e fora de `Editor/`):
```
grep -rn --include=*.cs  -E "MotorHistoria|CarregarCapitulos|historia\.Continuar|JogoCapitulo|IniciarPrologo|PrologoNaRua|TutorialDigo|PerguntarTutorialAposPrologo|MissoesDoDigo|SemCampanhaDigo|capitulosConcluidos" PipaVerse-Unity63/Assets
grep -rn -i -E "Fale com o Digo|com o Digo|o Digo vai|Entre no Hall|treinar a pipa com o Digo|Vá com o Digo" PipaVerse-Unity63/Assets --include=*.cs --include=*.json
grep -rn -E "\"cap0[0-9]\"|Historia/capitulos|\"tipo\": *\"historia\"" PipaVerse-Unity63/Assets --include=*.cs --include=*.json
find PipaVerse-Unity63/Assets -ipath "*capitulo*" -o -ipath "*prologo*" | grep -v "\.meta$"
```
Exceções permitidas (têm de ser listadas uma a uma no relatório): o Digo NPC da Praça do Vento (`JogoDesafioDigo.cs`, `DigoNovoVisual.cs`,
`DigoRoupaDoDia.cs`, `DigoGenies`, poses `pose_digo_*`), a estátua `EstatuaDigo` (cenário) e textos que NÃO são missão/tutorial/objetivo.
- [ ] **0 `error CS`** no `Editor.log` depois da cópia para Assets (com `so_play` = play=False, trava do .cs e da Unity, LEIS l.60–100).
- [ ] Um MonoBehaviour por arquivo continua valendo; cena com 0 blocos `--- !u!115`.

## B. Jogo NOVO no Play (save copiado e devolvido)
Teste: copiar `jogador.json`/`.bak` (LocalLow\Pipa Verse\Pipa Verse\save) para `t7_sem_digo/save_antes/`, apagar o save (jogo novo),
`sem_gravar → play_on → fundo_on`, Começar → criação → cidade. Fotos com `cap_tela.cs` em `production/qa/evidence/pedido-2026-12-12b/t7/`.
- [ ] B1 Começar: vai direto para a criação do personagem e depois para a cidade, SEM Prólogo, SEM quarto do Prólogo, SEM cutscene da história. Foto de cada tela.
- [ ] B2 Na cidade, 3 min andando: HUD **sem** cartão "Missão atual"; nenhuma dica de missão; nenhum "Fale com o Digo"; nenhum diálogo
      que se abre sozinho; nenhuma interação obrigatória. Fotos aos 0 s, 60 s, 180 s.
- [ ] B3 Mapa (M) e minimapa: nenhum marcador de história/capítulo/Digo-missão (foto do mapa aberto + lista de missões do mapa).
- [ ] B4 Log do Play (`Editor.log`): **0 linhas** `[Historia]`, `[Prologo]`, `cap01`, `cap02`, `TutorialDigo`. Trecho colado no relatório.
- [ ] B5 "Começar de novo" (Reiniciar) com um save já em jogo: mesmo resultado de B1–B4.

## C. Save EXISTENTE parado em missão de capítulo (save copiado e devolvido)
Fixtures (cópias editadas do save real, só em `t7_sem_digo/saves_teste/`, nunca o original):
`s1` = save real atual (`cap01 / 1.2 / passo 1`, prologoConcluido=true); `s2` = mesmo com `missao "1.4"` (a do Hall, a da foto);
`s3` = `prologoConcluido=false` (parado no Prólogo); `s4` = `cap02` em andamento (ex. 2.x); `s5` = `introConcluida=false` (cairia no tutorial do Digo).
Para cada um: pôr no lugar do save → Continuar → quarto do jogador → sair pela porta → cidade.
- [ ] C1 Nenhuma missão no HUD, nenhum "Fale com o Digo", nenhum Prólogo/cutscene (foto na calçada da G131 e 60 s depois).
- [ ] C2 Nada do resto se perde: nome, aparência, roupas, Réelo Coins/Rubis, itens/bag, pipas, bike, skate, rodaVila, diárias — `diff`
      dos campos antes/depois (só os campos de campanha podem mudar). O save regravado não volta a ter `missao`/`capitulo` preenchidos.
- [ ] C3 Carregar o MESMO save 2 vezes seguidas: igual (sem missão) — prova que não é só na memória.
- [ ] C4 Log: 0 `[Historia]` / `cap01` / `[Prologo]` nos 5 saves.
- [ ] Devolver o save original e conferir com `cmp` (saída no relatório).

## D. Digo só na Praça do Vento, como NPC
- [ ] D1 Teleporte para a Praça do Vento (`tel.sh ir` / `Missao.PRACA_VENTO`): o Digo está lá, parado/empinando, sem sombra (LEI NPC), foto
      inteira + zoom nas juntas (CLAUDE.md — biomecânica).
- [ ] D2 Varredura: nenhum outro Digo na cidade (Pracinha, Hall, G131, quintal/oficina). Contagem de objetos com "Digo" no nome em Play
      (só leitura) = 1 NPC (+ estátua de cenário, se ficar) e a posição dele dentro da Praça do Vento.
- [ ] D3 DECIDIDO (lei 12/12: "Digo só NPC, nenhuma missão com ele"): o relô/desafio do Digo SAI — a parte de missão/desafio de
      `JogoDesafioDigo.cs`, o marcador no mapa (`LinhasDigo`, `AtualizarMarcasDigo`) e qualquer HUD/convite dele. O Digo fica só como NPC parado
      ou empinando na Praça do Vento. Falar com ele (E) ou chegar perto não inicia nada (sem missão, desafio, tutorial, objetivo, marcador).
      Foto perto dele + foto do mapa sem marca do Digo; grep `LinhasDigo|AtualizarMarcasDigo|AtualizarTreinoDigo|relô` vazio no código de missão.

## E. Nada mais quebrado (regressão — LEIS l.659)
- [ ] E1 DECIDIDO (memória-lei: "missões diárias ficam"): as diárias funcionam no modo que o jogador usa depois da T3. Hoje
      `JogoMarcadores.cs:48` só liga `LigarDiarias()` no ONLINE — o aceite exige que liguem também fora dele (e as linhas `LinhasDiarias()` no
      mapa). A Dona Cida não pode mais depender de `requer: cap02`. Prova: foto da lista de diárias no mapa, uma diária contando e uma entregue.
- [ ] E2 DECIDIDO (briefing: "missões opcionais" continuam): as 6 missões do Otávio (A roda da Vila, M01–M06) FICAM como opcionais, liberadas
      SEM o tutorial do Digo (hoje dependem de `RodaVila.ConcluirTutorial`/`introConcluida`) e sem nenhuma fala ou passo `RodaVila.DIGO_*`
      (`DIGO_BORA`, `DIGO_PASSOS`, `DIGO_CAIU`, `DIGO_RELANCAR` apagados). Prova: jogo novo → M01 no mapa → iniciar → foto; grep `DIGO_` vazio.
- [ ] E3 Quarto do jogador: Continuar abre o quarto, sair pela porta leva à calçada da G131 (foto).
- [ ] E4 Lobby (T3): Entrar no mundo → Quarto funciona; nenhum cartão História/Capítulo (foto).
- [ ] E5 Pipa e corte (T1): empinar, linhas cruzadas terminam em corte com som (LEIS l.1202–1208) — 1 corte filmado/fotografado.
- [ ] E6 Lojas (Reelo Pipas com aba Rabiolas, Wear, Bikes), bag/inventário, Dona Cida (`JogoBoasVindas.cs` não pode depender de
      `MotorHistoria.EmMissao` apagado).
- [ ] E7 Online: entra na cidade igual a antes (save `jogador_online.json` copiado e devolvido).
- [ ] E8 `git status PipaVerse-Unity63/ProjectSettings` limpo; 0 `error CS`; 0 exceção nova no log do Play (`NullReference` por algo apagado).
- [ ] E9 Os 19 itens aprovados do pedido 11/12 e as outras tarefas 12-12b não foram tocados (git diff só nos arquivos listados no PLANO).

## F. Prova no JOGO COMPILADO (LEI 12/12 pipa-verse-sem-capitulos) — obrigatória antes de dizer ao Eduardo que "saiu do jogo"
A falha de 11/12 foi editor e build divergirem (hoje `Missao.cs` DIFERE entre `PipaVerse-Unity63` e a cópia `D:/Pipa Verse/PipaVerse-Web`).
- [ ] F1 (já nesta tarefa) A cópia `D:/Pipa Verse/PipaVerse-Web` tem os mesmos arquivos: `cmp` de TODOS os .cs e .json tocados (saída no
      relatório) e `find` sem nenhum `cap01`/`cap02`/`JogoCapitulo*`/`JogoPrologo*`/`JogoTutorialDigo*`/`MotorHistoria*` na cópia.
- [ ] F2 (na próxima build ordenada pelo Eduardo) `grep -a -c` em `PipaVerse_Data/resources.assets` e `il2cpp_data/Metadata/global-metadata.dat`
      por `Entre no Hall`, `Fale com o Digo`, `MotorHistoria`, `TirarMissoesDoDigo` → resultado 0 em todos.
- [ ] F3 (na mesma build) rodar o .exe com jogo novo e com o save `s2` (missão 1.4 do Hall), save copiado e devolvido: fotos da cidade sem
      missão e `Player.log` sem `[Historia]`, `[Prologo]` ou `cap01`.
Build/.exe continua só com ordem do Eduardo (ninguém compila por causa da T7). Mas a T7 NÃO fecha como "saiu do jogo" sem F1 e, quando houver
build, sem F2 e F3. Até lá o status máximo é "feito e provado no editor; falta conferir na próxima build".

## Veredito
APROVADO só com TODOS os itens marcados (A0, A–E e F1; F2–F3 na próxima build), cada um com foto/log/grep no relatório e em
`production/qa/evidence/pedido-2026-12-12b/t7/`. Qualquer missão, desafio, objetivo, marcador ou fala obrigatória com o Digo, ou qualquer
resto de capítulo = REPROVADO.
