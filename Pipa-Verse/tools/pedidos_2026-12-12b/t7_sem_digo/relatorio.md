# T7 — Sem Digo / sem capítulos — RELATÓRIO (12–13/12/2026)

Ordem do Eduardo: "pode tirar todos os capítulos, essas missões não vão mais existir, tudo o que tiver de capítulo é pra tirar fora".
O Digo fica só como NPC na Praça do Vento (saudação + fala solta no balão). Ficam como estão: missões diárias, lojas, lobby (T3),
corte/pipa (T1), as 6 do Otávio (M01–M06, sem falas do Digo). Save antigo carrega sem quebrar.
Plano aprovado: `PLANO.md` (§9 adendo, §9g cópia web / choque T3 / ordem final).

## 1. Causa da falha de 11/12 (A0)
- Commit `b1187471f` (11/12) deixava "o tutorial do Digo, as 6 do Otávio e o relô do Digo", com o interruptor `MissoesDoDigo`.
- O save deste PC (12/12 21:10) foi gravado **sem `rodaVila`** e com `cap01/1.2`. Isso só acontece no executável de 02/12–09/12,
  que é o 0.1.0 do launcher (canal `estavel`). O "Entre no Hall com o Digo" veio do executável velho, não do código de 11/12.
  O launcher e o Player.log ficam com o coordenador e o Eduardo.

## 2. O que foi aplicado na fonte (`PipaVerse-Unity63/Assets/PipaVerse`) — lista completa em `aplicado.txt`
- **40 arquivos escritos**:
  - 34 .cs por merge de 3 vias (`final/`, 0 conflitos);
  - os 4 .cs novos: `JogoQuarto`, `JogoAjudantes`, `JogoDigoPraca`, `Historia/Carteira`;
  - `Lobby/LobbyOnline.cs`, da T3: só sai a chamada `ModoJogo.PrepararEstadoOnline(e)`, que preenchia a campanha;
  - `Mundo/PecasDaSala.cs`: sai a linha que pulava os `Cap2_*`;
  - 3 do Editor:
    - `Editor/Cidade/CidadeSetoresCenas.cs` perde o tratamento especial dos scripts do vento de capítulo (`AlinharAoVento`/`FolhasNoVento`: dono do vento e cópia do médio sob o vento) e volta ao caminho comum (`Candidatas`, `topoM`);
    - `Editor/RevisaoRuntime.cs` e `Editor/TestesRevisao.cs` perdem o `introConcluida`;
  - `Resources/Historia/marcadores.json` (só `dona_cida`).
- **85 apagados (com .meta)**:
  - os 26 .cs do Modo História: capítulos 1 e 2, Prólogo, cutscenes, tutorial e desafio do Digo, MotorHistoria, EstadoCampanha, OficinaUI, InstrucaoEnredo, testes, `FolhasNoVento`/`AlinharAoVento`;
  - `Resources/Historia/capitulos/`, `Cutscenes/`, `TrabalhoPipa/`, `Musica/` e `Prologo/`;
  - `GeniesNpcs/hist_*` (12);
  - as poses e os quadros só da história (`foto_*`, `carretel_*`, `pose_ler_vento_*`, `pose_t15_*`, `t15_*_objetos`);
  - `VozDigo/chamando_tutorial`, `corte_de_pipa`, `pipa_cortada` e `falas/`;
  - lixo `.orig`/`.rej`.
- **Movido**: `Resources/Prologo/foto_equipe.png` → `Resources/Quarto/`, com o mesmo `.meta`. O quarto do jogador usa a foto.
- **Cenas**, pelo Unity, com cópia antes em `antes/Cenas/` (`t07_cenas.cs` e `t07_cenas2.cs`, `SaveScene`):
  - `Cenas/ReeloCity.unity`: `Cap1_PistasVento`, `Cap2_Cartaz_Campeonato` e `Cap2_Resenha_Lanche`;
  - `Gerado/Cidade/Setores/Perto_-1_1.unity`: os dois `Cap2_*`;
  - `Gerado/Cidade/Setores/Perto_-1_-1.unity`: `Folhas_Secas`, com o `FolhasNoVento`;
  - `Gerado/Cidade/ReeloCity.unity` (a cidade dividida do gerador, fora do Build Settings): `Cap1_PistasVento`, achado na varredura.
