# Checklist de execução — correções 12/12

Atualizado em 14/12/2026. Estado baseado nos arquivos/logs existentes e nesta sessão; **pendente não significa aprovado**.

| # | Pedido | Implementação/evidência disponível | Estado de aceite |
|---|---|---|---|
| 1 | Linha travando/grudando, recolher e Sistema de Fatear | Rodada instrumentada em ReeloCity; uma pipa do jogador foi cortada, mas o harness abortou por contadores globais contaminados por cortes de NPC. Distância entre linhas 1,02 m no primeiro quadro amostrado de Cruzada; não há prova do instante exato do contato. | **PENDENTE / NÃO APROVADO**. Rodada 0/10 válida; medir A1 quadro a quadro e revisar o harness antes de retestar. Fatear depende da Parte A. |
| 2 | Teto de casa | Auditoria estrutural passou: 33 meshes/35 regiões e 1.272 meshes não relacionadas idênticas. G123 tem captura e 756 raios, mas a grade não separa área útil da borda e há impactos fora da laje. | **PARCIAL**. Faltam os outros pontos runtime/collision do aceite T2. |
| 3 | Lobby online V4 | Backend local Nakama/Caddy: **55/55**. Play A3 criou avatar e persistiu itens; convites aceito/recusado/expirado atualizaram o di?logo; c?digo privado PV4200 entrou no Quarto. | **PARCIAL / N?O APROVADO**. Grupo cheio mostra mensagem gen?rica de servidor fora do ar; retry ap?s desconex?o pede reabrir pelo launcher; retorno cidade?lobby n?o demonstrado; caso E11 sem avatar pago n?o cobriu item pago fora da posse; Esc real n?o chegou ao Input System. Ver atualiza??o abaixo. |
| 4 | Sistema de Fatear | Plano e critérios em `t1_linha_fatear/PLANO.md` e `ACEITE.md`; há implementação prévia, mas a prova funcional está vinculada ao T1. | **PENDENTE**. Não declarar aprovado até passar as etapas autorizadas e respectivos testes. |
| 5 | Vibração no espelho/avatar | Relatório existente `t5_espelho/cq.md` marcado aprovado, com limitação anotada para rotação física/prévia. | **PARCIAL**. A1–A8/A10 estão aprovados no relatório; A9 ainda precisa de arraste físico do mouse na prévia. |
| 6 | 40 pipas PNG | Catálogo/arquivos: 40 pipas; runtime 39/40. `charuto_03` e prova visual E4 faltam. `t6_prova.cs` agora aborta `voar` fora de ReeloCity/ao detectar `NoQuarto`; a guarda foi inspecionada, ainda não executada. | **PARCIAL**. Falta voo da `charuto_03` em ReeloCity e prova persistência/equipamento repetida. |
| 7 | Quarto sem opção de empinar | Código verificado: HUD oculta a ação e entrada de voo bloqueada quando `NoQuarto`. Nenhum teste de voo foi feito no Quarto. | **REGRA ESTÁTICA CONFIRMADA**. Falta inspeção visual no Quarto; não pressionar controles de pipa lá. |
| 8 | Build Windows | BuildPlayer terminou `Succeeded`, 0 erros, artefato `D:\Pipa Verse\PipaVerse-Web\Build\Windows\PipaVerse.exe`. Falhas de importação GLTF para chapéu e mochila limitam validação visual. | **COMPILADA, NÃO VALIDADA FUNCIONALMENTE**. |
| 9 | Build Android/APK otimizado | APK `D:\Pipa Verse\PipaVerse-Web\Build\Android\PipaVerse.apk` atualizado, `apksigner verify` passou, SHA-256 `DEAC0641…1A280`, tamanho 1.092.658.626 bytes. Emulador não iniciou (ARM64 incompatível com host x86_64; AVD x86_64 por TCG permaneceu offline). | **BUILD SUCEDIDA / JOGABILIDADE NÃO VALIDADA**. Não declarar APK jogável sem instalação/abertura em aparelho ou emulador. |

## Pendências objetivas confirmadas

