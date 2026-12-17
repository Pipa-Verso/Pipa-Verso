# Pipa Verse — 15/12/2026, 18h07

| Pedido | Evidência | Estado |
|---|---|---|
| Windows via launcher | Canal estável 0.1.1 confirmado por HTTPS. Assinatura Ed25519 e 2521 arquivos locais verificados, 2493 objetos enviados e 2495 downloads conferidos por hash. Backup do canal em builds/modos1512/canal-0.1.0.json. Reversão pelo script publicar2.py rollback apenas se o canal ainda for o publicado. | Publicado. Atualização pela interface do launcher pendente |
| Android escolher História ou Online | Versão 2 instalada sem desinstalar. androidmenu2.png e confirmação do usuário na História. | Menu aprovado, jogabilidade lenta segundo o usuário |
| Avatar | 27 controles preservados, nove medidas em dois grupos, 144 peças de catálogo, 99 masculinas e 127 femininas incluindo 82 unissex. Posse exigida para salvar. | Compilado, pendente validação visual em conta real |
| Windows desempenho | Build/Windows-Modos, win3.log, 0 erros, 43 avisos. Roteiro mínimo terminou com três fotos, 57 a 67 FPS no fim, quedas nas transições. RTX 3060 Ti com limites simulados. | Sem comprovação de 60 sustentados em hardware mínimo |
| Android desempenho | Versão 4, and4.log, 0 erros, 48 avisos. Limite de 480p interno, filtro linear, até 15 extras e raio de montagem de 32 m. Assinatura compatível, alinhamento e CRC válidos, 2480 arquivos de cidade. SHA256 1159009b705296298e8c94b1773a64f956c056b6bc9fddf19999130dac3d2704. | ADB sem autorização. APK 4 ainda não instalado. Versão 3 parcial em /data/local/tmp/pv1512v3 no telefone, limpar apenas blocos verificados após reconexão |
| Online | Login, criação, sala e controle na cidade em Windows antes da 0.1.1. Servidor isolado testado com duas contas e removido. Módulo de presença publicado com backup na VPS. Novos tempos de recuperação e métricas RedeCidade na 0.1.1. | Pendente medir após atualização, login Android e dois clientes simultâneos. Presença visual não valida combate autoritativo |

Evidências em tools/pedidos_2026-12-12b/builds/modos1512. O APK atual fica em D:/Pipa Verse/PipaVerse-Web/Build/Android/PipaVerse.apk. O diretório Windows original contém a versão anterior.

# Pipa Verse — rodada de 15/12/2026, 14h21

| Pedido | Testado nesta rodada | Estado |
|---|---|---|
| T1 | 10/10 cortes com som, sem engate nem saída sem corte. Direção −3,33 e +3,77 m. Folga mínima dos vértices medidos 1,58 m. | Aprovada nos cenários locais de corte, controle e recolhimento, incluindo NPC da praça. |
| T4 | 171 vértices no corte sem salto inicial, 3 recortes, 12 quedas, rabiola ativa e solta, estabilidade até 0%, 2 modelos, enrosco, ruptura e limpeza. Disputa com coleta única e baú cheio. | B6 original 4/4. Contrato validado na VPS com duas contas. Ensaio de corte e recorte por comandos em duas contas aprovado em plano controlado na VPS. Sem prova de partida completa em dois dispositivos. |
| T2 | G123 passou de 73 para 76 acertos em 76 raios, 75/75 passos apoiados. 35 regiões corrigidas, revisão visual de 54 fotos em 27 casas. | Aprovada para o triângulo da G123. |
| T3 | 29 casos locais do módulo, vínculo de conta, três estados de convite, Esc nas duas entradas, reserva e saída no Play com transporte em memória. | A e B se viram nos dois sentidos na cidade isolada. Dois clientes HTTP em um Editor. Primeira criação local confirmada uma vez, 3 itens e zero peças pagas. Persistência confirmada em nova consulta autenticada. Conta B preservada. |
| Windows | Build concluída às 12h26 com zero erros. Arquivos do player e 2.480 arquivos de conteúdo presentes. | Executável aberto. ReeloCity, G123 e praça renderizadas em janela. Desempenho pendente. |
| Android | Build final às 14h05, zero erros, 18 avisos. ARM64, IL2CPP, API 28 a 36 (mínima e alvo). | Integridade aprovada. Instalado no M2103K19G e aberto até o menu inicial. Jogabilidade pendente. |

