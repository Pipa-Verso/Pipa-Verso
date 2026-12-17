# Inventário global Codex (redigido)

Este arquivo não registra conteúdo de tokens, chaves, comandos completos nem variáveis secretas.

## Estado anterior observado

- `CODEX_HOME/config.toml` já existia e continha seleções de modelo, um servidor stdio `rea`, configuração Windows `elevated`, estado de confiança de hooks e projeto confiável. Nenhum desses itens foi removido nem redefinido.
- `CODEX_HOME/hooks.json` já existia com os eventos `PreToolUse`, `PermissionRequest`, `PostToolUse`, `SessionStart`, `UserPromptSubmit`, `SubagentStart`, `SubagentStop` e `Stop`. Os comandos e hashes não são copiados para este documento. A configuração distingue hooks confiáveis pelo hash.
- Skill pessoal existente: `reverse-engineer-anything`. Os componentes abaixo foram adicionados sem substituir essa Skill.
- `rea`: configuração pré-existente; ferramentas REA estão expostas no host desta sessão. `codex mcp list` enumera Status `enabled`, Auth `Unsupported`; isso não comprova inicialização ou chamada pela CLI.
- Hooks globais listados e registrados com hash de confiança: `SessionStart`, `UserPromptSubmit`, `PreToolUse`, `PermissionRequest`, `PostToolUse`, `SubagentStart`, `SubagentStop`, `Stop`; timeout observado: 10 segundos. Seus executáveis e comportamento não foram executados nem alterados nesta missão.

## Mudanças globais desta missão

- Backup datado `CODEX_HOME/config.toml.magik-backup-20261213-122614.toml`, criado antes da mudança global.
- Instruções globais em `CODEX_HOME/AGENTS.md`.
- Skills reutilizáveis em `~/.agents/skills/`: `engineering-workflow`, `engineering-review` e `continuity-notes`.
- Agentes globais em `CODEX_HOME/agents/`: `software-architect`, `senior-engineer`, `code-reviewer`, `debugging-specialist`, `security-reviewer` e `integration-reviewer`.
- A tentativa de definir limite global não permaneceu no `config.toml` gerenciado: na comparação posterior, a chave `[agents]` não estava presente e outras seções de estado já divergiam do backup. Para evitar sobrescrever mudanças concorrentes do launcher, o limite efetivo foi posto em `.codex/config.toml` deste projeto. Globalmente, o default do Codex permanece.
- Nenhum MCP global novo, nenhum hook novo e nenhuma instalação externa.

## Inspeção do cliente MCP

Executado `codex mcp list`: `rea` global e `openaiDeveloperDocs` de projeto aparecem com Status `enabled`, Auth `Unsupported`. O comando lista entradas; não foi feita chamada de ferramenta via CLI. As ferramentas REA expostas diretamente nesta sessão são uma integração do host atual e podem não corresponder ao transporte MCP local da CLI.

## Aprovação e rollback

O arquivo global anterior foi preservado como `config.toml.magik-backup-20261213-122614.toml`; componentes globais novos têm nomes e diretórios separados. O backup deve ser usado apenas para comparação ou rollback deliberado; não restaure o arquivo inteiro sobre o estado atual sem revisar diferenças e preservar confiança de hooks e projetos.

Hooks globais requerem revisão de confiança em `/hooks` se o hash mudar. Esta missão não editou `hooks.json`, assim não mudou a confiança existente.