- **T1 / Parte A:** refazer dez cruzamentos válidos com A1–A9 e medições/som/capturas. O lote anterior falhou/incompleto. A Parte B do Fatear não pode ser aprovada antes disso.
- **T2:** G123 ainda precisa das cinco vistas/percurso/colisão do aceite; também faltam os outros 26 telhados: G4, G5, G7, G15, G33, G34, G37, G38, G44, G50, G58, G66, G71, G72, G75, G78, G85, G96, G97, G101, G104, G105, G124, G125, G130 e G133. O raio atual cobre retângulo, não o contorno útil da laje.
- **T3:** backend 55/55 não testa Unity. Seis subcasos da rodada visual: avatar de conta nova/legada; `Esc` no espelho aberto por Personalização e Meu personagem; modal após aceite, recusa e expiração.
- **T4 / Fatear:** B0 (mapa) documentado; B1–B6 são parciais e sem aprovação. Há registro de salto de 0,646 m em B1.2 (limite 0,3 m). B2 precisa medir 30/60 fps e vento 4/8 m/s; B3 três cortes seguidos; B4 estabilidade da rabiola; B5 enrosco/ruptura/resgate; B6 contabilidade após perder pipa; B7 desempenho/limpeza e online.
- **T5:** realizar arraste físico da prévia do espelho, medir giro e retorno (A9).
- **T6:** provar voo de `charuto_03`; executar E4 depois de `livre=True`; confirmar `lapis_07` como `ModeloAtual` e restaurar save + backup byte a byte.
- **Quarto:** captura visual da ausência da opção sem interação com controles de pipa. O helper T6 agora aborta qualquer voo que não esteja em ReeloCity.
- **Android:** método configura ARM64/IL2CPP Release, API mínima 28, ASTC, Vulkan com GLES3 como alternativa e áudio Vorbis mono 22 kHz. APK existente: ~1,03 GiB; não é build desta sessão. Sem aparelho/AVD, instalação e jogabilidade ainda não verificadas.
## Regra de teste

Qualquer teste de empinar pipa ocorre somente em ReeloCity/ambiente externo. No Quarto, verificar apenas a ausência da opção sem acionar controles de pipa.

## Evidências desta execução

- Sincronização: `tools/web/sync_20261214_retry.log` e `.err`.
- Build Windows em andamento: `tools/web/unity_Windows_20261214.log`.
- Lobby local: `t3_lobby/cq/lobby_test_run_codex_20261214.log` (55/55).
- O runner Android custom preexistente da cópia foi preservado fora de `Assets/WebOtimizar/Editor` em `builds/android-custom-runner-original/`; o build usa o método otimizado versionado.
## Atualização de execução — 14/12, rodada paralela

- Helpers de pré-validação T1, matriz de capturas/raios G123 para T2 e inspeção somente de leitura do HUD no Quarto foram criados em `tools/ue/rs/`. Ainda **não compilados nem executados**; portanto não mudam o estado de aprovação dos itens.
- O helper do Quarto aborta fora da cena `Quarto`, confirma `SemGravar` e não envia input. A regra permanece: nunca empinar pipa no Quarto.
- A build Windows continua ativa (Unity PID 23352, responsivo). O log ainda está abrindo cenas Addressables; não há artefato novo ou relatório final confirmado.
- Três auditorias independentes estão em andamento para T1/Fatear, T5/A9 e casos UI do T3. Elas não executam Unity e não editam gameplay.
## Auditorias paralelas concluídas — 14/12

- **T1/Fatear:** o lote 26 terminou após 8/10 cruzamentos quando a trava do save expirou e o Play saiu; houve um evento falho e distâncias abaixo de 1,5 m. Isso reprova o lote parcial, não demonstra crash. Refazer dez cruzamentos válidos sob trava confirmada; qualquer expiração invalida e encerra a rodada. Fatear B só depois de T1; B1.2 tem salto registrado de 0,646 m (limite 0,3 m).
- **T3 Lobby:** os seis roteiros visuais ainda não foram executados; a última linha agrupa aceite/recusa/expiração, resultando em sete verificações atômicas no total. Rodar em Abertura com contas locais de teste e comparar saves antes/depois. O 55/55 continua sendo somente backend.
- **T5/A9:** auditoria ainda em andamento.
- **T5/espelho:** conferi o relatório detalhado: A1–A8 e A10 constam aprovados; A9 só com ressalva. O defeito era salto de tamanho/giro do avatar inteiro e a medição posterior não mostra mais vaivém. A9 ainda não teve arraste físico de mouse gerando `Drag` pelo EventSystem: a prova anterior chamou `OnDrag` diretamente. A evidência A9 do controle da pipa em T13 é outro teste e não satisfaz este critério.
- **Build Windows:** 1.933 aberturas de cenas Addressables registradas para 1.301 arquivos de cena; ainda processando, sem artefato novo confirmado. Unity responde; uso alto de memória (~7,3 GiB).
## Conciliação de evidências — T2, T6 e Android

