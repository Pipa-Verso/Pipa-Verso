# T7 — PLANO (FAZEDOR) — apagar todo o Modo História/capítulos e toda missão/tutorial com o Digo

Data: 12/12/2026 (noite). Só investigação. **Nada foi gravado no Unity nem em `Assets/`.** Arquivos desta pasta: `PLANO.md`,
`mapa/refs.py` (mapa de dependências, só leitura), `mapa/sai.txt`, `mapa/refs_1.txt`, `mapa/refs_filtrado.txt`.

## 0. O que o Eduardo mandou (régua)
1. "eu te mandei tirar todas as missões do começo que tem o digo, o digo fica só na porra da praça do vento, não é pra ter tutorial nem
   missão nenhuma com ele... ainda tem missão obrigatória com ele na compilação 27... Não quero mais essa porra de missão com o digo."
2. Escopo ampliado: "pode tirar todos os capítulos, essas missões não vão mais existir, tudo o que tiver de capítulo é pra tirar fora".
3. Coordenador: o relô/desafio do Digo na praça também sai; o Digo fica só como NPC na Praça do Vento. As missões do Otávio (M01–M06)
   ficam opcionais e sem falas do Digo. As diárias ficam como estão hoje: não mudo quando elas ligam. A cópia PipaVerse-Web fica igual
   à fonte (F1). O ACEITE do corretor (`ACEITE.md`, itens A0–E9) faz parte deste plano.

Leis que valem: tirar = APAGAR, nunca desligar ou esconder (feedback-tirar-e-apagar); substituído = apagado (feedback-substituido-apagado);
sem remendo (LEIS l.1010); certo de primeira (l.46); travas de .cs, trava do Unity, fila, Play com o save copiado e devolvido (l.60–100);
sem regressão (l.659); um MonoBehaviour por arquivo; nunca build; ProjectSettings revertidas.

## 1. A0: por que a "1.1.27" mostrou "Entre no Hall com o Digo"

### 1a. O que eu medi
- **O código da 1.1.27 NÃO consegue começar missão de capítulo.** Conferi no C++ gerado pelo IL2CPP dessa build
  (`D:/Pipa Verse/PipaVerse-Web/Build/Pipa-verse-1.1.27/PipaVerse_BackUpThisFolder_ButDontShipItWithYourGame/il2cppOutput/`):
  - `Assembly-CSharp__2.cpp:56298–56314` (`Jogo.IniciarDemo`): `if (ModoJogo.get_SemCampanhaDigo()) goto IL_078a` → `LigarMarcadoresMissao`.
    Só sem isso ele chega em `MotorHistoria_CarregarCapitulos` e `RegistrarEventosCapitulo1`. É a **única** chamada de
    `CarregarCapitulos` na build.
  - `Assembly-CSharp__10.cpp:16744–16768`: `SemCampanhaDigo = Online || !MissoesDoDigo`. Nenhum código grava `___MissoesDoDigo = `
    (grep vazio), então ele fica false e `SemCampanhaDigo` fica true.
  - Sem capítulos carregados, `MotorHistoria.Continuar()` não acha missão. Daí `TemMissao` fica false e o HUD não mostra a dica
    "Segure Espaço… a missão continua" (`JogoCapitulo1.cs:218-231`, que nem é ligada, porque `RegistrarEventosCapitulo1` não roda).
  - O save também é limpo ao carregar: `EstadoDemo.cs:115` (`ModoJogo.TirarMissoesDoDigo`) zera `missao` e `capitulo` e regrava (`migrar`).
- **O jogo que o launcher distribui é outro, mais antigo.** `https://downloads.pipa-verso.com/canal/estavel.json` aponta a versão
  `0.1.0`, e o manifesto dela é de `criado_em 2026-12-03T17:29:58Z`. O `global-metadata.dat` dessa versão (sha256 `fdf07166…`, baixei
  para o scratchpad) tem `TirarMissoesDoDigo` = 0 ocorrências e `SemCampanhaDigo` = 0, ou seja, é **anterior a 11/12** e carrega o
  Cap. 1 inteiro. O da 1.1.27 (sha256 `9ef7b8a4…`) tem os dois. O `GameAssembly.dll` também difere (`143b1f5d…` contra `6774238d…`).
  O instalador do launcher (`PipaVerso_Instalador.exe`) está na Área de Trabalho do Eduardo.
- Pelos quadros do vídeo (`v1_01`–`v1_05`), o save dele estava no Cap. 1 (850–940 Reelo Coins, e não os 20 000 de um jogo novo da
  1.1.27). A missão 1.4 "O Hall" (`cap01.json:248`) só existe para quem passou da 1.1 à 1.3, e isso só é possível num executável que
  carrega os capítulos.

### 1b. Causa (com o grau de certeza)
- **Causa principal, provada pelo binário:** o executável que mostrou a 1.4 não roda o código da 1.1.27. Na 1.1.27 é impossível chegar
  a `historia.TemMissao`. O candidato concreto é a versão `0.1.0` do launcher (03/12, sem a mudança de 11/12), que o launcher instala e
  mantém atualizada. **Ainda falta provar** qual executável ele abriu. Isso só se fecha com o `Player.log` do PC dele
  (`%USERPROFILE%\AppData\LocalLow\Pipa Verse\Pipa Verse\Player.log`, linha `[Historia] começa cap01/1.x`, e a pasta do .exe no
  cabeçalho), ou perguntando por onde ele abriu. Neste PC o `Player.log` é de 06/12, então ele não jogou aqui. **Ponto para o
  coordenador.**