## Entregas de 15/12

- Windows em `D:/Pipa Verse/PipaVerse-Web/Build/Windows/PipaVerse.exe`. Manter a pasta completa. O script derivados.py registrou 39.629 malhas e encontrou zero desatualizadas.
- Android em `D:/Pipa Verse/PipaVerse-Web/Build/Android/PipaVerse.apk`. 3.012.508.036 bytes. SHA256 `c3ead480e41144bd66b03f3c50848219fc8252ff1ab02486a9bb290ed5269692`. Assinatura de teste v2 verificada com apksigner. zipalign -c 4 e CRC completos aprovados. Catálogo binário idêntico ao gerado, alvo Android, ReeloCity presente, tamanhos conferidos nos 2.480 arquivos. Pacote com.PipaVerse.PipaVerse versão 1.0.
- Logs em tools/web/unity_win_1512.log, unity_android_1512.log (cidade) e unity_android_astc_1512.log (APK final). Os avisos incluem remoção de variantes URP Terrain/Lit. Conferir o terreno no jogo. Conversão ASTC do avatar a partir dos originais com limite de 512, 1.220 de 1.220 texturas segundo relatorio_texturas_avatar.txt. O script temporário de build foi arquivado fora do Unity e sincronizar.py --conferir-pipeline confirmou igualdade.
- Emulador indisponível. Aparelho físico Android 13 com GPU Mali-G57 MC2 e suporte a ASTC. Testes de jogo no aparelho pendentes. A VPS isolada foi desfeita após os testes. Produção sem alterações. O lobby e o corte em rede dependem de suporte do servidor e de cidade disponível.

## Validação de 15/12 às 14h21

- Android 13, M2103K19G. A tentativa USB foi recusada. A primeira abertura manual às 14h16min58 ocorreu durante a transferência e falhou ao ler o manifesto. Após a transferência, /sdcard/Download/PipaVerse.apk tem o SHA256 registrado acima. InstallSuccess, versão 1.0 ARM64, abertura a frio com status ok. Unity registrou MenuLeve às 14h21min09. SurfaceFlinger registrou 127 quadros em 8,25 s, 15,27 FPS no menu. Sem medição de partida.
- Correção de interpretação do Windows. Ultra no desempenho.txt é o nível Unity. O jogo aplica o próprio perfil URP. O log win_janela_1512.log mostra automático 2 → 1 → 0. Em builds/minimo_1512.log e minimo_desempenho_1512.txt, com -pc-fraco -qualidade 0 -vram 512 -ram 4096 em 1280×720 no Ryzen 5 5500 e RTX 3060 Ti, a praça após a transição registrou 48–55 FPS, CPU 18,1–20,7 ms, GPU 1,0–1,6 ms, memória dedicada 940–959 MB. O teste emula o orçamento do jogo e não limita fisicamente a máquina. Meta de 60 FPS e 512 MB não comprovada.

## Teste do executável Windows

- `-medir` com `-save-pasta` isolado carregou ReeloCity e seguiu para o quarto sem empinar pipa. Saiu com código zero. A captura oculta não renderizou e foi descartada.
- `-conferir` com builds/roteiro_pc.txt e save separado em janela 1280×720 saiu com código zero. Ver builds/win_janela_1512.log e Build/Windows/conferir/{G123,G123_diagonal,Praca}.png. O aviso Clique para jogar cobre parte do centro. Piso do telhado uniforme na área visível. O log registra shader DBufferClear incompatível. As oito últimas amostras de ReeloCity durante reposicionamento e carregamento ficaram entre 16 e 22 FPS no Ultra. Não há aprovação de desempenho sustentado.

## Evidências desta rodada

- Praça do Vento no Play, versão cb0d766f-b5d0-4788-99d5-d715cda6664f. Entrada F e Espaço pelo Input System, conjunto inicial em memória devido à pipa equipada rasgada. Em t1_linha_fatear/praca_011238 o jogador soltou 24 m e recolheu até guardar. Em praca_011348 a posição da pipa foi preparada a 25 m para intersectar a linha de um NPC ativo. Combate registrou nove quadros cruzados incluindo quatro em recolhimento, nenhum engate e nenhum aumento. NPC cortou aos 22,2 m e a parte da mão terminou em 25 quadros. Fotos e estado.txt nas duas pastas. Contagem de sons na praça é global. Não usar praca_011025 como evidência da praça, pois a posição antiga do comentário fica diante de uma parede. Os dois arquivos jogador.json* mantiveram seus hashes.