- **Correção feita durante as provas**: `JogoDigoPraca.WarpDigo` chama `d.Configurar()` quando o Digo ainda não tem agente.
  Era o Capítulo 1 que configurava o Digo; sem ele, deu `NullReferenceException` 46 vezes no 1º Play. Depois da correção, 0.

## 3. Conferências
- **Compilação**: 0 `error CS` no `Editor.log` depois de cada passo (aplicar, cenas, passo 3, correção do WarpDigo).
  - Offline: `compilar/compilar.py` (Assembly-CSharp, 572 fontes) e `compilar/compilar_editor.py` (Assembly-CSharp-Editor, 84 fontes), os dois com 0.
- **Cenas da fonte** (`mapa/cenas_fonte_depois.txt`): 1.105 `.unity` varridas. 0 GUID dos 26 .cs apagados (script faltando) e 0 `m_Name: Cap1_`/`Cap2_`.
  - As 4 cenas mexidas: 0 `--- !u!115`.
- **Prefabs/assets** (`mapa/varredura_fonte/`, `mapa/varredura_web/`): varridos pasta por pasta, cada pasta com tempo próprio, nenhuma estourou.
  - Fonte: 29.809 `.prefab`/`.asset`, 0 achados.
  - Web: 45.053, 0 achados.
  - Os `.asset` soltos na raiz: 0.
- **grep dos tipos apagados em todo o Assets, inclusive `Editor/`**: só sobram comentários.
- **ProjectSettings**: o editor regravou `ProjectSettings.asset`, `QualitySettings.asset` e `VersionControlSettings.asset`. Devolvidos ao HEAD com `git checkout --`; no fim, `git status` limpo.

## 4. Saves antigos (s1–s5), fora do Play — `provas_saves.txt`
| save | resultado |
|---|---|
| s1 real (cap01/1.2, sem rodaVila) | carrega; `rodaVila.etapa=1` (M01 liberada); 1930 coins, 10 itens, físico ok |
| s2 no Prólogo | carrega; etapa 1 |
| s3 cap02/2.3 | carrega; etapa 1 |
| s4 tutorial do Digo pendente (etapa 0) | carrega; etapa 0 → 1 (M01 liberada, sem tutorial) |
| s5 Otávio M03 em andamento | carrega; etapa 3 e `emAndamento=True` mantidos |

Nenhum JSON regravado tem `campanha` nem `introConcluida`. O save do jogador foi copiado antes (`save_antes/`) e devolvido, `cmp` igual nos 4 arquivos (`jogador.json`, `.bak`, `jogador_online.json`, `.bak`).

## 5. Provas no Play (6 Plays de 103–205 s, cada um ≤10 min; fotos em `production/qa/evidence/pedido-2026-12-12b/t7/`)
- **Jogo novo** (Play 1, `prova_play1.txt`):
  - "Começar" → criação → cidade direto (`tela=Jogo`, `EmCena=False`, `rodaMissao=0`), sem Prólogo, cutscene ou Hall;
  - fotos `t07_01_menu`, `t07_02_criacao`, `t07_03_cidade_jogo_novo`.
- **Save antigo s1 no Play** (Play 2, `prova_play2.txt`):
  - "Continuar" abre o quarto do jogador (`t07_10_s1_quarto`, 1930 coins do save) e a porta leva à cidade (`t07_11_s1_cidade`);
  - o mapa M (`t07_14_mapa`) mostra os lugares e a M01 do Otávio, nenhum marcador de capítulo nem "Hall com o Digo".