- **Por que a tentativa de 11/12 falhou, mesmo assim:**
  1. Foi um **interruptor** (`ModoJogo.MissoesDoDigo = false`), não uma remoção. cap01/cap02.json, MotorHistoria, JogoCapitulo*,
     Prólogo, Hall-missão e marcadores de história continuaram no projeto e na build. Qualquer executável sem o interruptor (o do
     launcher, ou um que volte a ligar a flag) traz tudo de volta. Isso fere a LEI "tirar = apagar".
  2. **O tutorial do Digo foi mantido de propósito.** O cabeçalho do `build_rapido.sh` de 11/12 diz: "ficam o tutorial do Digo, as 6
     missões do Otávio e o relô do Digo". Na 1.1.27 continuam o "Fale com o Digo", `Missao.PerguntarTutorialAposPrologo`
     (`JogoDemo.cs:737`, `:976`), o bloqueio "Guarda a pipa! O Digo vai te ensinar na praça." (`Jogo.cs:914`), "Primeiro fala com o
     Digo, ele tá te esperando!" (`JogoDemo.cs:1229`, `JogoInteriores.cs:67`, `:235`) e o relô com o marcador "D · Digo" no mapa
     (`JogoDesafioDigo.cs:90`). O Eduardo tinha dito "não é pra ter tutorial nem missão nenhuma com ele".
  3. A build nova nunca foi publicada no launcher. Enquanto o canal `estavel` apontar a 0.1.0, quem abre pelo launcher continua no Cap. 1.
     **Ponto para o coordenador e o Eduardo:** publicar uma build é ordem dele, e build não faz parte desta tarefa.
- **Como não repetir:** apagar de verdade (seção 3), sem flag nenhuma. O save antigo carrega sem os campos de campanha, porque o
  `JsonUtility` ignora chave que não existe mais na classe (seção 5). No fim, um grep que tem de voltar vazio (seção 7A). Na próxima
  build, o coordenador confere o `global-metadata.dat` (0 `MotorHistoria`, 0 `cap01`) antes de entregar.

## 2. Mapa completo (grep em `PipaVerse-Unity63/Assets`, feito)
Comandos: `grep -rl -i digo` (≈ 90 .cs), `grep Entre no Hall|recolher a pipa`, e o mapa de símbolos `mapa/refs.py`. Ele lista cada
símbolo definido nos arquivos que saem e quem fora deles o usa; o resultado está em `mapa/refs_filtrado.txt`, 130 usos em 50 arquivos.
Fora de `Scripts/` (Editor etc.), nenhum .cs usa símbolo da história (grep vazio).

Caminhos que levam a missão/tutorial/cena com o Digo ou a um capítulo:
| # | Caminho | Onde |
|---|---|---|
| 1 | Carregar os capítulos e registrar os eventos | `JogoDemo.cs:221-238` → `MotorHistoria.CarregarCapitulos` (Resources/Historia/capitulos) |
| 2 | Continuar com missão salva | `JogoDemo.cs:735` `historia.Continuar()` |
| 3 | Marcador de história no mapa (pisar = começa) | `JogoMarcadores.cs:37,45,57,81` + `marcadores.json` m1.1, m2.1, m3.1–m3.7 |
| 4 | Jogo novo → Prólogo / cutscene | `JogoDemo.cs:968,987-989` (`IniciarPrologo`, `JogoNovoComCutscene`), `TelaAbertura.cs:147` |
| 5 | Prólogo na rua | `JogoDemo.cs:251-256` (`irDiretoParaPrologo`, `ContinuarPrologoNaRua`), `JogoPrologo.cs` |
| 6 | Tutorial do Digo | `Missao.PerguntarTutorialAposPrologo` / `aoTutorialDigo` (`Missao.cs:143-174`), `JogoDemo.cs:238,737,976`, `JogoTutorialDigo.cs` |
| 7 | Bloqueios "fale com o Digo primeiro" | `Jogo.cs:912-914` (`PipaLiberada`), `JogoDemo.cs:1227-1229,1326`, `JogoInteriores.cs:65-67,234-235`, `JogoInstrucaoLoja.cs:82` |
| 8 | Relô do Digo (desafio, aposta, marcador "D · Digo") | `JogoDesafioDigo.cs` (LigarDesafioDigo, AtualizarMarcasDigo, ConversaDesafioDigo, DesafioDigo…) |
| 9 | Cutscenes da história | `JogoCutscene.cs` (Cutscene1 ao começar), `JogoCutscenesIntro.cs` (P3, 21a, 21b, 25), `CutsceneVideo.cs` |
| 10 | Hall com o Digo (missão 1.4) | `JogoHall.cs:22-23,114-150` (`seguirDigoDestino`, `LevarDigoPelaPortaHall`) |
| 11 | Vida zerada → reinicia missão | `JogoVida.cs:67-70,300-316` (`AoReiniciarMissao`, `PontoDeReinicio`, `ReiniciarMissao`) |
| 12 | Save antigo com campanha | `EstadoDemo.cs:95-160` (campanha, TirarMissoesDoDigo), `RodaVila.Migrar` (`RodaVila.cs:250`) |
| 13 | Online "sem história" | `ModoJogo.PrepararEstadoOnline` (mexe em `campanha`) |
| 14 | Otávio dependendo do tutorial do Digo | `RodaVila.cs:19-22,162-173,250-299` (tutorialFeito, DIGO_*), `JogoRodaVila.cs:55,116`, `JogoRodaVilaDuelo.cs:220`, `JogoRodaVilaCeu.cs:80-81`, `JogoRodaVilaVento.cs:58` |
| 15 | Digo seguindo/acenando para o jogador | `Jogo.cs:985-1006` (`AtualizarDigo`, que só olha e acena e não puxa missão); `Missao.cs:25-26,132-168` (`digo` do Prólogo) |

