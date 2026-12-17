# Validação do ambiente Codex e das correções — 13/12/2026

## Ferramenta Unity

- Unity CLI oficial instalado: `1.0.1`; Editor do projeto `6000.3.25f1`.
- Configuração MCP local do projeto em `.codex/config.toml`, com backup anterior em `t1_linha_fatear/antes/codex_config_before_unity_mcp.toml`.
- Handshake MCP executado diretamente: servidor respondeu como `unity-mcp 1.0.1`; `tools/list` retornou 155 ferramentas. A configuração será carregada pelo Codex numa sessão nova.
- CLI conectado ao Editor gráfico e `run_script` executados com sucesso; `editor.status` confirmou `ready`, Play parado e compilação encerrada.
- O CLI avisou que `com.unity.pipeline` usa aliases antigos e sugeriu `unity pipeline upgrade`. Não executei a migração de configuração do pacote.

## Testes automatizados do projeto

- EditMode: `unity test ... --mode EditMode`; relatório `unity_editmode_results.xml`: **2/2 aprovados**, 0 asserts. Os únicos testes descobertos são `GrokClientTests.PlaceholderTest` e `AddressableAssets.DocExampleCode.TestStub.RequiredTest`; são placeholders/exemplos, sem cobertura das correções.
- PlayMode: `unity test ... --mode PlayMode`; relatório `unity_playmode_results.xml`: **0 testes descobertos**.

## T1 — linha cruzada e recolhimento

- Ensaio executado no Play gráfico, no mapa externo `ReeloCity`, setor da praça; o Quarto não foi usado para empinar ou testar pipa.
- Rodada 13: 10 cruzamentos completos, 5 com jogador parado e 5 recolhendo; **10/10 terminaram em corte**, `SaidasSemCorte=0`, e o jogador foi cortado 10 vezes. O recolhimento do trecho da mão concluiu nos 10 casos, entre 3,0 e 5,2 s, sem linha remanescente.
- A revisão quadro a quadro reprovou critérios ainda obrigatórios: distância entre as pipas ficou abaixo de 3 m por mais de 0,5 s em vários cruzamentos (máximo observado 2,515 s); a menor distância linha-corpo medida foi 0,48 m e houve quadros abaixo de 1,5 m. Portanto T1 **não está aprovado**. A rodada também não comprova todos A1–A9 (por exemplo, direção comandada por 1 s e regressões de missões/controles não foram cobertas neste lote).
- Evidência: `t1_linha_fatear/vigia/lote_codex_rodada13.txt`, `vigia_rodada13.txt`, `rodada13_exterior_confirmada.png` e `rodada13_cruzamento.png`.
- Fatear (etapas B1–B7) não foi validado nesta rodada. Os ensaios de corte e recolhimento do trecho da mão não equivalem a validar os módulos completos do documento.

## Demais tarefas do pedido

- T2 teto: `t2_teto/cq.md` registra reprovação da G123 (bloco amarelo fora da cota/cor) e regressão no topo da G75; integração e validação Play Unity ainda pendentes.
- T3 lobby: `t3_lobby/cq.md` registra reprovação com três defeitos (herança de avatar/itens, Esc no espelho e diálogo de convite obsoleto). Etapa local de testes foi concluída anteriormente; as três correções e a revisão de regressão ainda não foram aprovadas.
- T5 espelho: `t5_espelho/cq.md` registra **aprovado com ressalva de teste**: arraste dos controles aprovado; giro da prévia com mouse real ainda sem prova.
- T6 pipas PNG: auditoria anterior confirmou os 40 arquivos e catálogo local, mas a evidência de voo final ficou incompleta (faltou `charuto_03` e prova visual final); não aprovado como conjunto.

## Build Windows

- Iniciei `unity build --target StandaloneWindows64` para o destino de teste em `tools/pedidos_2026-12-12b/PipaVerse-test-build.exe`.
- A compilação iniciou cenas e passou a compilar coleções extensas de shaders; uma etapa reportou 1.536 variantes. Interrompi o build antes da conclusão por duração excessiva. **Não há build validado nem executável final.** Log parcial: `unity_windows_build.log`.
- O encerramento inesperado do batch deixou backup de cena; aceitei a opção do Unity de preservá-lo em `PipaVerse-Unity63/Assets/_Recovery/`. O Editor foi reaberto em modo normal e a proteção `SemGravar` foi reativada.
- Restaurei as alterações incidentais do build nos arquivos `ProjectSettings`; `git status` desse diretório ficou limpo.

## Conclusão

A instalação e a conexão Unity MCP foram verificadas. O cenário T1 de 10 cortes foi executado, porém falhou nos limites de proximidade linha-corpo e separação entre pipas. EditMode não tem cobertura útil das correções e PlayMode não tem testes. T2, T3 e T6 continuam reprovados conforme os relatórios; T5 está aprovado com uma ressalva. Não afirmar a missão como concluída nem como build validado.
