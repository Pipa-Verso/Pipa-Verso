# Validação do ambiente Codex

Atualizado em 2026-12-13. “Não executado” significa ausência de evidência, não aprovação.

| Cenário | Estado observado | Evidência/limite |
|---|---|---|
| 1. Tarefa simples direta | Parcial | A inspeção e edição desta configuração foram feitas na sessão; não foi criada uma tarefa simples de fumaça separada. |
| 2. Correção localizada de código | Não executado | O escopo desta missão excluiu mudanças no jogo. |
| 3. Seleção de agente especializado | Parcial | TOML dos 17 agentes locais e seis globais foi validado sintaticamente; carregamento/seleção automática precisa ser confirmado numa nova sessão CLI/app. |
| 4. Delegação | Executado | Um subagente foi iniciado e concluiu uma revisão independente de leitura; encontrou o ignore de Skills/agentes, que foi corrigido com exceções restritas. |
| 5. Análise somente leitura | Executado | O subagente revisou instruções, Skills e agentes sem editar arquivos e reportou o escopo. |
| 6. Unity MCP | Não disponível/configurado | Sem package/config MCP localizado no projeto; nenhum servidor foi instalado ou iniciado. |
| 7. Blender MCP | Add-on instalado; conexão Codex não configurada | Add-on existe em Blender 5.2; nenhum processo Blender estava ativo na inspeção inicial. A configuração antiga do Claude não foi copiada nem executada. |
| 8. Revisão de código/harness | Executado | Revisão independente concluiu; o achado do Git ignore foi corrigido. |
| 9. Teste/build | Parcial | Validação estática dos arquivos e TOML executada. Nenhum teste C#/Unity, compilação ou build Windows foi executado. |
| 10. Aprovação de segurança | Executado no limite de acesso | A leitura/alteração global fora do workspace exigiu e recebeu aprovação explícita; foi criado backup antes de editar `config.toml`. Não foi feita operação destrutiva para simular bloqueio. |

## Verificações executadas

- `codex.cmd --version` reportou `codex-cli 0.177.4`; a invocação normal no sandbox mostrou aviso de acesso ao `CODEX_HOME` gerenciado pelo launcher.
- Python 3.12 `tomllib` leu os 17 agentes locais, seis agentes globais e `.codex/config.toml`; frontmatter foi verificado para cada uma das sete Skills locais e presença dos três SKILL.md globais.
- Os seis agentes globais foram verificados quanto a campos obrigatórios. A configuração de três threads existe na camada `.codex/config.toml` do projeto; globalmente o launcher mantém seu default.
- `codex mcp list` listou `rea` global e OpenAI Docs de projeto com Status `enabled`, Auth `Unsupported`. A CLI não executou chamada MCP; ferramentas REA estão disponíveis via host desta sessão, o que é evidência distinta.
- Os hooks globais existem e têm hashes registrados; nenhum hook foi executado por este teste.
- `git check-ignore`/`git status` confirmaram que Skills e agentes passam a aparecer no Git após exceções restritas. Arquivos locais `.claude` existentes foram preservados.