- T1 e T4 em t1_linha_fatear/medicao_pares_20261215_005539.txt, folga_20261215_005529.txt, fisica_20261215_004923.txt, rabiola_20261215_005535.txt, limpeza_20261215_010715.txt e fotos_005647/estado.txt. Ensaios de componentes em ReeloCity com controles programáticos e câmera reposicionada. O primeiro ensaio de limpeza, às 01h54min02, não criou fragmentos e foi descartado. Após soltar, o próximo passo visual reativa o segmento. Três fragmentos por cenário confirmados antes de medir.
- pv_coleta.cs em Play com assembly 48210615-e5ad-45ce-bf57-f76521e5d17b. Jogador 1→2, criança 1→1, bag cheia 2→3 com destino baú. Guardar a 8 m gerou zero créditos. pv_fatear_b6.cs confirmou recolher e preparar. Os dois casos de abandono falharam na expectativa de segundo desconto. O saldo após o corte ficou em 38 m dos 50 iniciais, com perda de 12 m. A economia foi preservada conforme documento e PLANO.md linha 80.
- T2 em t2_teto/evidencias_codex/runtime/diagonal_20261215_003720.txt e fotos_003908 no mesmo diretório. Fotos estáticas não avaliam cintilação em movimento.
- T3 em t3_lobby/cq/play_local_20261215_004107.txt, esc_20261215_004207.txt e reserva_20261215_010331.txt. Presença inicial e saída verificadas. Renovação confirmada em cq/renovacao_20261215_011544.txt.
- Hostinger consultada pelo Browser MCP em 15/12, sem deploy. Docker com banco, Caddy, carteiro e Nakama em execução. API /healthcheck HTTP 200. SHA-256 do index.js montado no contêiner igual ao build/index.js local anterior às mudanças TypeScript, 5c5d59d3…72dedb6. Não confundir com as alterações locais ainda sem publicação. Sem listeners UDP 7770–7790. Consulta agregada somente leitura ao registro cidades mostrou 3 registros, 0 ativos no limite de 30 s, mais recente com 1.151.738 s. Cliente local sem transporte da cidade. Não iniciar Nakama local.

## Evidências finais da rodada de 01h54

- T1 em t1_linha_fatear. medicao_pares_20261215_014700.txt expôs 9/10 sons. pv_audio_prioridade.cs reproduziu NPC=1, jogador=0, NPC repetido=0. Após corrigir a prioridade, 1, 1, 0. medicao_pares_20261215_014956.txt registrou 10/10 cortes com som e o controle negativo sem contato. folga_20261215_014701.txt confirma 1,58 m e recolhimento até guardar. praca_015115/corte.mp4 contém 17 quadros a 6 fps para inspeção, encontro preparado. O NPC cortou antes do recolhimento em voo, o trecho da mão foi recolhido em 13 quadros. O alvo escolhido não foi identificado como par pelo contador. praca_011348 é a evidência do cruzamento com o NPC identificado.
- T4 em perfil_20261215_014400.txt e perfil_20261215_014821.txt. Duas amostras de 60 s com 20 pipas ativas no início, 18 e 14 no fim. FPS 14,841 e 15,164. Pares + Aparar 0,4077 e 0,3398 ms. Carga variável. A alteração percorre só pares ativos e preserva índices e ordem. Não extrapolar para Windows ou Android.
- T2. Em 25 dos outros 26 centros a laje foi atingida. G75 atingiu o telhado 4 cm mais alto, sem vazio no raio. Essa ressalva é separada da diagonal da G123.
- Play encerrado, gravação restaurada e hashes dos dois saves confirmados. ProjectSettings e QualitySettings já estavam alterados desde 14/12 às 23h04 e foram preservados.

## 10h16 · Retomada em 15/12