- **T2:** a lista canônica do ACEITE é a união de 21 casas da classe A com 7 da classe B, descontando G123 repetida: 27 no total; logo, G123 + 26 nomes da tabela. G123-4 (caminhada diagonal) e as demais 26 casas ainda não têm runtime aprovado. O CQ anterior registra reprovação em área da G123 (tampa a 5,60 m) e sombreamento escuro na G75. O helper em preparação cobre G123 apenas e ainda precisa de correções contra falso passe.
- **T6:** `voo.txt` contém 39 linhas/39 IDs P40 e não contém `pipa_p40_charuto_03`; portanto, voo 40/40 continua pendente. E4 anterior confirmou 40 skins persistidas e `lapis_07` equipada no save de teste, mas a pipa recarregada foi lida cedo (`ModeloAtual=quadrada_fina`). A rodada 4 é descrita como plano; não achei saída dela. A confirmação visual e o retorno do save ativo precisam ser refeitos/checados.
- **Android:** APK de 1.101.349.914 bytes existe, mas tem timestamp 14/12 06:46, anterior à sincronização/build Windows atual; não contará como build desta rodada. A configuração oficial presente no projeto gera APK ARM64/IL2CPP, min API 28 e ASTC. Emulador Android não instalado. O usuário autorizou aceitar as licenças oficiais e instalar o Emulator; execução após liberar o Unity.
- **T2 helper atualizado:** G123-1/2 agora usam os pitches/yaws explícitos do ACEITE e validam `Camera.forward`; mouse travado durante a pose; captura exige 11 arquivos novos e não vazios. Ainda sem compilação ou runtime, logo nenhuma aprovação foi acrescentada.
- **Divergência T2 esclarecida:** hashes textuais de `Vila_Casas.asset` diferem entre fonte e cópia Web, mas comparação parseada encontrou as 1.305 malhas com posições/índices iguais; as 33 malhas T2 na cópia têm as 80 faces novas esperadas. O executável preexistente é antigo (12/12); a build ativa desta rodada começou após sync e usa a cópia com geometria T2 atual. Isso ainda não prova Play/runtime.
- **Android Emulator:** instalado no SDK local do usuário; imagem Google APIs x86_64 API 34 instalada; AVD Pixel 6 configurado com 8 GB de dados e 4 GB RAM. Ainda não foi iniciado nem testou o APK.
- **Fila Unity:** `editor_status` confirmou Editor-fonte `ready`, `playMode=stopped`, cena `ReeloCity`. Porém `tools/.trava_unity/dono.txt` ainda registra `t1 linha/fatear — rodada 28 Codex` (13/12), e a fila começa em `t7`. A regra operacional local manda não quebrar trava alheia; pedi decisão para arquivar/reconciliar. Testes de Editor ainda não iniciados nesta retomada.
- **T2 vistas externas:** auditoria recuperou pontos `rua` verificáveis para 20 das 26 casas restantes em `auditoria_tetos.json`. Para G5, G75, G96, G101, G130 e G133 só há candidatos aproximados, que precisam ser confirmados em captura. Um segundo helper está sendo preparado para as 26; nenhuma captura foi feita ainda.
## Atualização paralela — 14/12, acompanhamento

