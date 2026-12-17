# Ambiente Codex — Pipa Verse

Este repositório é a camada de projeto do ambiente. A configuração global fica em `CODEX_HOME` e em `~/.agents/skills`; a configuração do Pipa Verse fica em `AGENTS.md`, `.agents/skills/` e `.codex/`. Nenhuma política deste repositório substitui sandbox, aprovação ou confiança do Codex.

## Diagnóstico observado

- Windows 11 (build 26300), PowerShell 5.1; superfície observável: Codex CLI 0.177.4. O ambiente da sessão também fornece ferramentas do app desktop, mas o processo corrente não permite distinguir com evidência se o uso diário é CLI, app ou extensão.
- `CODEX_HOME` é `C:\Users\Usuário\AppData\Roaming\orca\codex-runtime-home\home`, gerenciado pelo launcher Orca. A configuração global mantém modelo, MCP `rea` e hooks. O campo global `windows.sandbox = "elevated"` seleciona a implementação nativa do sandbox Windows; o perfil efetivo desta sessão continua `workspace-write`, com escrita limitada à raiz do projeto e temporários. Nenhuma política de permissão foi ampliada.
- `git`, Node 24.19.0, Python 3.12.10, .NET SDK 10.0.401, Unity Hub com 6000.3.25f1 e 6000.6.3f1, e Blender 5.2.1 LTS foram encontrados. A política PowerShell bloqueia wrappers `.ps1` do npm/Codex; `codex.cmd --version` funciona com aviso de acesso ao home.
- O projeto Unity está em `PipaVerse-Unity63/`, versão declarada 6000.3.25f1. Inventário observado: 810 scripts C#, 24 cenas e 294 prefabs em Assets, mais dependências UGUI, URP, Addressables, Input System, Cinemachine, Animation Rigging, Microsoft GDK e pacotes próprios Genies/ProofVerse. Isso não prova que cada sistema esteja em uso em runtime.
- Não havia `AGENTS.md` na raiz antes desta configuração. O repositório tem `.claude/` e numerosas alterações de usuário no Git; esse conteúdo não foi editado. Existe skill pessoal `reverse-engineer-anything` em `~/.agents/skills`.
- Nenhuma dependência foi instalada. Não foi localizada referência Unity MCP no manifesto/pacotes/settings do projeto. O add-on Blender MCP está presente em Blender 5.2; registro antigo do Claude menciona `uvx`/porta local, mas a existência do add-on não confirma servidor ativo nem compatibilidade com Codex. Portanto Unity/Blender MCP não foram declarados configurados.

## Arquitetura e níveis de execução

O código de jogo customizado aparece principalmente em `PipaVerse-Unity63/Assets/PipaVerse/Scripts`, com cenas, UI, ambientes e assets de domínio sob `Assets/PipaVerse/`. O projeto contém `Assembly-CSharp.csproj`; os assemblies especializados observados pertencem sobretudo aos pacotes Genies/ProofVerse e plugins. Há testes Editor em pacotes e scripts próprios de teste/ferramentas, mas não foi localizado um assembly geral de testes do jogo. Um comentário em `LobbyOnline.cs` cita FishNet como dependência do servidor esperado; FishNet não aparece no `manifest.json`, portanto multiplayer não foi considerado operacionalmente confirmado.

1. **Direto:** pergunta ou mudança pequena; sem revisão pesada.
2. **Especializado:** carregue somente a Skill e agente pertinentes para Unity, Blender, review, arquitetura ou testes.
3. **Coordenado:** para trabalho grande, riscos elevados ou partes independentes, delegue investigações de leitura em paralelo; mantenha escritores separados e integre no agente principal.

Subagentes nativos estão habilitados pelo Codex nesta geração; a política do pai controla as permissões herdadas. O limite para este projeto é três threads simultâneas. A delegação não é automática para todo pedido e aumenta custo/contexto.

## Componentes