- t3_lobby/cq/persistencia_20261215_095727.txt confirma a ficha do espelho gravada na conta A e B vazia.
- coleta_20261215_100045.txt e linha_20261215_100448.txt confirmam duplo clique, marcador até a confirmação, um item na bag, 50 − 12 − 20 = 18 m mesmo com abandono imediato.
- voo_20261215_100201.txt e cliente_20261215_101327.txt confirmam dois clientes Unity, duas contas, oito passos, exibição remota, corte 10 → 5 m e recorte 5 → 3,333 m pelo cálculo da VPS. A resposta atrasada não cortou o novo lançamento. Ensaio coplanar controlado, IDs de voo por sessão de teste. Não é uma simulação de mundo aberto. Módulo e serviço não publicados. Ambiente de teste removido.
- t1_linha_fatear/medicao_pares_20261215_101341.txt confirmou 10/10. B6 original com zero falhas. Play desligado, saves intactos. 14 arquivos sincronizados com cópia de build, backup em builds/antes_1512. 99 correções fixadas passaram.
## Histórico anterior
# Checklist de continuidade e aprovação — 14/12/2026

Atualizado durante a retomada. **Pendente não significa aprovado.** Nenhuma ação de empinar pipa foi executada no Quarto; a verificação nessa cena limita-se à ausência da opção.

| ID | Pedido | Evidência/estado atual | Aceite |
|---|---|---|---|
| T1 | Vídeo: linha gruda/trava no corte e recolhimento | Diagnóstico sintético em `t1_linha_fatear/diagnostico_logica_codex_20261214.txt`. Rodada real 1 abortou 0/10: cruzamento com terceiro NPC, corte de “Gael”; 0,244 m observado, mas par errado para aceite. Rodada 2 abortou 0/10: alvo deixou `Voando`; também foi executada com DLL anterior, pois a importação/recompilação ainda não havia ocorrido. Evidências em `t1_linha_fatear/vigia/runner_t1_10x_*.txt` e `vigia_codex_*.txt`. O runner agora isola permissões de corte de forma reversível. Ajuste em `Jogo.cs` para preservar o owner do jogador ao criar o piloto automático foi importado/recompilado após as rodadas; `Assembly-CSharp.dll` atualizado em 14/12 21:48; o log não registra `error CS` nessa compilação, mas registra warnings existentes. O ajuste ainda não foi validado em runtime. | PENDENTE — cenário precisa manter o alvo voando e identificar o par sem ambiguidade; repetir a matriz de corte/recolhimento e avaliar todos os vértices. 0 ensaios aprovados nesta retomada. |
| T2 | Telhado bugado | 33 meshes/35 regiões corrigidas; 1.272 meshes não relacionadas permaneceram idênticas; Blender visual aprovado. Runtime G123 incompleto: diagonal não testada; 9/11 capturas; raios acertaram a laje em 1.093/1.234 amostras. Cobertura das 27 casas e setores permanece pendente. Quatro malhas individuais passam +9,1% de triângulos, embora o conjunto aumente +2,034%; conferir critério do aceite. Evidências em `t2_teto/evidencias_codex/` e `t2_teto/ACEITE.md`. | APROVAÇÃO VISUAL OFFLINE; validação completa do jogo pendente. |
| T3 | Implementação Lobby V4 + protótipo | O último Play do corretor marcou **REPROVADO (3 itens)**: avatar/peças pagas de save local vazaram para conta nova sem posse; Esc não fechou o espelho; modal de convite ficou desatualizado. Após esse Play, o fonte local recebeu correções para os três pontos (`LobbyOnline.cs`, `EspelhoLobby.cs`/integração de posse); a auditoria seguinte confirmou apenas a presença estática desses diffs, sem Play porque Nakama e Editor estavam indisponíveis. Servidor local anterior: 52/52. Permanecem sem revalidação runtime A3/A4, Esc por ambas entradas, modal após aceite/recusa/expiração, D4/D5 com duas contas, D7/código válido e A6. Evidências: `t3_lobby/cq.md`, `t3_lobby/cq/relatorio_pos_correcao_0b8bbde15.md`, `t3_lobby/relatorio.md`. | CORREÇÕES NO CÓDIGO; sem reteste atual, não marcar aprovado. Cenários de rede dependem de serviço local/2ª conta. |
| T4 | Sistema de Fatear | Plano e implementação preparatória existem. ACEITE B1.2 exige salto ≤0,3 m em todos os vértices. Rodadas anteriores no relatório mediram 0,646 m descontado no corte durante recolhimento (reprova B1.2); as versões preparadas em `novo/` foram revertidas e não estão aprovadas no Assets. B2–B7 e dependências de A seguem incompletas. Evidência: `t1_linha_fatear/ACEITE.md`, `relatorio.md`. | PENDENTE/BLOQUEADO por T1; B1.2 reprovado em rodada anterior e demais itens sem evidência suficiente. |
| T5 | Vídeo: avatar vibrando ao arrumar | Corretor registra A1–A8/A10 aprovados; 0 saltos nos arrastes gravados (antes 95), câmera máx. 0,61 mm (<2 mm), quadril máx. 0,13°/quadro (<0,5°). A9 tem chamada direta `OnDrag` (17,5°/50 px), mas gesto físico não comprovado. Fontes: `t5_espelho/cq.md`, `sequencia_arraste_depois.jpg`, `sonda/final_resumo.txt`. | APROVADO COM RESSALVA pelo corretor; só a evidência do gesto físico A9 fica sem confirmação. |
| T6 | 40 pipas PNG | Catálogo contém 40 IDs únicos e 40 PNG/GLTF/BIN; telemetria registra voo para 40 IDs. Isso não valida visualmente todos os voos. `charuto_03` tem captura “Sua pipa enroscou no fio” e outra obstruída por painel. E4 registra 40 skins persistidas, mas após recarga `lapis_07` aparece equipada com `ModeloAtual=quadrada_fina`, então aparência não está aprovada. Auditoria em `t6_pipas/relatorio.md`, `voo.txt`, `e4.txt`, `saida_e4.txt`. | IMPLEMENTADA; aprovação visual e restauração correta de skin pendentes. |
| Quarto | Garantir que não se empina pipa no Quarto | Guarda estática `NoQuarto` e captura sem opção já registradas; nenhuma entrada de voo foi enviada. | PARCIAL — manter proibição absoluta de ações de pipa nessa cena. |
| Windows | Build para Windows | Build anterior bem-sucedida está preservada em `PipaVerse-Web/Build/Windows_before_codex_T6_20261214` (3.582 arquivos, 6.875.381.447 bytes). A tentativa iniciada nesta retomada foi encerrada por ordem do usuário antes do término; log `tools/web/unity_Windows_codex_T6_20261214.log`, sem resultado de sucesso. Fonte `PipaVerse-Unity63` não era o projeto aberto pelo processo de build. | BUILD NOVA NÃO CONCLUÍDA. A anterior existe, mas não incorpora esta retomada. Não gerar outra até fechar correções e testes. |
| Android | APK ARM64 otimizado e jogável | APK anterior preservado como `PipaVerse-Web/Build/Android/PipaVerse.apk_before_codex_T6_20261214`, 1.092.243.746 bytes, SHA-256 `2EF6551A110AE032400B7085119B635BA850C7F75D468F4BE175B889A030C24E`; package `com.PipaVerse.PipaVerse`, min SDK 28/target 36, assinatura v2 válida (debug). AVD ARM64 não é suportado por QEMU2 em host x86_64; AVD x86_64 permaneceu offline por falta de aceleração de hardware e foi encerrado sem wipe. | APK ANTERIOR preservado; não incorpora esta retomada. Instalação/jogabilidade não validadas. Não gerar outro até fechar correções e testes. |