## 3. O que vai ser APAGADO (arquivo inteiro + .meta), na fonte e na cópia PipaVerse-Web
Scripts (`Assets/PipaVerse/Scripts/`):
- `JogoCapitulo1.cs`, `JogoCapitulo2.cs`, `JogoCapitulo2Assinatura.cs`, `JogoCapitulo2Construcao.cs`, `JogoCapitulo2Corre.cs`,
  `JogoCapitulo2Desafio.cs`, `JogoCapitulo2Resenha.cs`
- `JogoPrologo.cs`, `JogoPrologoCarretel.cs`, `JogoPrologoInstrucao.cs`, `UI/InstrucaoEnredo.cs` (só o Prólogo usa)
- `JogoTutorialDigo.cs`, `JogoDesafioDigo.cs` (relô; o que é do NPC vai para o arquivo novo da seção 4)
- `JogoCutscene.cs`, `JogoCutscenesIntro.cs`, `CutsceneVideo.cs`
- `JogoTrabalhoPipa.cs` (animações de trabalho na pipa: só o Cap. 2 chama `TrabalhoComecar`)
- `Historia/MotorHistoria.cs`, `Historia/EscolhaUI.cs` (só o motor usa; `PercursoTeste.cs:273` tem um teste dele e esse trecho também
  sai), `Historia/OficinaUI.cs`, `Historia/EditorSimboloUI.cs`, `Historia/EstadoCampanha.cs` (`Carteira` sai dele para o arquivo próprio
  da seção 4)
- `ModoJogo.cs`: só o interruptor sai (`MissoesDoDigo`, `SemCampanhaDigo`, `TirarMissoesDoDigo`). O resto do arquivo (História ×
  Online) fica, porque é da T3/lobby.
- Lixo de patch que está em Assets: `JogoDemo.cs.orig`, `JogoDemo.cs.rej`, `Demo/MenuInicial.cs.rej`, `Demo/QualidadeAuto.cs.rej` (+ .meta)
- `TesteQuarto.cs` e `TesteGuardaRoupa.cs` **só nas linhas** que usam ganchos de teste do Prólogo (`Teste*` de `JogoPrologo.cs`): passam a
  usar os do quarto, que ficam (seção 4).

Dados e assets (`Assets/PipaVerse/Resources/`):
- `Historia/capitulos/` (cap01.json, cap02.json) — a pasta inteira
- `Historia/marcadores.json`: apagar as entradas m1.1, m2.1, m3.1–m3.7 (`"tipo": "historia"`). `dona_cida` e o resto ficam.
- `Cutscenes/` inteira (Cutscene1, Intro_P3/21a/21b/25; 98 MB)
- `Prologo/` (foto_equipe, foto_na_mao_quadros, pose_segurar_foto, pose_t15_*) e `foto_na_mao_quadros.json` da raiz, se ninguém mais
  carregar (confiro com grep do nome antes de apagar)
- `TrabalhoPipa/` (malhas do T15)
- `GeniesNpcs/hist_bia*`, `hist_bruninho*`, `hist_vila_1..4*` (personagens só do Cap. 2; usados só em JogoCapitulo2*.cs)
- `VozDigo/`: saem os áudios só de tutorial e missão (`chamando_tutorial.wav` e os de `falas/<código>` dos capítulos). Os `aleatoria_*`
  ficam, porque o NPC da praça usa. A lista exata sai do grep de cada nome usado em `VozDigo.cs`/`Dialogo.cs` depois das remoções.

**Fica, com o motivo:**
- `Cenario/Prologo/Quarto_Crianca.glb` e `carretel_v3.glb`: o `Quarto.unity` (quarto do jogador) usa por GUID (102 e 6 referências).
  `Caixa_Prologo/` e `Comprimido/` têm 0 referências nas duas cenas: apago, depois de conferir por GUID também os prefabs.
- `Resources/Historia/pontos.json` e `Jogo.PontoHistoria`: as diárias (`JogoDiarias.cs:63`), os marcadores (`JogoMarcadores.cs:41`) e o
  Otávio (`RodaVila.cs:84`) usam. Não é capítulo.
- `JogoHall.cs`: as portas "E entrar no Hall da Fama" são do prédio da cidade, não de missão. Sai só a parte da missão 1.4 e do Digo
  (seção 4).
- `JogoQuartoDoJogador.cs`, o quarto do jogador e a cena `Quarto.unity`.
- Oficina do quintal do Digo (cenário na cidade, `Bairro_Vila/Oficina_Quintal_G125`): é cenário, não missão. **Não mexo** (não foi pedido).
  Se o coordenador entender que "tudo que só eles usam" inclui o cenário, vira um item separado.