- Instruções de projeto: `AGENTS.md`.
- Skills locais: sete Skills em `.agents/skills/`, cobrindo mudança/review de software, workflow Unity, performance e multiplayer Unity, assets Blender e orquestração.
- Agentes locais: `.codex/agents/` contém perfis específicos Pipa Verse para Unity/Blender, arquitetura baseada no repositório e revisão de serialização/assets. Debugging, segurança e integração gerais são cobertos pelos agentes globais.
- Concorrência por projeto: `.codex/config.toml` limita subagentes simultâneos a três.
- MCP de documentação: endpoint oficial público OpenAI Docs configurado por projeto, sem autenticação. A chamada real precisa ser confirmada após o Codex carregar o projeto.
- Agentes e Skills globais: listados em `docs/codex/global-inventory.md`.
- MCPs: `rea` está configurado globalmente e ferramentas REA estão expostas ao agente desta sessão. `codex mcp list` mostra `rea` e OpenAI Docs com Status `enabled` e Auth `Unsupported`; isso enumera configuração, mas não prova inicialização nem chamada bem-sucedida. MCP Unity e MCP Blender não foram configurados/testados.
- Hooks globais existentes: consulte o inventário redigido em `global-inventory.md`. Não foi adicionado hook de projeto; os hooks não gerenciam aprovação do sandbox e exigem revisão/confiança. Não duplique hooks globais.
- Scripts auxiliares: nenhum criado; nenhuma validação exige dependência adicional.

## Segurança e aprovação

Pedidos claros autorizam mudanças de arquivos dentro do escopo e do sandbox efetivo. Sandbox e prompts de aprovação continuam autoritativos; agentes herdam as permissões do pai. Escalonamento, escrita fora das raízes aprovadas, credenciais, ações externas sensíveis, exclusão destrutiva, commit/push/deploy e mudança arquitetural fora do pedido continuam sujeitos aos controles reais aplicáveis. Não se usa `danger-full-access` como conveniência.

## Continuidade

Use Git e documentação existente como fonte de estado. Atualize este diretório somente para decisão técnica durável, risco conhecido ou validação pendente relevante. Para retomar: confira `git status`, leia este documento e os arquivos de instrução pertinentes, depois inspecione as mudanças recentes da tarefa.

## Manutenção

- Nova Skill: crie `.agents/skills/<slug>/SKILL.md` com frontmatter `name` e `description` curtos, gatilho explícito, passos, dependências e critério de conclusão. Evite duplicar procedimentos entre instruções e Skills.
- Novo agente: crie `.codex/agents/<slug>.toml` com `name`, `description` e `developer_instructions`. Regras do TOML não mudam permissões do pai. Prefira agentes de leitura para exploração/revisão.
- Diagnóstico: use `codex --version`, `codex mcp list` e `/hooks` na CLI interativa. Leia estado global com segredos redigidos; não publique comandos/env/headers que contenham credenciais.
- Para MCP local, registre comando e versão, confirme processo/endpoint, enumere ferramentas via Codex e execute uma chamada de leitura segura. Configuração isolada não é teste de conectividade.

## Matriz de validação proporcional

| Risco/escopo | Evidência adequada |
|---|---|
| Pergunta simples | Resposta; sem revisão pesada |
| Mudança localizada | Inspecionar diff e teste direcionado quando disponível |
| Vários arquivos/subsistemas | Testes relevantes e revisão de integração |
| Arquitetura, segurança ou build crítico | Revisão independente e validação de build/runtime adequada |

Relate separadamente: planejado, implementado, testado, compilado, buildado e validado funcionalmente.

## Testes práticos da missão

Esta missão configura o ambiente e não altera o jogo. Foi executada revisão independente do harness, validação estática de frontmatter e TOML, e inspeção de `codex mcp list`. Não foram executados testes de gameplay, build Unity ou hook. A seleção de agentes/Skills e `/hooks` precisam de uma sessão interativa nova para confirmar descoberta e acionamento; veja `validation-results.md` para os dez cenários solicitados e seus estados. Não se simulou Unity MCP nem Blender MCP.