## Próxima sequência

1. Repetir T1 somente após garantir que o assembly recém-compilado está carregado e preparar um alvo estável com identificação inequívoca; não contar execuções abortadas.
2. Revalidar em runtime as correções locais de T3; depois cobrir os cenários ainda sem execução.
3. Completar as rotas/casas/setores de T2, critérios B2–B7 de T4 e visual/persistência de T6. Não enviar controles de pipa no Quarto.
4. Para Android, usar dispositivo ARM64 físico ou host com virtualização antes de declarar instalação/jogabilidade validadas. Atualizar cada linha só com evidência observada.




## Retomada e evidências recentes — 14/12/2026, 22:37 (substitui o status anterior quando houver conflito)

| Tarefa | Evidência desta retomada | Estado honesto |
|---|---|---|
| T1 — linha/corte/recolhimento | Ensaios em `t1_linha_fatear/vigia/runner_t1_10x_20261215_011143_498_760bdbe7.txt`, `..._011855_727_43d32e30.txt` e `..._012115_114_a40e2f5b.txt`. Um runner registrou 1 corte do par e abortou ao detectar NPC externo habilitado; outro capturou cruzamento/corte, mas reportou duas linhas de log `Você/Rival`, impossibilitando atribuição por instância. Correções no runner: capturar cruzamento ocorrido durante a subida e re-isolar NPCs que aparecem durante o teste. Nenhum teste ocorreu no Quarto. | **PENDENTE / NÃO APROVADO.** Há eventos observados, mas nenhuma matriz completa confiável; rótulo genérico `Rival` ainda deixa ambígua uma rodada. A linha manual foi recolhida pelo controle normal com `SemGravar`; a sessão terminou sem persistir save. |
| T2 — telhados | `t2_teto/evidencias_codex/verificacao_estrutural.txt`: 33 malhas/35 regiões corrigidas; 1.272 malhas não relacionadas idênticas; aumento agregado 80/3.933 triângulos (2,034%). Inspeção Blender aprovada para 31 casas. | **PARCIAL.** Runtime/caminhada das 27 casas, setores e G123 ainda pendentes; 4 malhas têm +9,1% individual se o limite de 5% for por malha. |
| T3 — lobby V4 | Correções de origem do avatar, estado do convite e fechamento do espelho estão nos fontes `LobbyOnline.cs` e `EspelhoLobby.cs`; Unity recompilou o assembly às 22:25 sem `error CS` no log. | **CÓDIGO PRESENTE; reteste runtime das correções pendente.** Cenários de rede ainda dependem de Nakama e segunda conta. |
| T4 — Fatear | Diagnóstico B0 e teste sintético de linhas paralelas a 0,6 m estão arquivados. | **PENDENTE.** B1.2 permanece reprovado por salto medido de 0,646 m (>0,3 m); B2–B7 sem aceite runtime completo. |
| T5 — vibração do avatar | Evidência anterior do corretor: A1–A8/A10 aprovados, com ressalva no giro manual A9. | **APROVADO COM RESSALVA segundo o registro existente.** Giro por gesto físico não foi validado nesta retomada. |
| T6 — 40 pipas / skin equipada | `JogoEquipamento.cs` foi corrigido, compilado pelo Unity (Assembly-CSharp.dll atualizado às 22:25, sem `error CS`) e passou o caso dirigido de cache obsoleto em Play/ReeloCity: modelo `quadrada_fina` restaurado para `ref:Lote2/Pipa Lápis Pirata Sorridente-P40_07`. Evidência: `t6_pipas/e4_codex_stale_cache_runtime_20261214.txt`. | **CORREÇÃO E CASO DIRIGIDO PASSARAM.** Ainda não comprova fluxo completo de salvar/recarregar, aprovação visual das 40 ou voo limpo de `charuto_03`. |
| Quarto | Somente a proteção/ausência da opção já registrada; nenhum comando de pipa foi enviado nessa cena. | **SEM AÇÃO DE PIPA NO QUARTO.** |
| Windows | A tentativa `WebOtimizar.Windows` (log `tools/web/unity_Windows_codex_T6_20261214.log`) gerou as cenas e começou Addressables na cópia `PipaVerse-Web`, mas foi encerrada em 14/12 às 23:20 por ordem do usuário, antes de `Build Finished`. Build anterior arquivada: 3.582 arquivos / 6.875.381.447 bytes. | **TENTATIVA INTERROMPIDA; não aprovada como build desta retomada.** |
| Android | Nenhuma build iniciada nesta retomada. APK anterior preservado; hash confirmado `2EF6551A110AE032400B7085119B635BA850C7F75D468F4BE175B889A030C24E`. | **PENDENTE; builds ficam para depois das correções e validações, conforme orientação do usuário.** |