- Build Windows ainda ativa no projeto de release `D:\Pipa Verse\PipaVerse-Web` (Unity PID 23352; comando `WebOtimizar.Windows`). Shader `ForwardLit` concluiu a fila de 1.032 variantes (926 compiladas); segunda fila de 1.008 avançou a 663/1.008 às 12:25. Ainda sem executável/relatório novo; não marcar build como concluída.
- Três revisões independentes foram abertas: segurança/compilabilidade dos helpers T2, prontidão dos comandos Android sem iniciar outro Unity, e checklist T1/Fatear. São auditorias auxiliares, não testes de gameplay.
- O helper `t2_runtime_remaining_roofs_codex.cs` foi inspecionado parcialmente. Ele requer Play e `ReeloCity`, força `SemGravar`, não envia input, e limita seis pontos externos aproximados a evidência não verificada. Revisão completa/compilação pendentes.
- Testes Play continuam sujeitos à fila/trava existente: o arquivo de dono indica T1 rodada 28 enquanto a fila começa em T7. Não houve autorização explícita ainda para arquivar/reconciliar essa trava; nenhum arquivo da fila foi alterado.
- Regra mantida: nenhum teste de empinar pipa no Quarto.

## Revisões e preparação paralela — 14/12, 12:xx

- **T2 runners:** revisão confirmou que `JogoPercurso.cs` declara `ConferirOlhar` em `partial class PipaVerse.Jogo`; a reflexão em `typeof(PipaVerse.Jogo)` está correta. Os dois helpers agora exigem Play/ReeloCity/Jogo/Jogador na cena e `SemGravar`; validam teleporte/câmera antes das capturas. O runner dos telhados grava em diretório por execução. **Não compilados nem executados.**
- **T3 Quarto:** helper ajustado para reservar os arquivos de evidência com `CreateNew`, registrar botões/CanvasGroups, não emitir PASSOU e encerrar como `EVIDENCE_CAPTURED_REQUIRES_VISUAL_REVIEW`. Ainda não executado; nenhuma interação/entrada de pipa será feita no Quarto.
- **T6 P40:** harness protegido por Play/ReeloCity/`NoQuarto=false` em alterações e callbacks; modo E4 permanece explicitamente temporário e reativa `SemGravar`. Não executado; nenhum save alterado. O voo `charuto_03` e a comparação byte a byte do save continuam pendentes.
- **T1:** runner de rodada 32 fixava N=1 e não consumia todas as métricas do aceite. Não o aumentei para dez porque isso poderia registrar falso passe. Dez cruzamentos válidos, cinco parados/cinco recolhendo, exigem runner/medição que interrompa no primeiro critério falho. Nenhum teste de Play ocorreu.
- **Android:** o SDK confirma imagem `system-images;android-34;google_apis;arm64-v8a`, mas a instalação foi bloqueada pelo pedido da licença `android-sdk-arm-dbt-license`, que foi recusada antes. Aguardar resposta; não aceitei. O emulador x86_64 existente não prova instalação do APK ARM64.
- **Build Windows:** PID 23352 segue ativo/respondendo; shader passou de 883/1.008 e já avançou para passes seguintes. Sem relatório/EXE novo confirmado; verificar novamente ao término.

## Build Windows — observação de importação

- GLTFast registrou falha nos dois acessórios `chapeu_bucket.gltf` e `mochila_converse.gltf`; os GUIDs são referenciados por `ReeloCity.unity` habilitada para o build. Os `.meta` registram `LogCode 52` com argumento `2`; o código local de GLTFast documenta que sets UV acima de 1 não têm suporte no pipeline atual. Portanto, a build pode terminar, mas esses acessórios não estão validados e o resultado Windows não deve ser aprovado visualmente até corrigir/reimportar ou comprovar que não afeta o conteúdo requerido.
- Shader do player: fila atual 1.188 variantes, 422 prontas na última leitura; Unity permanece ativo/responsivo.
- Um agente está verificando os usos `texCoord`/`TEXCOORD_n` nos dois arquivos para definir a correção mínima sem degradar materiais. Nenhum asset foi alterado enquanto a build usa a cópia.

## Fila e Android — 14/12, 13:04