- Diárias (`JogoDiarias.cs`, `Diarias/*`), lojas, lobby (T3), pipa e corte (T1), Otávio M01–M06 (sem o Digo), `SimboloPipa.cs` (desenha o
  símbolo das pipas que já existem nos saves).

## 4. O que vai MUDAR (edição mínima, com a trava de cada .cs) — o código que fica
O ponto que exige cuidado: **`JogoPrologo.cs` tem a infraestrutura do quarto do jogador**. Hoje o quarto É a sala do Prólogo. O mapa
achou estes usos de fora: `NoQuarto`, `SistemasDoQuarto`, `TomarEstadoDoQuarto`, `IrParaCidadeDoQuarto`, `EntradaDoQuarto`,
`salaPrologo`, `interativosPrologo`, `CameraNoQuarto`, `SemPuloNoQuarto`, `CorpoNaFoto`, `InterativoDoE`, `VentoAtual`,
`JA_SOLTOU_PIPA`, `campoTexto` e os ganchos `Teste*`. Eles são usados por `Jogo.cs`, `JogoDemo.cs`, `JogoQuartoDoJogador.cs`,
`JogoCenasLoja.cs`, `JogoDicaCorrer.cs`, `JogoManobras.cs`, `JogoVida.cs`, `Historia/AlinharAoVento.cs`, `Historia/FolhasNoVento.cs`,
`TesteQuarto.cs` e `TesteGuardaRoupa.cs`.
- **Novo `JogoQuarto.cs`** (partial `Jogo`, sem MonoBehaviour novo): recebe **sem mudar uma linha de lógica** só esses membros do quarto
  e das ferramentas gerais. O resto do `JogoPrologo.cs` (caixa, foto, telefone, carretel do Prólogo, criação no espelho do Prólogo,
  reencontro na rua, pergunta do Digo) é apagado junto com o arquivo.
- **Novo `Historia/Carteira.cs`**: a classe estática `Carteira`, copiada sem mudança de dentro do `EstadoCampanha.cs`.
- **`EditorSimboloUI.Simbolo`** (o tipo que lê o símbolo gravado nas pipas) vai para dentro de `SimboloPipa.cs`, sem mudança. Senão as
  pipas com símbolo, nos saves que já têm uma, perdem o desenho (regressão).
- **`DirVento`** (de `JogoCapitulo2Corre.cs`, usado pelo Otávio em 6 arquivos) vai para `JogoRodaVilaVento.cs`. **`DicaCaida`,
  `DicaSoltar` e `DicaRelancar`** (de `JogoTutorialDigo.cs`, usados pelo Otávio) vão para `JogoRodaVilaVento.cs` / `JogoRodaVilaCeu.cs`.
  São as dicas de controle da pipa, sem fala do Digo.
- **`MotorHistoria.EmCena`** (a trava "cena tocando", lida em 12 arquivos: bike, loja, diárias, perseguição, dicas, recolher à noite…):
  sem história nada liga essa trava, só o Otávio (`JogoRodaVila.cs:330-333`). Ela vira um `static bool EmCena` do próprio `Jogo`
  (`JogoRodaVila.cs`), com o mesmo comportamento. `MotorHistoria.EmMissao` (lido em `Dialogo.cs:308`, `JogoBoasVindas.cs:100`,
  `JogoDiarias.cs:100,113,605`, `JogoMarcadores.cs:66`, `JogoDesafioDigo`, `JogoPerseguicao.cs:32`) sai: a condição fica como hoje,
  quando nunca há missão de capítulo (`EmMissao` = `EmCena`).
- **`JogoDemo.cs`**: sai o bloco do `MotorHistoria` (221-238; fica só `LigarMarcadoresMissao()` e o `missao.aoTutorialDigo` sai). Saem
  `irDiretoParaPrologo`/`PrologoNaRua` (251-256), o `historia.Continuar` e o tutorial do `ContinuarExplorando` (735-739: sobra
  `missao.IniciarLivre()`), `IniciarPrologo` (727 e 987) e `JogoNovoComCutscene` (987-989: jogo novo = criação → cidade livre), além de
  976 (`PerguntarTutorialAposPrologo`) e 1227-1229/1326 (`PipaLiberada` sempre liberada). `estado.campanha` em 809 sai.
- **`Jogo.cs:912-914`**: o ramo "Guarda a pipa! O Digo vai te ensinar na praça." sai (`PipaLiberada` sempre liberada).
  `AtualizarDigo` (985-1006) fica: só olha e acena de perto, é comportamento de NPC.
- **`JogoInteriores.cs:65-67, 234-235`** e **`JogoInstrucaoLoja.cs:82`**: sai o bloqueio "Primeiro fala com o Digo" (`introConcluida`).
  As lojas abrem como já abrem para quem passou da introdução.
- **`Demo/Missao.cs`**: saem `aoTutorialDigo`, `PerguntarTutorialAposPrologo` (143-174) e a entrada de campanha (135-142). `digo`/`digoP`
  ficam (o NPC da praça usa).
- **`JogoHall.cs`**: saem `seguirDigoDestino`, `LevarDigoPelaPortaHall` e o "levar o Digo junto" (114-150). As portas ficam.
- **`JogoVida.cs:67-70, 300-316`**: sai o reinício de missão. Vida 0 = volta para a frente de casa, que é o ramo "sem missão" de hoje.
- **`JogoMarcadores.cs`**: saem as linhas da história (45), o `req == "prologo"/"capNN"` (57) e o `historia.Continuar` (81), que fica só
  "em breve" / diária. O filtro `tipo == "historia"` (37) sai junto com as entradas do json. **As diárias continuam ligando exatamente
  onde ligam hoje.**