## Correção de sequência — 14/12/2026, 23:20

O usuário determinou que as builds só devem ocorrer após correções e testes aprovados. A tentativa de build Windows foi encerrada imediatamente. O processo executava no projeto de cópia `D:\Pipa Verse\PipaVerse-Web`; os avisos de limpeza de labels `sset_*` vêm de `WebSetoresCenas.RegistrarDeNovo` (remove e recria labels gerados). Os artefatos anteriores foram conferidos e preservados: Windows (6,88 GB) e APK (1,09 GB, hash acima). Não iniciar build até que os itens de jogo pendentes estejam corrigidos e aprovados.

**Proteção dos dados:** após o Play T1/T6, `jogador.json` manteve SHA-256 `373A0545160D0299D3B9CA27E684CCCBB138F821BCCC0080ACC9AF43F6726D8F` e `.bak` manteve `93DC00DB3B155F619E9A9800D76468C212340D1509FA806C8AB5A85E95907AD5`, iguais aos valores registrados antes da retomada. O Editor está fora do Play e `com_gravar` foi restaurado.

## Evidência incremental — rodada T1 de atribuição por instância

`runner_t1_10x_20261215_024838_821_b54cc900.txt` registrou seis cruzamentos/cortes reais do par do jogador e um NPC, com 1 evento `[Corte]` por par em cada ensaio (6/10). O parser também passou a verificação pura: ignorou outra linha de NPC com o mesmo owner e reconheceu o par em ordem invertida. A rodada abortou antes do ensaio 7 porque o alvo deixou de voar; não foi convertida em aprovação. Os ensaios alternaram linha parada/recolhimento e observaram perdas dos dois lados, mas não cobrem por si só A1–A9, a distância da linha ao corpo, a continuidade de todos os vértices no corte, nem B1.2. A medição quadro a quadro correspondente está em `t1_linha_fatear/vigia/vigia_codex_20261215_024838_821_b54cc900.txt`. **T1 continua pendente; nenhuma build deve ser iniciada nesta etapa.**