- **Trava/fila Unity:** por autorização explícita, a árvore stale `tools/.trava_unity` foi movida inteira, sem apagar conteúdo, para `archive/trava_reconciliada_20261214_130348/trava_unity_stale`; ambas as filas anteriores foram copiadas ao arquivo antes da atualização. O preflight do Editor-fonte confirmou `compiling=false`, `play=False`, cena ReeloCity. A fila nova é `t1 → t2 → t3-cq → t5-ombros2 → t6 → t7 → t1` (segunda passagem de T1 após rotação). Ainda não peguei a trava; o build Windows separado segue em andamento.
- **Android ARM64:** aceita somente a licença necessária `android-sdk-arm-dbt-license` sob autorização do usuário; imagem Google APIs Android 34 ARM64 revision 14 instalada (4,3 GB). Novo AVD `PipaVerse_Codex_ARM64_API34_20261214`, Pixel 6, 4 GB RAM, 8 GB userdata, GPU SwiftShader. Ainda sem boot, APK novo, instalação ou teste de jogo.
- **Build Windows:** Unity segue no backend `Player`/Bee depois da compilação de scripts. Ainda sem relatório/EXE final. GLTFs do chapéu e mochila seguem como risco não resolvido para o player.

## Resultado Windows e início Android — 14/12, 13:07

- **Windows:** `BuildPlayer` terminou `Build Successful / Result: Success`; `relatorio_build_windows.txt` atualizado para `resultado Succeeded (BuildWindows.Gerar)`. Saída: 6.557 MB, duração indicada 28,8 min, 0 erros; `Build/Windows/PipaVerse.exe` (667.136 bytes) e `globalgamemanagers` atualizados em 14/12. Os warnings de importação GLTF continuam sendo uma limitação funcional/visual dos dois acessórios referenciados.
- **Android:** APK antigo preservado em `Build/Android/PipaVerse.apk.pre_android_20261214_130705.bak`; SHA-256 igual ao APK anterior. Unity batch PID 15180 iniciou `WebOtimizar.Android`; carregou pacotes e começou compilação/importação. Ainda não há APK novo nem resultado.
- **Emulador ARM64:** licença autorizada aceita; system image Google APIs ARM64 API 34 instalada. AVD Pixel 6 ARM64 preparado com 4 GB RAM/8 GB dados; aguarda build Android para boot e teste de instalação.

## Retomada — revisão T1 e build Android

- **T1 runner 10×:** revisão independente corrigiu a ativação do piloto (fase `ir`), o alvo entre ensaios, a neutralização de flags ao abortar mesmo após perda de guarda e a recuperação com `TrechoMao`/`Pegar()`. A fonte confirma que `Pegar()` só age em `Perdida` e que `TrechoMao` é atualizado por `Pipa.Update`. Ainda não compilado nem executado; aceite funcional segue pendente.
- **Build Android:** `WebOtimizar.Android` avançou por IL2CPP e iniciou `assembleRelease`; os processos Java continuam gerando/gravando artefatos nativos. O APK no destino ainda tem o hash/timestamp antigo; portanto, não existe APK novo confirmado. A saída anterior com `CommandInvokationFailure` é insuficiente para atribuir a falha a esta execução; aguardar o fim e ler o erro final do processo/log.
- **Emulador ARM64:** imagem Android 34 ARM64 licenciada/instalada e AVD preparado. Boot, instalação, abertura, logs e captura ainda pendentes.
- **Regra de segurança:** não haverá entrada de pipa nem teste de voo no Quarto. Testes de voo limitados a ReeloCity.

## Auditorias paralelas adicionais — 14/12