- **NPC do Digo na praça: novo `JogoDigoPraca.cs`** (partial `Jogo`). Recebe do `JogoDesafioDigo.cs`, sem mudança, só: achar o posto na
  borda da Praça do Vento (`AcharPostoDigoPraca`), mudar de lugar fora da vista (`DigoEscondido`, `WarpDigo`), olhar para o jogador e,
  chegando perto, a saudação + uma fala solta com a voz gravada (`aleatoria_*`) no balão, **sem cartão de aceitar/recusar, sem aposta,
  sem marcador no mapa e sem HUD de missão**. **Ponto para o coordenador:** se "só NPC" quer dizer sem fala nenhuma, a saudação também
  sai; o padrão do plano é ficar com ela, como os outros NPCs que falam no balão.
- **Otávio** (`Historia/RodaVila.cs`, `JogoRodaVila*.cs`): saem `DIGO_BORA`, `DIGO_PASSOS`, `DIGO_CAIU`, `DIGO_RELANCAR`, `TUTORIAL_FIM`
  e `PONTO_TUTORIAL`. `tutorialFeito`/`tutorialOpcional` saem da lógica: a M01 fica liberada desde o começo (`etapa` mínima 1), que é o
  que acontece hoje depois do tutorial. A `JogoRodaVila.cs:55,116` deixa de esperar `tutorialDigoAtivo`. Os campos ficam só na leitura
  do save antigo (o JsonUtility ignora os que somem).
- **`EstadoDemo.cs`**: sai o campo `campanha` e a migração v1→v2 deixa de tocar nele (o `tutorialBasico` sai). Saem as 3 chamadas de
  `TirarMissoesDoDigo` (115, 145, 160). `MigrarFisico` (o "já passou do Prólogo" usa `campanha.prologoConcluido`) passa a ler esse valor
  do JSON cru (`j["campanha"]?["prologoConcluido"]`), só para a migração do físico de saves antigos. Sem isso, um save antigo seria
  obrigado a escolher o físico de novo (regressão).
- **Outros usos de `estado.campanha`** (`JogoBasquete.cs` 4, `JogoDiarias.cs` 3, `JogoRodaVilaConvites.cs` 2, `JogoDicaPipaCeu.cs` 2,
  `JogoInstrucaoLoja.cs` 2, `PercursoTeste.cs` 2, `JogoPerseguicao.cs` 2, `Online/ModelosOnline.cs`, `FutebolPES/PeladaPES.cs`,
  `Basquete/Basquete.cs`, `JogoDicaCorrer.cs`, `JogoQuartoDoJogador.cs`, `ModoJogo.cs`): cada um é lido no momento de editar e trocado
  pela resposta de hoje com a campanha vazia (sem missão, Prólogo concluído). Os trechos exatos vão para o relatório com o antes e o depois.
- **`TelaAbertura.cs:147`**: `Comecar`/`ComecarDeNovo` → CIDADE, como hoje. Este arquivo e o `MenuInicial.cs` também são da **T3
  (lobby)**: mexo só nessa linha, com a trava `travas/TelaAbertura.cs`. Se a T3 estiver com ela, espero. Botões "História"/"Capítulo"
  saem pela T3 (o plano aprovado dela tira o cartão História/Online). Eu confiro que não sobrou nenhum.

Total estimado: **24 .cs apagados, 3 .cs novos (JogoQuarto, Carteira, JogoDigoPraca), cerca de 30 .cs editados**. Vários já estão com
"M" no git por outras tarefas (Jogo.cs, JogoCapitulo1.cs, Missao.cs, Dialogo.cs, MenuInicial.cs…). Cada edição: trava do arquivo
(`tools/pedidos_2026-12-12b/travas/<Arquivo>`), reler do disco, Edit pontual, soltar.

## 5. Save existente
- O `JsonUtility.FromJson<EstadoDemo>` ignora chave sem campo: o bloco `"campanha"` do save antigo deixa de ser lido, sem exceção. No
  próximo `Salvar()` ele some do arquivo. O resto (nome, aparência, roupas, Coins/Rubis, itens, bag, pipas, bike, skate, rodaVila,
  diárias) não é tocado.
- Save no Prólogo (`prologoConcluido=false`): hoje cairia no Prólogo. Depois disso, não existe Prólogo: Continuar = quarto → calçada →
  mundo livre. Se o save não tem personagem (`avatarGenies` vazio e `fisicoEscolhido=false`), abre a criação do personagem, igual ao
  jogo novo.
- O save real deste PC (`jogador.json`, `cap01/1.2 passo 1`, 1930 Coins) é o fixture `s1` do corretor.

## 6. Ordem de execução (depois da aprovação)
1. Cópia datada em `t7_sem_digo/antes/`: todo .cs que eu mexo ou apago, os jsons, `marcadores.json`, a lista dos assets apagados com
   GUID e tamanho. Também o save (`jogador.json`, `.bak`, `jogador_online.json`, `.bak`) em `t7_sem_digo/save_antes/`.