## Revisão independente das pendências — 15/12/2026, 00:05

| Tarefa | Evidência revista | Estado após revisão |
|---|---|---|
| T1 — cruzamento/corte | Seis eventos do par exato em 10 previstos; rodada abortada em 6/10. | **PENDENTE.** Não prova a matriz completa A nem B1.2. |
| T2 — telhados | Reexecução estrutural: 33 malhas / 35 regiões; 1.272 malhas alheias idênticas; 80/3.933 triângulos adicionais = **2,034% agregado**, abaixo do limite agregado de 5% escrito no aceite. Blender: 31 casas. | **PARCIAL.** O limite de 5% é agregado no texto; não reprovar pelas quatro malhas pequenas isoladamente. Cobertura no jogo, diagonal G123, setores e prova das 27 casas continuam pendentes. |
| T3 — lobby V4 | 55/55 verificações backend; fontes com as correções para avatar/posse, Esc e janela de convite. Reteste posterior não teve Play; Nakama local nas portas de teste não estava disponível. | **PENDENTE.** Backend não valida UI/runtime; retestar os três defeitos e fluxos de rede com ambiente de teste local. |
| T4 — Fatear | B0 e diagnóstico sintético de paralelas a 0,6 m documentados; B1.2 anterior mediu salto descontado de 0,646 m contra limite 0,3 m. | **PENDENTE/REPROVADO em B1.2.** Mudanças atuais de código não substituem uma medição runtime nova; B2–B7 sem cobertura. |
| T5 — vibração | CQ anterior registra A1–A8/A10 aprovados; gesto físico A9 não demonstrado. | **APROVADO COM RESSALVA no registro anterior.** A9 ainda sem evidência. |
| T6 — 40 pipas | 39/40 voos observados na rodada anterior; `charuto_03` faltou. Caso dirigido em memória restaurou `lapis_07` após cache obsoleto. | **PARCIAL.** Caso de cache passou; fluxo integral save/reload, imagem/voo de `charuto_03` e revisão visual completa continuam pendentes. |
| Quarto | Nenhuma ação de pipa foi enviada nessa cena. | **SEM AÇÃO DE PIPA.** |
| Builds | Artefatos anteriores preservados; tentativa Windows desta retomada foi interrompida antes de terminar. | **NÃO GERAR AINDA.** Usuário determinou corrigir e validar antes de compilar. |

## Correções matemáticas de código — 15/12/2026

- **B1.2 — amostra comum do corte:** `Pipa.Cortar()` agora captura uma única cópia dos pontos renderizados e usa essa mesma geometria para criar os dois segmentos. O ponto de junção, para `f=0,25`, `0,5`, `0,75`, `0,33333334` e `0,8125`, teve erro numérico de `0` a `2,98e-8` da unidade de linha no cálculo float32. Isso valida a identidade do ponto de junção no cálculo; **não valida o deslocamento de todos os vértices em Unity**. O lote de 6/10 precede esta alteração.
- **B3 — fração mínima do Fatear:** `Pipa.FatearSobra()` agora rejeita `S<1 m` antes de alterar estado e restringe `f` ao intervalo `[0,5/S; 1−0,5/S]`. A propriedade `S*f ≥ 0,5` e `S*(1−f) ≥ 0,5` foi verificada em aritmética float32 para `S=1`, `1,0001`, `2` e `10`, com valores de fração abaixo, dentro e acima do intervalo; `S=0,5` e `0,9999` foram rejeitados. `git diff --check` passou para `Pipa.cs`. **Unity compile e runtime ainda não executados após essas duas alterações; B1.2 e B3 não estão aprovados.**

