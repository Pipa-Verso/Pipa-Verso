# Retomada rápida — 14/12/2026

## Auditorias e correção T3

- **T1:** harness local atualizado para reconhecer cruzamento somente entre a pipa do jogador e o alvo escolhido; revisão confirmou a checagem de par exato. Backup criado. A execução anterior abortou no primeiro corte (`cuts=4`, `sound=3`, `uncut=0`): 0/10, sem avaliação do aceite. Fatear parte B exige teste separado. A fila atual ainda tem T7 antes de T1; ajuste do harness sem Play ainda não foi compilado.
- **T2:** revisão confirmou que os capturadores servem como evidência apenas; percurso e colisão continuam não testados. O bloqueio atual é o teleporte não permanecer na posição validada. Corrigir e aprovar uma captura de controle antes de percorrer os telhados.
- **T3:** backend `55/55` e fluxos A3/convites têm resultados válidos; não repetir. Corrigido `PipaVerse-Unity63/Assets/PipaVerse/Scripts/Online/ErroOnline.cs`: HTTP 503 com mensagem de sala pública sem vaga agora é `Recusado` com texto do servidor; 503 genérico continua `ServidorFora`. O Unity compilou o projeto. Teste focalizado via Unity MCP aprovou os dois cenários. Play permaneceu parado; falta validar a mensagem na interface.
- **T3/A4 (rede):** revisão encontrou provável perda do bilhete de uso único antes da troca no servidor; se falhar, a tentativa seguinte não consegue retomar sem um bilhete novo do launcher. Sem logs suficientes para confirmar que essa foi a falha observada; continua pendente de reprodução controlada, sem alteração especulativa.
- **Build Windows atual (anterior à correção T3):** `PipaVerse.exe`, 667.136 bytes; SHA-256 `AAD67D423EBD0F58D47D0ACD73E6AEC3112A7927B1312FBD71F88DCCC5CBFE60`. Log registra build bem-sucedido. Execução funcional não comprovada; falhas GLTF de chapéu/mochila ainda precisam de inspeção visual.
- **APK Android atual (anterior à correção T3):** 1.092.658.626 bytes; SHA-256 `DEAC0641A886245F1A151E9FB18C7C6C69DAA9C5680EAE3585CA135B9BC1A280`; assinatura v2 válida; pacote `com.PipaVerse.PipaVerse`, minSdk 28, targetSdk 36. Instalação/execução não comprovadas; não há aparelho conectado e os emuladores disponíveis não inicializam neste host.
- **Tentativa Windows após T3:** começou a importar assets na cópia Web otimizada e foi interrompida antes de iniciar `BuildPlayer`, quando apareceu `tools/.PARAR_MEMORIA`. Nenhum resultado novo foi produzido; a tentativa Android não foi iniciada. A regra local proíbe iniciar/continuar Unity, Blender ou build enquanto essa trava existir. Os hashes acima são os últimos builds concluídos antes da correção T3; não declarei builds novos.
- Como T3 mudou após esses builds, Windows e Android ainda precisam ser reconstruídos para incluir a correção atual.
- **T5:** A1–A8 e A10 estão aprovados nas evidências anteriores. A9 continua pendente: falta arrasto físico sobre a prévia; o teste virtual não substitui esse aceite.
- **T6:** catálogo/loja comprovam 40 cartões e equipamento de skin; voo está em 39/40. `charuto_03` foi lançado em ReeloCity, fora do Quarto, com telemetria, mas as capturas estão obstruídas pelo telhado/cartão inicial e não aprovam a aparência em voo. Também falta E4 e confirmar `lapis_07` após recarga com restauração byte a byte do save. No Quarto, apenas capturar que o controle não aparece: nenhuma ação de pipa.
- Preparei `tools/ue/rs/t6_open_sky_codex.cs`: muda somente a câmera em memória, oculta o cartão de início e só prossegue em Play + ReeloCity + `NoQuarto=false` + `SemGravar=true`. Compile/verificação da guarda passaram fora do Play (`ABORTADO: fora do Play`); nenhum voo foi iniciado por esse helper nesta retomada.
- **Estado Unity ao fechar esta rodada:** Play parado, compilação concluída, `ReeloCity.unity` limpa.

## Próximos passos curtos

1. Validar visualmente o erro de sala cheia numa rodada T3 controlada.
2. Reconstruir Windows e Android a partir do código atualizado.
3. Retomar testes Unity na ordem da fila vigente; não repetir A3/convites/backend 55/55.
4. Fechar evidências pendentes de T1, T2, T5 e T6 sem aprovar capturas inválidas.