2. Preparar todos os .cs novos e editados em `t7_sem_digo/cs/` (fora de Assets). Antes de aplicar, rodar de novo o `mapa/refs.py`
   sobre essa árvore: 0 uso de símbolo apagado. A compilação de verdade é a do editor, no passo 3, com tudo aplicado **num comando só**
   (cópia + remoção) e `so_play` = `play=False`.
3. Fila `fila_trava.txt` → trava do Unity → `so_play` → aplicar → `estado.cs` até `compilando=False` → **0 `error CS`** no `Editor.log`.
   Deu erro: desfazer na hora (restaurar `antes/`) e soltar.
4. Cena: `grep -c "^--- !u!115"` = 0. A remoção de scripts não pode deixar *Missing Script*: confiro por GUID se algum dos .cs apagados
   está pendurado em `ReeloCity.unity`, `Quarto.unity`, `Abertura.unity` ou em prefab. São todos partial `Jogo` ou classes adicionadas
   por `AddComponent` em runtime; se houver referência na cena, ela entra no plano antes de apagar.
5. Play (seção 7) → soltar a trava → `git status PipaVerse-Unity63/ProjectSettings` (mudou = `git checkout --` e aviso).
6. **F1, cópia PipaVerse-Web**: com a trava `tools/.trava_unity_web`, a mesma remoção e as mesmas cópias. Depois,
   `cmp` arquivo a arquivo (todos os tocados iguais) e um `find` sem nenhum capitulo/prologo/cutscene/MotorHistoria. Sem compilar a
   cópia (build só com ordem).
7. `relatorio.md` + commit só dos caminhos da T7 (Conventional Commits pt-BR, sem push).

## 7. Como provo (o ACEITE do corretor, item por item)
A. Os greps do ACEITE (seção A) voltam vazios, com a saída colada. Exceções listadas uma a uma: `JogoDigoPraca.cs`, `DigoNovoVisual`,
   `DigoRoupaDoDia`, `DigoGenies*`, `VozDigo` (fala solta), `Jogo.AtualizarDigo`, `Personagem/LodPersonagens.EDigo` e `CarretelNaMao`
   (linha do Digo, se ele empinar), além de textos que não são missão.
B. Jogo novo no Play (save copiado e apagado): Começar → criação → cidade, sem Prólogo, cutscene ou "Fale com o Digo". Fotos com
   `cap_tela.cs` aos 0, 60 e 180 s, mapa (M) aberto e "Começar de novo". O log do Play não pode ter nenhuma linha
   `[Historia]`/`[Prologo]`/`cap01`/`TutorialDigo`.
C. Saves s1–s5 (cópias em `saves_teste/`): Continuar → quarto → porta → calçada da G131. Nenhuma missão no HUD. Diff dos campos antes e
   depois (só `campanha` some). Carregar 2 vezes. Devolver o original e conferir com `cmp`.
D. `tel.sh` até a Praça do Vento: o Digo parado lá, sem sombra, com foto inteira e zoom nas juntas. Contagem de objetos "Digo" em Play
   (1 NPC). Ao falar com ele, sem cartão, missão ou marcador.
E. Regressão: diárias como hoje, M01 do Otávio liberada e iniciando sem o Digo, quarto, lobby da T3, um corte com som (T1), lojas, bag,
   Dona Cida, online com o seu save. 0 exceção nova no log. ProjectSettings limpas.
Fotos em `production/qa/evidence/pedido-2026-12-12b/t7/` e cópias na pasta da tarefa.

## 8. Pontos para o coordenador decidir antes de eu começar
1. **A0:** confirmar com o Eduardo por onde ele abriu o jogo (launcher 0.1.0 de 03/12 × pasta da 1.1.27), ou pedir o `Player.log` dele.
   O canal `estavel` do launcher continua na 0.1.0 com o Cap. 1 inteiro: publicar a build nova é ordem dele.
2. **Cutscene 1 ("O adulto")**, que toca ao começar jogo novo: o plano apaga, porque é a abertura da história do Prólogo.
3. **Digo na praça**: com a saudação + fala solta no balão (padrão do plano) ou totalmente mudo?
4. Oficina do quintal do Digo (cenário) fica, porque não foi pedido.
5. A T3 tem `MenuInicial.cs`/`TelaAbertura.cs` abertos: eu só mexo na linha 147 da `TelaAbertura`, com a trava, e não toco no `MenuInicial`.

## 9. Adendo 12/12/2026 22:45 — execução preparada fora do Unity (nada gravado em Assets ainda)

### 9a. Causa da falha de 11/12 (consolidada, com prova)
1. **O commit `b1187471f` (11/12 16:38) manteve de propósito o tutorial e o relô do Digo.** Mensagem: "tira o Prólogo do quarto e os
   Cap. 1–2 (missões do Digo); **ficam o tutorial do Digo**, as 6 do Otávio e **o relô do Digo**, marcados no mapa". O cap01/cap02.json,
   o `MotorHistoria` e os `JogoCapitulo*` ficaram no código, só desligados por `ModoJogo.MissoesDoDigo = false`. A 1.1.27 foi
   compilada com tudo isso dentro (`global-metadata.dat` da 1.1.27 tem `TirarMissoesDoDigo`/`SemCampanhaDigo`, seção 1a).
2. **O save antigo continua no capítulo:** `jogador.json` deste PC = `campanha.capitulo "cap01"`, `missao "1.2"`, `passo 1`,
   `missoesConcluidas ["1.1"]`, `introConcluida false`, 1930 Coins.