O prazo de 00:00 informado pelo usuário foi ultrapassado sem concluir e aprovar todas as tarefas. Este registro não declara conclusão. Próximo passo técnico é retomar cada validação com seus pré-requisitos explícitos: T1/T4 no cenário ReeloCity com save protegido; T2 em setor isolado; T3 só depois de disponibilizar Nakama de teste; T6 em ReeloCity com fixture de save. Não enviar comandos de pipa no Quarto.

## 15/12 01h34 · Hostinger isolada

Duas contas temporárias, amizade e recusa seguida de novo convite e aceite, grupo 2/4, Casual na mesma sala e Treino preservando grupo. Dois bilhetes autenticados pela cidade de QA. Em cq/dupla_20261215_013157.txt, dois clientes HTTP em um Editor via ponte de teste. A recebeu B com 11 renderizadores, duas posições com erro zero, troca de avatar e saída. A ponte resgata os bilhetes. Não são dois executáveis. O módulo de QA conciliou corte, três divisões, enrosco, ruptura e rabiola nas duas contas. Uma coleta concorrente venceu, repetição idempotente. Eventos de contrato gerados em qa_vps/contrato.py. Não demonstra uma partida sincronizada. Produção permaneceu intacta.
T4 em t1_linha_fatear/reuso_20261215_011931.txt, 160 segmentos em 20 ciclos com oito objetos distintos e nenhuma falha. Em custo_20261215_012245.txt, 15,705 FPS no Editor, amostra anterior de 11,957 FPS e referência de 15,045 FPS com cargas variáveis. Sem conclusão de ganho.

## 15/12 · Resultado da integração às 01h46

GrupoOnline.EntrarSala agora pede cidade_entrar quando sala_entrar informa uma instância e confere o titular e o destino. A validação da assinatura é do serviço de cidade na VPS de QA, acionado pela ponte. Sem vínculo, o servidor mantém as salas lógicas existentes. A presença dos colegas utiliza lobby_presenca. Não há transporte dedicado da partida no cliente.

- cq/dupla_20261215_013951.txt e dupla_20261215_014026.txt passaram nos sentidos A→B e B→A no mesmo Editor. A ponte renova a autenticação de QA. Uma execução anterior com sessão expirada foi descartada.
- cq/posse_20261215_014438.txt confirma troca da peça paga sem posse, preservação com posse e limpeza da bag na troca de conta em memória. A primeira criação completa com conta nova não foi medida neste ensaio.
- cq/fluxo.txt e qa_vps/fisica.txt registram o envio dos valores reais de pv_fluxo.cs por qa_vps/fluxo.py. O serviço reconciliou 50 → 25 → 12,5 → 6,25 → 3,125 m, enrosco, ruptura e rabiola 6 → 3 m, uma coleta vencedora e repetição idempotente. O teste reproduz eventos de física gravados. Não conecta a física das duas partidas ao vivo.
- Serviço temporário encerrado. Contêineres, rede, banco em memória, contas e diretório temporário removidos. Sem publicação.
B6 original aprovado em t1_linha_fatear/B6_0142.txt. O HTML exige perda do material abandonado. Desconto original de 12 m preservado e trecho da mão debitado só no abandono. Saldos 38, 18, 28 e 38 m. O teste intermediário pv_economia.cs supunha a preservação de todo o trecho da mão e foi superado por B6.


T3 em t3_lobby/cq/primeira_20261215_015343.txt. Espelho abriu e fechou no Play, uma confirmação, ficha com três itens e nenhuma peça paga. O teste da interface encerra na entrega da ficha.


Windows confirmado em tools/web/unity_win_1512.log, 6558 MB reportados, processo finalizado com código zero. PipaVerse.exe SHA256 AAD67D423EBD0F58D47D0ACD73E6AEC3112A7927B1312FBD71F88DCCC5CBFE60. Arquivos de build em D:/Pipa Verse/PipaVerse-Web/Build/Windows. Não usar versões arquivadas.