- **Digo na Praça do Vento** (Plays 3–6):
  - log `[DigoPraca] Digo na Praça do Vento em (778.42, 0.52, 45.40)`; ele vai para lá quando ninguém vê;
  - perto dele, o balão mostra a saudação **"E aí, ô cara de linguiça!"** e depois a fala solta **"Vai, ô, manda a linha!"** (lido do `BalaoCartoon` por script, `prova_play6.txt`);
  - nenhuma missão começa (`rodaMissao=0`, `falando` volta a `False`);
  - foto `t07_50_digo_saudacao_balao.png` com o balão "Digo · Vai, ô, manda a lin…".
  - O cartão "Clique para jogar" no meio das fotos é o aviso de mouse da HUD (editor sem foco). Nos Plays 4–5 ele cobria o balão; no Play 6 o jogador foi posto de lado para o balão ficar visível.
- **Log de todos os Plays**: 0 linhas `[Historia]`, `[Prologo]`, `cap01`, `TutorialDigo`, `DesafioDigo` ou "Hall com o Digo"; 0 "Missing script".
  - Única exceção: as 46 `NullReferenceException` do Play 1, corrigidas.
  - Os "Main thread operation timed out" do Play 2 são do `rs.sh` durante a carga da cena, não do jogo.
- **Cruzamento de linhas não foi usado como prova**: o `CombateLinha.cs` está numa versão intermediária da T1 e não foi mexido.

## 6. Cópia PipaVerse-Web (F1) — `aplicado_web.txt`
- 41 arquivos iguais à fonte (`cmp`), 84 apagados, 0 erro. Os `.meta` dos 4 .cs novos e o `Resources/Quarto.meta` foram copiados.
- **Ficam para a próxima build** (ordem do coordenador: as cenas da cópia não se editam no YAML):
  - `FolhasNoVento.cs` e `JogoQuarto.cs` com `VentoAtual` (a versão `antes/passo3/`, para a cópia compilar);
  - as cenas da cópia que ainda têm objeto de capítulo: `PipaVerse/Cenas/ReeloCity.unity` e `WebGerado/Setores/Cenas/Perto_-1_1` e `Perto_-1_-1`.
  - Prova de que a build as refaz da fonte limpa: `WebSetoresCenas.cs:38` (`CenaOriginal` = a ReeloCity da fonte); `RestaurarCena()` (87–94) faz `File.Copy` por cima; `Dividir()` (160) apaga e refaz os setores; `WebOtimizar.Windows()` chama os dois; o `build_1212.sh` roda o `WebOtimizar.Windows`.
  - **F2**: antes do `WebOtimizar.Windows`, apagar na cópia `Scripts/Historia/FolhasNoVento.cs` (+.meta) e levar o `JogoQuarto.cs` da fonte.
  - **F3**: depois da build, conferir 0 `Cap1_`/`Cap2_` e 0 GUID `e7d4caf798984494b7918341f478eebd` nas cenas da cópia.

## 7. Incidentes (contados ao coordenador)
1. **1ª rodada do `aplicar.sh` (cerca de 23:13)**: o `tocados.txt` tinha CRLF.
   - Nenhum .cs foi escrito nem apagado, exceto o `LobbyOnline`; a parte de Resources rodou certa.
   - O script disse "APLICADO" sem conferir.
   - O Unity foi aberto às 23:14 nesse estado e fechado com `taskkill /F` cerca de 1 minuto depois, sem gravar cena.
   - Correção: `tr -d '\r'`; 2ª rodada; `antes/` refeito a partir de `antes_rodada1/`; `aplicar.sh` e `aplicar_web.sh` convertidos para LF.
   - Guardados: `aplicado_rodada1.txt`, `aplicado_rodada2.txt`, `antes_rodada1/`, `descartado/`.
2. **error CS das 23:16 às 23:44**: `Editor/Cidade/CidadeSetoresCenas.cs` usava `AlinharAoVento`, e o compilador offline não cobria as pastas `Editor/`.
   - O Unity ficou parado no diálogo de Safe Mode e o monitor não avisava, porque o `rs.sh` não roda com `error CS`.
   - Corrigido: os 3 arquivos do Editor, o `compilar_editor.py` e o grep dos 26 tipos em todo o Assets.