3. **Suspeita do launcher (prova nova):** esse `jogador.json` foi gravado **hoje às 21:10** e **não tem o campo `rodaVila`** (criado em
   09/12; a 1.1.27 e o editor sempre gravam esse campo), mas tem `vagasApe` (02/12) e `fisicoEscolhido` (18/11). Quem gravou foi um
   executável de entre 02/12 e 09/12, ou seja, a `0.1.0` do launcher (03/12), que carrega o Cap. 1 inteiro. Isso bate com o canal
   `estavel` apontando a 0.1.0 (seção 1a).

### 9b. Conferência de GUIDs (feita, `mapa/guids_assets.txt` e `mapa/guids_apagados.txt`)
- 26 `.cs` apagados: **0** cena/prefab/asset usa algum deles (o `FolhasNoVento` é tratado em 9c).
- 181 assets da `lista_apagar.txt`: **0** referências, **exceto** `Cenario/Prologo/Caixa_Prologo` e `Cenario/Prologo/Comprimido`:
  52 referências em `Quarto.unity` (móveis, caderno, espelho, carretel e materiais do quarto do jogador). **Saíram da lista**, porque
  o quarto fica.
- `MusicaCutscene.cs`: 0 referências (apagado junto com a música `Resources/Musica/Cutscene_BossaNova.ogg`).

### 9c. Objetos de capítulo nas cenas: APAGAR
| Cena | Objeto | Estado hoje |
|---|---|---|
| `Cenas/ReeloCity.unity` | `Cap1_PistasVento` (Pracinha; filho `Folhas_Secas` com `FolhasNoVento`) | ligado |
| `Cenas/ReeloCity.unity` | `Cap2_Cartaz_Campeonato`, `Cap2_Resenha_Lanche` | desligados |
| `Gerado/Cidade/Setores/Perto_-1_1.unity` | `Cap2_Cartaz_Campeonato`, `Cap2_Resenha_Lanche` | cópias do setor |
| `Gerado/Cidade/Setores/Perto_-1_-1.unity` | `Folhas_Secas` | cópia do Cap1_PistasVento no setor |

Como saem: `tools/ue/rs/t07_cenas.cs` (um script, nome exato, exige 1 achado por nome, `DestroyImmediate` + `SaveScene`), com a
trava do Unity, fora do Play e com cópia das 3 cenas antes em `antes/Cenas/`. Depois: `grep -c "^--- !u!115"` = 0 e `grep -c Cap[12]_`
= 0 nas 3. Só então saem `Historia/FolhasNoVento.cs` e `Jogo.VentoAtual` (`JogoQuarto.cs`), que só o Cap1_PistasVento usava. A linha
`PecasDaSala.cs:132` (pula `Cap2_*`) sai junto.

### 9d. O que já está pronto (fora de Assets)
- `novo/` (árvore .cs) e `final/` (merge de 3 vias com o Assets de agora: `Jogo.cs` e `Entrada.cs` tinham mudanças da T1, 0 conflito):
  **0 `error CS`** no compilador do Unity rodado fora do editor (`compilar/saida_final.txt`).
- Apagados: 26 `.cs`. Novos: `JogoQuarto.cs`, `JogoAjudantes.cs`, `JogoDigoPraca.cs`, `Historia/Carteira.cs`. Uns 30 editados
  (`tocados.txt`).
- Save: saem os campos `campanha` e `introConcluida` do `EstadoDemo`. `RodaVila.Migrar` libera a M01 (`etapa` 0 → 1).
  `MigrarFisico` lê `campanha.prologoConcluido` direto do JSON antigo.
- `novo_res/Resources/Historia/marcadores.json`: só fica o `dona_cida`; saem m1.1, m2.1, m3.1–m3.7 e `linhas`.
- Scripts: `aplicar.sh` (travas dos .cs, merge, compilação, `so_play`, backup `antes/`, `aplicado.txt`), `reverter.sh`,
  `aplicar_web.sh` (F1 com `cmp`), `tools/ue/rs/t07_saves.cs` (s1–s5 pelo `EstadoDemo.Carregar` real, sem gravar),
  `tools/ue/rs/t07_cenas.cs`, `db_modo_livre_novo.cs` (substitui o `db_modo_livre.cs`, que usa `MotorHistoria`).
- Saves de teste `saves_teste/`: s1 real cap01/1.2 · s2 no Prólogo · s3 cap02/2.3 · s4 tutorial do Digo pendente (rodaVila etapa 0) ·
  s5 Otávio M03 em andamento.

### 9e. Prova no Play (depois de aplicar)
Jogo novo (Começar → criação → cidade) e s1–s5 (Continuar): nenhuma missão, HUD, cartão ou marcador do Digo/capítulo. M (mapa) só com
Otávio/Dona Cida (online). O Digo só na Praça do Vento (tel.sh), com saudação/fala solta no balão. Pracinha sem o Cap1_PistasVento.
Log do Play sem `[Historia]`, `[Prologo]`, `cap01`, `TutorialDigo`, `DesafioDigo`. Prints com `cap_tela.cs` guardados em
`production/qa/evidence/pedido-2026-12-12b/t7/`. Save copiado antes e devolvido com `cmp`.

### 9f. Fila
A t7 saiu da `fila_trava.txt` para não segurar a vez dos outros enquanto o coordenador confere este adendo. Volta para o fim da fila
assim que o coordenador confirmar, e só então rodam `aplicar.sh`, `t07_cenas.cs` e `aplicar_web.sh`.