- **T3 lobby:** testes Unity ponta a ponta seguem pendentes em A3, A4, A6, D4–D7, E11 e diálogos após convite; os resultados backend (55/55) não cobrem esses fluxos. Há ambiguidade documentada em A2 sobre remover “Modo História / Modo Online”; não executar essa remoção sem autorização/critério resolvido. Dois clientes/FishNet continuam limitação externa registrada.
- **T3 Quarto:** helper é somente captura de estado/UI, ainda requer inspeção visual e pode deixar `SemGravar=true` se abortar após ativar a proteção. Corrigir o cleanup antes de executar. Regra mantida: não enviar ação de empinar pipa no Quarto.
- **T5 A9:** permanece sem prova de `Drag` real recebido pelo EventSystem e sem evidência do giro por arraste; chamada direta a `OnDrag` não satisfaz o aceite.
- **T6 E4:** o harness limita voo a ReeloCity e aborta com `NoQuarto`; o modo `salvar` sozinho não reverte save. O script `rodada4.sh fechar` usa snapshot de 12/12 e pode sobrescrever dados mais novos. Próximo E4 deve copiar os arquivos ativos imediatamente antes, guardar hash/cópia fora do fluxo e restaurá-los byte a byte em seguida, mesmo se a prova falhar.
- **Android — resultados distintos:** o relatório `relatorio_build_android.txt` (06:14) é `Failed`; o log `unity_Android_release_20261214_attempt8.log` (06:47) registra runner alternativo `Succeeded`, erros 0, tamanho alegado 4.177.051.230 bytes, mas o APK de distribuição observado permaneceu com timestamp 06:46 e 1.101.349.914 bytes. Tratar como resultados diferentes: existe sucesso reportado de um método alternativo, porém a saída distribuível atual não foi demonstrada como atualizada nem instalada. A tentativa atual `WebOtimizar.Android` ainda está em `assembleRelease/lintVitalAnalyzeRelease` e não tem resultado final.
- **Windows:** manter `Build Successful` como compilação; falhas GLTF de `chapeu_bucket.gltf`/`mochila_converse.gltf` deixam acessórios sem validação visual. Não declarar jogo validado funcionalmente.

## Retomada rápida — 14/12, rodada instrumentada ReeloCity

- Confirmado Editor fora do Play em `Assets/PipaVerse/Cenas/ReeloCity.unity`; nenhum teste de pipa ocorreu no Quarto.
- Save `jogador.json` e `.bak` após as rodadas: hashes SHA-256 iguais aos backups de 14:50 (`373A0545…F6726D8F` e `93DC00DB…5907AD5`).
- O runner T1 original tinha preparação defeituosa (não soltava linha após lançar); ajustei somente `tools/ue/rs/t1_lote_codex_rodada32.cs` para alimentar linha até 25,5 m, pilotar a subida, limpar flags no abort/fim e reaproveitar pipa caída. Compilação do helper pelo `rs.sh` passou; um warning CS0252 de comparação de referências permaneceu.
- A rodada `codex_20261214_181742_761_387c34f7` em ReeloCity chegou a um cruzamento real e terminou com a pipa do jogador cortada. Vigia registrou `Linhas cruzadas!`, Rival ainda voando, toast `Arthur cortou sua pipa! Vá buscar`, contadores de som 15→16 e salto de vértice da linha da mão 0,238 m. O runner marcou a execução incompleta porque `CombateLinha.Cortes`/som são contadores globais e subiram também por eventos de NPC; isso não é aprovação nem prova de falha do corte do jogador.
- No primeiro quadro amostrado com cruzamento ativo, a distância medida entre linhas foi 1,02 m e aumentou nos quadros seguintes. Como a amostragem pode ter começado após o instante exato de contato, A1 fica **inconclusivo/pendente de captura quadro a quadro**, não aprovado.
- A rodada não completou 10 cruzamentos; Parte A e Fatear (Parte B) continuam pendentes. Play foi parado e saves conferidos.
- Próxima ação técnica: corrigir o harness para usar evidência específica do par jogador/alvo e medir o quadro exato da transição; só então repetir A1–A9. Não usar resultados parciais para aprovação.


- **Auditoria T2 paralela:** nenhum runner atual cobre sozinho a aprovação dos 27 telhados. A matriz ainda não testa colisões/percurso nas outras 26 casas; seis pontos externos são aproximados; as capturas G123-3 não validam enquadramento contra ponto fixo. Ainda faltam acessos/caminhada, e a captura abortada pode não propagar falha nem restaurar yaw/pitch do rig. T2 segue não aprovado; ver revisão registrada nos arquivos referenciados pela auditoria.

## Atualização T2 — execução interrompida com evidência inválida (14/12)