3. **Reinício do Unity por memória** (9 GB, `.PARAR_MEMORIA` das 22:43), antes de aplicar.

## 8. Arquivos da tarefa
- **Aplicação**: `aplicar.sh`, `cenas.sh`, `passo3.sh`, `aplicar_web.sh`, `reverter.sh`, `preparar_final.py`, `tocados.txt`, `lista_apagar.txt`, `aplicado.txt`, `aplicado_web.txt`.
- **Scripts do editor**: `tools/ue/rs/t07_cenas.cs`, `t07_cenas2.cs`, `t07_saves.cs`, `t07_comecar.cs`, `t07_criar.cs`, `t07_digo.cs`, `t07_frente_digo.cs`, `t07_falando.cs`, `t07_balao.cs`, `t07_sair_quarto.cs`, `t07_sair.cs`; `db_modo_livre.cs` atualizado (`Jogo.EmCena`).
- **Provas**: `prova_comum.sh`, `prova_play1..6.sh`, `provas_saves.txt`, `prova_play*.txt`, `log_play*.txt`, `mapa/`.
- **Backups (não commitados, por tamanho)**: `antes/`, `antes_rodada1/`, `save_antes/`.

## 9. Commit
- O commit é feito por caminho: lista em `commit_caminhos.txt` (fonte) e `commit_tools.txt` (ferramentas, provas e fotos). Não entram ProjectSettings, `TelaAbertura.cs` e `LobbyOnline.cs` (são da T3, que ainda está editando; as linhas da T7 nesses dois ficam no disco e vão no commit da T3), nem as cenas `Gerado/Cidade/*` (o `.gitignore` ignora).
- Alguns .cs (`Demo/Dialogo.cs`, por exemplo) já tinham no disco mudanças de outras sessões que não foram commitadas (pente fino de design de 08/12). Elas vão junto, porque o commit leva o arquivo inteiro. As linhas da T1 que já estavam no HEAD (`Jogo.cs`: `linhaNaMaoAoCortar`, `SegurandoLinha`, `RecolhendoTrecho`) foram mantidas pelo merge.

## 10. Reprovação do CQ (13/12, `cq.md`) — o Digo no online
- Causa: depois da T3 o jogador entra pelo lobby → Modo Online, e o online desligava o Digo (`Jogo.cs:135` `SetActive(false)`;
  `JogoDigoPraca.cs:32` `|| ModoJogo.Online`). As provas 3–6 tinham sido no Modo História de teste, que o jogador não alcança mais.
- Correção (01:08, travas `travas/Jogo.cs` e `travas/JogoDigoPraca.cs`, disco relido, cópia em `online/antes_*.cs`): só essas duas
  linhas (+ comentários). No online o Digo é o mesmo NPC da praça (saudação/fala solta), sem missão, marcador nem HUD, como os outros
  moradores. Compilado offline (0) e no editor (0 `error CS`).
- Provas pelo caminho real (`prova_online.sh`): ver §12.

## 11. Servidor (módulo Nakama) — commit e61038814
- Apagado `src/historia.ts` (capítulos/campanha) e, no `main.ts`, `carregarHistoria` + as 6 rotas `historia_*`; "campanha" saiu do
  `conta_estado`; `emMissao`/`missao` saíram do `servidor_jogador` (nenhum cliente lê); `tutorialFeito` saiu do `missoes.ts` (o
  cliente não lê; a M01 do Otávio já começa liberada); `testes/copiar_dados.js` não lê mais os capítulos (o build quebrava sem eles).
- Ficam: arco M01–M06 + Emblema, diárias/Dona Cida, `lobby.ts`, apelidos reservados "Digo" (reserva de conta) e a proteção de item
  com origem "campanha" (itens já existentes nas contas).
- Testes locais: `lobby.js` 52/52; `integracao.js` 547/547 numa cópia sem a seção "bag" da T3 (essa seção falhava por regra antiga do
  teste; a T3 corrigiu depois, 583/583). Originais em `servidor_antes/`; saídas em `servidor_teste_*.txt`.