### 9g. Adendo 12/12/2026 (noite) — cenas da cópia PipaVerse-Web, choque com a T3 e ordem final

**Achado nas cenas da cópia web.** A cópia não tem as cenas `Gerado/Cidade/Setores/*` da fonte. Tem a `ReeloCity.unity` **dividida**
(11 MB) e os setores gerados em `Assets/WebGerado/Setores/Cenas/`. Ainda existem lá:
- `PipaVerse/Cenas/ReeloCity.unity`: `Cap1_PistasVento` (vazio; os filhos foram para o setor).
- `WebGerado/Setores/Cenas/Perto_-1_1.unity`: `Cap2_Cartaz_Campeonato` (+ `_LOD1`/`_LOD2`) e `Cap2_Resenha_Lanche`, 50 GameObjects ao
  todo, 49 renderizadores na lista do `SetorConteudo`.
- `WebGerado/Setores/Cenas/Perto_-1_-1.unity`: `Folhas_Secas` (7 GameObjects) com o componente `FolhasNoVento` (GUID
  `e7d4caf798984494b7918341f478eebd`).

**Prova pelo código de que a compilação regera essas cenas a partir da fonte:**
- `PipaVerse-Web/Assets/WebOtimizar/Editor/WebSetoresCenas.cs:38`: `CenaOriginal = "D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63/Assets/PipaVerse/Cenas/ReeloCity.unity"`.
- `WebSetoresCenas.RestaurarCena()` (linhas 87–94): `File.Copy(CenaOriginal, CenaPrincipal, true)`.
- `WebSetoresCenas.Dividir()` (linha 160): `AssetDatabase.DeleteAsset(PastaCenas)` e refaz todos os setores a partir dela.
- `WebOtimizar.Windows()` (linhas 508–528) chama `RestaurarCena()` e depois `Dividir(true)`.
- `tools/pedidos_2026-12-12/compilar/build_1212.sh` roda `-executeMethod PipaVerse.Web.WebOtimizar.Windows` e, no fim, reprova a
  build se algum setor for de antes do dia ("SETORES DE HOJE").

**Decisão do coordenador (12/12, noite):** as cenas `.unity` da cópia **não** são editadas no YAML (risco de corromper; cena se mexe
pelo Unity). Como a build as refaz da fonte já limpa:
- `aplicar_web.sh` não mexe em cena nenhuma da cópia; só registra em `aplicado_web.txt` quais cenas da cópia ainda têm `Cap1_`/`Cap2_`
  ou o GUID e vão ser regeradas.
- `FolhasNoVento.cs` **fica na cópia** até a build. Junto com ele, o `JogoQuarto.cs` da cópia fica na versão **com** `VentoAtual`
  (`antes/passo3/JogoQuarto.cs`), senão a cópia não compila.
- **F2 (para quem fizer a próxima build):** depois do sincronizar e antes do `WebOtimizar.Windows`, apagar na cópia
  `Scripts/Historia/FolhasNoVento.cs` (+.meta) e levar o `JogoQuarto.cs` da fonte (sem `VentoAtual`). O sincronizar leva o da fonte.
  Sem o apagar, a cópia dá `error CS` (FolhasNoVento usa `VentoAtual`). As cenas que ainda têm o componente são apagadas e refeitas
  pelo `RestaurarCena` + `Dividir` na mesma build.
- **F3 (depois da build):** conferir 0 `m_Name: Cap1_`/`Cap2_` e 0 GUID `e7d4caf798984494b7918341f478eebd` em
  `PipaVerse-Web/Assets/PipaVerse/Cenas/ReeloCity.unity` e `Assets/WebGerado/Setores/Cenas/*.unity`.

**Choque com a T3 (achado ao recompilar contra o Assets de agora).** O `Lobby/LobbyOnline.cs` (novo, da T3) chama
`ModoJogo.PrepararEstadoOnline(e)`, que só preenchia a campanha (`introConcluida`/`campanha`), e a campanha sai. A chamada é
tirada por merge de 3 vias:
- `base/Lobby/LobbyOnline.cs` = o Assets de agora;
- `novo/` = sem a linha;
- o arquivo entrou em `tocados.txt`, com a trava do .cs.

`novo/Demo/TelaAbertura.cs` estava com LF (o original é CRLF) e dava conflito no arquivo inteiro: voltou para CRLF, e o merge com a
T3 deu 0 conflitos. `final/`: **0 error CS** (573 fontes).

**PecasDaSala.cs:132** (pulava `Cap2_*`) sai já no `aplicar.sh`: as cenas são limpas logo em seguida, antes de qualquer Play.

**Ordem final:**
1. `aplicar.sh`, depois `estado.cs`, depois 0 error CS.
2. `cenas.sh` (cópia em `antes/Cenas` + `t07_cenas.cs` + conferência).
3. `passo3.sh` (apaga `FolhasNoVento.cs` e `VentoAtual`; só roda se nenhuma cena da fonte tiver o GUID), depois `estado.cs`, depois
   0 error CS.
4. Provas s1–s5 + jogo novo no Play, com o save devolvido e conferido por `cmp`.
5. `aplicar_web.sh` (só .cs/Resources com `cmp`; cenas da cópia ficam para a build: F2/F3).
6. `relatorio.md` + commit.