- Em ReeloCity, com `SemGravar`, a execução percorreu capturas até G33. O runner abortou em `G34 top` por `positionOk=False` (ângulo 17°). G4/G7/G15/G33 não são evidência visual: as PNGs geradas pelo caminho de captura `ScreenCapture.CaptureScreenshot` estão pretas. Logo, nenhuma casa foi aprovada nesta rodada.
- A matriz G123 anterior registrou 9/11 capturas; yaw 000/045 não atingiram o collider do telhado. Na grade de colisão: 1.234 amostras projetadas, 1.093 hits no slab, 141 primeiro impacto em outros colliders, 0 sem hit; requer inspeção e delimitação do footprint. Não aprova colisão nem caminhada.
- A Play foi encerrada por `parar_play.cs`; `estado.cs` confirmou `play=False`, `compilando=False`, cena `ReeloCity.unity`, `suja=False`. SHA-256 dos saves ativos coincide com o backup T2: jogador `373A0545…F6726D8F`, backup `.bak` `93DC00DB…5907AD5`.
- Resultado T2: **PENDENTE / SEM APROVAÇÃO**. Cobertura das 27 casas, percurso/caminhada diagonal e visibilidade de telhados ainda não demonstrados. Problemas dos helpers de captura/posicionamento precisam ser corrigidos antes de outra rodada; não repetir capturas pretas como prova.
- Unity liberado; próxima fila: `t3-cq`.

## Atualiza��o T3 � testes Unity locais, 14/12

- Corrigi somente o runner de teste `cq/rodada2.sh`: a vari�vel de caminho com espa�os era executada sem quoting e fazia a rodada chamar o arquivo errado. `bash -n` passou. Mantive c�pia anterior `rodada2.sh.codex_20261214.bak` e c�pia da altera��o de fallback `rodada2.sh.codex_20261214_voltar.bak`.
- Banco de teste foi exportado antes da rodada em `backup_nakama_antes_t3_20261214.dump`; o resultado final ficou em `nakama_t3_resultado_20261214.dump`. Ap�s os testes, o Nakama/Caddy foram encerrados e o banco `nakama` foi restaurado do dump anterior. N�o ficou servidor de teste rodando.
- **A3 � primeira cria��o:** aprovada para o fluxo executado. `Era eu mesmo` salvou a ficha remota com os tr�s IDs base; conta de teste mostrou saldo 2.000 Coins / 300 Rubis. Log `cq/log_r2_criar.txt`; capturas `cq/fotos/r2_criar_01_primeira.png` e `r2_criar_02_lobby.png`.
- **Convites:** recusa, aceite e expira��o foram refletidos nos di�logos (`Convite recusado`, `Convite aceito`, `Convite vencido`). Evid�ncias em `cq/log_r2_criar.txt` e capturas `r2_criar_05_convite_bia.png` a `r2_criar_08_vencido.png`.
- **Espelho:** o bot�o vis�vel `Voltar (Esc)` fechou o painel (`espelho=False`). A simula��o antiga n�o produziu `wasPressedThisFrame`; a tentativa Win32 tamb�m n�o foi observada pelo Input System. Portanto a tecla Esc continua **sem teste v�lido**, e n�o h� aprova��o da sa�da pelo teclado. Captura do bot�o ap�s fechar: `cq/fotos/r2_criar_04_depois_esc.png`.
- **Conta legada/E11:** a conta auxiliar conectou sem avatar remoto e exibiu o avatar local; medi��o reportou `pagas=0 fora_da_posse=0`. Como o caso n�o continha item pago fora da posse, a substitui��o desse item continua sem prova. `cq/log_r2_antigo.txt` e capturas `r2_antigo_01_entrada.png` / `r2_antigo_03_espelho.png`.
- **Sala cheia:** 50 salas foram marcadas com 23 jogadores. O cliente recusou entrada, mas exibiu �O servidor do Pipa Verse est� fora do ar� para o erro `Nenhuma sala p�blica tem vaga...` (HTTP 503). **Falhou a mensagem esperada**. Log `cq/log_r2_criar.txt`, captura `r2_criar_09_sem_vaga.png`.
- **A4/rede:** com Caddy fora, o lobby exibiu �Sem conex�o�. Depois de ligar o Caddy, `Tentar de novo` mostrou �Abra o Pipa Verso pelo launcher�; n�o reestabeleceu a sess�o naquela execu��o. Falha/limita��o registrada em `cq/log_r2_a4.txt` e capturas `r2_a4_01_sem_rede.png` / `r2_a4_02_depois.png`.
- **D5/A6:** desconectar/reconectar e entrada no mundo chegaram a Quarto e ReeloCity. N�o foi enviada a��o de pipa no Quarto. Retorno cidade?lobby n�o foi comprovado: o runner n�o encontrou �Menu inicial� (`cq/log_r2_mundo.txt`), portanto A6 fica sem resultado conclusivo.
- **Sala privada:** c�digo v�lido `PV4200` foi aceito; log `cq/log_r2_privada.txt`, captura `r2_privada_03_entrou.png`. A entrada terminou no Quarto; sem controles de pipa.
- **Integridade:** Play parou com `play=False`, cena de edi��o Abertura limpa. `jogador.json` e `.bak` continuam iguais aos backups do in�cio (hashes registrados nos comandos da sess�o). Nenhuma cena, prefab ou script de gameplay foi alterado nesta rodada.
- **T3 segue parcial.** Pend�ncias: Esc por tecla validamente injetada, E11 com item pago realmente fora da posse, mensagem de sala cheia, comportamento ap�s falha de rede, A6 retorno ao lobby, primeiro acesso completo e testes com dois clientes/FishNet. A ambiguidade A2 sobre o cart�o Hist�ria/Online permanece sem altera��o.

