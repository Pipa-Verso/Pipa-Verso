# T7 — CQ (CORRETOR) — conferência do commit 6bdec3bea contra o ACEITE.md — 13/12/2026

## VEREDITO: REPROVADO
Motivo principal (item D, fala do Eduardo "o digo fica só na porra da praça do vento"): **no caminho que o jogador usa depois da T3, o Digo
não aparece em lugar nenhum**, nem na Praça do Vento.
- `Demo/TelaAbertura.cs:189–190` + `AbrirLobby()` (`:283–287`, T3 no disco): o menu abre direto o lobby; "Entrar no mundo" faz
  `ModoJogo.Atual = Online`. O menu antigo (Começar/Continuar = Modo História) só abre com `PercursoTeste`/`-medir`/`-revisao`.
- `Jogo.cs:135`: `if (digo != null && ModoJogo.Online) { digo.SetActive(false); digo = null; }`
- `JogoDigoPraca.cs:32`: `if (digoPracaLigado || ModoJogo.Online) return;` (comentário do próprio arquivo, l.17: "O online não tem o Digo").
- Todas as provas do Digo do FAZEDOR (Plays 3–6, `t07_50_digo_saudacao_balao.png`) foram no Modo História pelo menu de teste, que o jogador
  não alcança mais. Resultado no jogo real: Praça do Vento sem o Digo = o contrário do que o Eduardo mandou.

### O que tem de ser feito para reabrir
1. O Digo da Praça do Vento existe também no online (o modo do jogador depois da T3): tirar as duas travas acima só para o NPC da praça
   (continua sem missão, sem marcador, sem HUD; só saudação/fala solta no balão).
2. Prova no Play pelo caminho REAL: Abertura → lobby → "Entrar no mundo" → quarto → porta → cidade → Praça do Vento. Fotos: lobby,
   cidade sem "Missão atual", Digo na praça (sem o cartão "Clique para jogar" cobrindo — dar foco antes), balão dele; log com
   `[DigoPraca] Digo na Praça do Vento`, 0 `NullReference`, 0 `[Historia]`/`[Prologo]`/`cap01`.
3. Na mesma ida: diárias (Dona Cida no mapa + lista) e M01 do Otávio no mapa — no online.
4. F1 completo (abaixo).

## Item por item (medição do CORRETOR; saídas em `cq/greps_cq.txt`)
| Item | Resultado | Prova |
|---|---|---|
| A0 causa | OK (aceito) | relatório §1: save deste PC sem `rodaVila` e em `cap01/1.2` = gravado pelo executável 0.1.0 do launcher (02–09/12), não pelo código de 11/12. Coerente com o que medi em 12/12 (save `cap01/1.2`, `rodaVila` ausente). |
| A greps | OK | G1/G2/G5: só comentários de histórico e Tooltips do `DigoNovoVisual`. G3: só `requer: cap02` da Dona Cida/diárias, que `JogoMarcadores.Feito` (l.49) dá como cumprido — não é missão de capítulo. G4: sobra `Cenario/Prologo/` — **fica com razão**: `Quarto_Crianca.glb` (guid caf392fd…) e `carretel_v3.glb` (guid 3e6df167…) são usados por `Cenas/Quarto.unity` (quarto do jogador). `marcadores.json` só tem `dona_cida`. `Resources/Cutscenes`, `Musica`, `Prologo`, `TrabalhoPipa`, `capitulos/` não existem mais. |
| A 0 error CS | OK (pelo relatório + compilador offline do fazedor) | não recompilei: Unity com a trava da T3. |
| B jogo novo | OK só no Modo História de teste | fotos `t07_01..03`; mas o jogador não passa mais por esse caminho (ver D). Refazer pelo lobby. |
| C saves s1–s5 | OK (fora do Play + s1 no Play) | `provas_saves.txt`; os saves da história não são mais carregados pelo caminho do lobby (online usa `jogador_online.json`), então a missão do Hall não volta. |
| D Digo só NPC na praça | **REPROVADO** | ver acima. No Modo História o Digo vai para (778.42, 0.52, 45.40) e só fala (log Plays 3–6, foto t07_50); a missão/relô/marcador sumiram (JogoDesafioDigo, JogoTutorialDigo apagados; `LinhasDigo`/`AtualizarMarcasDigo` 0 no grep). NRE: `Editor.log` atual tem as 46 do Play 1 (JogoDigoPraca.cs:76, antes da correção); `log_play3..6` sem NRE. |
| E1 diárias | OK no código | `JogoMarcadores.cs:40` liga as diárias no online = o modo do jogador depois da T3. Falta a foto no Play (item 3 acima). |
| E2 Otávio | OK no código | `RodaVila.cs:227–244`: M01 liberada sem tutorial; grep `DIGO_` = 0. Falta foto no online. |
| E3–E7 quarto/lobby/corte/lojas/online | não conferido no Play | não dei Play: a trava está com a T3 (Play da Abertura) e a fila tem t5, t6, t1, t5-ombros; com o D reprovado, a correção muda `Jogo.cs`/`JogoDigoPraca.cs` e o Play inteiro teria de ser refeito. Cruzamento de linhas não será usado como prova. |
| E8/E9 sem mudança inesperada | OK com observação | o commit levou mudanças antigas que já estavam NO DISCO (o editor já rodava com elas, então o jogo não muda): `Demo/Dialogo.cs` (pente fino de design 08/12: altura do cartão, etiqueta vazia, dica +4 un.), `Demo/Missao.cs` (reformulação do combate 07/12 e cérebros 09/12), `JogoEquipamento.cs` (07/12 e 09/12), `EstadoDemo.cs`, `JogoQuarto.cs` (arquivo novo com código movido de JogoPrologo). Nenhuma linha que eu ache fora do disco anterior; nenhuma reverte a T1 (`linhaNaMaoAoCortar`, `SegurandoLinha`, `RecolhendoTrecho` mantidas). Fica registrado para o coordenador: o commit da T7 também "entrega" o pente fino de 08/12 e o combate de 07/12. |
| F1 cópia web | **PARCIAL** | `cmp` dos .cs/.json: da T7 diferem `Scripts/JogoQuarto.cs` e existe só na web `Scripts/Historia/FolhasNoVento.cs` (o fazedor deixou de propósito para a cópia compilar com as cenas velhas; refeito pelo `WebOtimizar.Windows`). Os outros que diferem (`CombateLinha`, `AjustesCorteLinha`, `Pipa`, `Rival`, `TrechoLinha`, Lobby/*, Online/*, `MenuInicial`, `CriacaoGenies`, `AvatarMontado`) são de T1/T3/T6 em andamento. Nenhum `cap0*.json`/`JogoCapitulo*`/`JogoPrologo*`/`JogoTutorialDigo`/`MotorHistoria` na web. **Antes da build**: apagar `FolhasNoVento.cs`(+meta) da cópia e levar o `JogoQuarto.cs` da fonte. |
| F2/F3 | pendente | só na próxima build ordenada pelo Eduardo. |

## Não fiz
Não abri trava, não dei Play, não gravei nada no Unity nem em `Assets` (só leitura + este arquivo e `cq/greps_cq.txt`).