## Atualização T5 — prévia de avatar, 14/12

- Teste no Unity Play em `Quarto.unity`, somente no espelho/roupas; nenhum comando de pipa foi enviado. O harness recebeu uma instância `Mouse` virtual porque o Input System da sessão iniciou sem dispositivos (`devices=`).
- Arrasto virtual dentro da prévia gerou `PointerDown=1`, `BeginDrag=1`, `Drag=29`, `PointerUp=1`; o giro mudou de 0° para -81,2°. Dez passos de roda afastaram o zoom de 1 para 0; dez para frente voltaram a 1. Console: 0 erros/avisos. Evidência: `t5_espelho/cq/saida/log_giro.txt` e imagens `t5c_a9_giro_*.png`, `t5c_a9_zoom_*.png`.
- O giro não retornou ao valor inicial na tentativa de restauração do próprio harness. Além disso, `Application.isFocused=False` e não havia dispositivo físico exposto ao Input System. Portanto isso demonstra a rota virtual do EventSystem, mas não satisfaz o arrasto físico solicitado nem aprova A9; investigar rotação de retorno/harness em outra rodada.
- Play encerrado; editor confirmou `play=False`, cena `Quarto.unity` limpa. Hashes dos saves ativos iguais ao backup: `jogador.json` `373A0545160D0299D3B9CA27E684CCCBB138F821BCCC0080ACC9AF43F6726D8F`; `.bak` `93DC00DB3B155F619E9A9800D76468C212340D1509FA806C8AB5A85E95907AD5`.
- T5 permanece **parcial / sem aprovação de A9**. Nenhum código do jogo foi alterado nesta rodada.

## Atualização T6 — reteste externo de Charuto_03, 14/12

- O primeiro voo de reteste foi inválido: captura feita durante carregamento e, depois, dentro da loja. As imagens inválidas foram preservadas como `voo_charuto_03*_invalido_interieur_20261214.png`; o registro inválido foi guardado em `voo_codex_antes_reteste_20261214.txt`.
- Repeti o voo após a cena ficar em `ReeloCity`, com `NoQuarto=false`, no ponto externo `casa_entrar`; `SemGravar=True`. Nenhuma ação de pipa foi executada no Quarto. `charuto_03` carregou o modelo esperado, foi lançada, e o registro mede estado `Voando`, linha 31 m, altura 20 m, textura correta, proporção 0,9845, cauda ativa e BrilhoSedaLote2 ativo. Log em `t6_pipas/voo.txt`.
- As capturas finais ainda mostram a casa obstruindo a pipa e o cartão “Clique para jogar”; portanto não provam visualmente a arte no ar. T6 continua **parcial / sem aprovação integral**; os 40 itens ainda não têm cobertura visual A–F completa.
- O modo E4b abortou antes de salvar: a entrada no mundo não confirmou `livre=True`. O script parou o Play e restaurou os saves do snapshot. Hashes atuais continuam iguais aos backups `373A0545…F6726D8F` e `93DC00DB…5907AD5`.
- O Editor terminou com `play=False`, `compilando=False`, cena `ReeloCity` limpa. Nenhum script de jogo foi alterado.
