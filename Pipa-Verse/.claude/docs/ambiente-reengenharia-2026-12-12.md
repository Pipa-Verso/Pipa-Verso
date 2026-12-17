# Ambiente Claude Code — reengenharia de 12/12/2026

Referência sob demanda. O que mudou, por quê, como está ligado hoje e como desfazer.
Regras de trabalho resumidas no `CLAUDE.md` (seção "Como trabalhar").

## 1. Mapa de hooks — antes × depois

Fontes: `.claude/settings.json` (projeto), `~/.claude/settings.json` (usuário: todos os eventos → repassador do
Orca, não mexido), `hooks.json` dos plugins ativos em `~/.claude/plugins/cache/`.
Hooks de um mesmo evento rodam em paralelo; cada um abre `bash` (+ `python`) — ~0,2–0,3 s por processo no Windows.

| Evento | Antes | Depois |
|---|---|---|
| SessionStart | session-start.sh · detect-gaps.sh ("NEW PROJECT… /start" errado em toda sessão) · godmode session-start (injetava "invoque uma skill antes de QUALQUER ação") · handoff_inject · lane_register · health_probe · Orca | session-start.sh (+ aviso se um ajuste de plugin voltou) · handoff_inject · lane_register · health_probe · Orca |
| UserPromptSubmit | godmode prompt-nudge (a cada pedido) · rule_capture · Orca | rule_capture · Orca |
| PreToolUse Bash | validate-commit · validate-push · operation_guard (modo audit: escrevia "BLOCK" e **não bloqueava**) · snapshot_rollback_gate · external_send_draft_gate · fact_force_gate · lane_git_guard (cego, ver §2) · gotcha_preflight · Orca = **9 processos** | validate-git.sh (despachante) · operation_guard (**enforce**) · external_send_draft_gate · lane_git_guard · gotcha_preflight · Orca = **6** |
| PreToolUse Write/Edit | secret_scan (operator-kit) · secret_scan (claude-dev-kit, cópia) · project_root_confirm · fact_force_gate · lane_territory_guard · Orca = **6** | secret_scan · project_root_confirm · lane_territory_guard · Orca = **4** |
| PostToolUse | lane heartbeat (**2,28 s** — trava órfã) · gotcha_postflight · validate-assets · validate-skill-change · Orca | lane heartbeat (**0,26 s**) · gotcha_postflight · post-write.sh (despachante) · Orca |
| Stop | session-stop · cq_juiz (**Opus em todo turno com ferramenta**) · loop_gate · autoprompt_resume · handoff_guard (**bloqueava o 1º Stop** pedindo /pre-clear + checkpoint git de ~20 s que nunca gravou) · Orca | session-stop · cq_juiz (por risco) · loop_gate (só age se /loop-gate armado) · handoff_sem_bloqueio (handoff automático, nunca bloqueia, sem checkpoint) · Orca |
| SubagentStop | log-agent-stop · cq_juiz (**Opus por subagente**) · Orca | log-agent-stop · cq_juiz (nível ≤ 1, sem modelo) · Orca |
| PreCompact | pre-compact.sh · handoff_guard (+ checkpoint ~20 s) | pre-compact.sh · handoff_sem_bloqueio (avisa, sem checkpoint) |

Medições (mesmo script, mesma máquina, 12/12/2026, menor de 3 execuções por hook): ver §6.

## 2. Defeitos encontrados que não eram "burocracia"

1. **Isolamento entre sessões desligado na prática.** `.claude/lanes/.registry.lock` órfã desde 10/12 00:11
   (71,6 h). Todo heartbeat esperava 2 s e desistia; o registro de sessões parou em 10/12, então o
   `lane_git_guard` não via as outras sessões vivas. Corrigido: trava removida + o `_lane_io.py` agora quebra
   trava com mais de 30 s (mesmo padrão que o kit já usava no `lane_register.py`).
2. **`operation_guard` não bloqueava nada** (padrão `audit`). Agora `HPP_POLICY_MODE=enforce` (no `env` do
   `settings.json`): bloqueia `push --force`, push direto em `main/master`, `rm -rf` em `.git`, `curl|sh`, DROP/TRUNCATE.
   O `subir.sh` do GitHub faz o push por dentro do script e não é afetado.
3. **Checkpoint git por Stop**: `git add -A` num índice privado, ~20 s, estourava o orçamento e nunca gravou (0 refs).
4. **Laço de encerramento**: handoff_guard bloqueava → nova rodada → cq_juiz julgava de novo com Opus.
5. **cq_juiz**: 4.206 julgamentos Opus de 23/11 a 12/12 (até 945/dia); 103 vezes chegou ao limite de 3 reprovações.

## 3. cq_juiz por risco (`.claude/hooks/cq_juiz.py`)

| Nível | Quando | O que faz | Custo |
|---|---|---|---|
| 0 | conversa ou só leitura, e a resposta não diz ter mudado nada | nada | ~0,1 s |
| 1 | mudança pequena (≤3 arquivos, sem Unity/3D/delegação/comando que altera estado) | confere evidência no disco: arquivos existem, sintaxe `.py/.json/.sh`, commits citados existem, afirmação de teste/build tem saída de ferramenta. Erro objetivo bloqueia; o que não tem checador é declarado "não conferido" | ~0,1 s, sem modelo |
| 2 | vários arquivos, `Assets/.cs/.blend/.glb`, Blender/GUI/Chrome, Agent/SendMessage, comando que altera estado, ou suspeita do nível 1 | `sonnet`, lê só as leis dos assuntos tocados (Grep) | medido: 13,4 s |
| 3 | push, apagar recursivo, build/compilar, settings/hooks/permissões/ProjectSettings/.env, servidor/deploy, ≥80 ferramentas | `opus`, LEIS.md inteiro | como antes |

Subagente: no máximo nível 1 (a sessão principal sobe para 2 quando delega e julga o consolidado).
Anti-laço: mesma situação já julgada reaproveita o veredito; pedido aprovado + só leitura depois passa; teto de 4
julgamentos com modelo por pedido; 3 bloqueios seguidos liberam. Falha do juiz = "NÃO AVALIADO" visível.
Observabilidade: `production/qa/controle/metricas.jsonl` (nível, resultado, ms, nº de ferramentas por execução).

## 4. Skills e agentes — sobreposição e precedência

Sobreposições encontradas (mesma etapa controlada por vários sistemas):
- **Antes de começar:** godmode (skill obrigatória antes de qualquer ação, via hook) × CCGS (Pergunta→Opções→
  Aprovação, "May I write" em 46 agentes e 60 skills) × leis do Eduardo ("não perguntar o óbvio", "certo de primeira").
- **Planejar/delegar:** godmode task-planning/delegated/parallel/team-orchestration × operator-kit
  parallel-dispatch/delegate-with-handback × dev-squad-kit squad-master × CCGS team-* × lane-kit lane-coordinator.
- **Revisar/concluir:** godmode code-review/completion-gate × CCGS /code-review, story-done × operator-kit
  adversarial-refuter/lenses × agentes do usuário (adversarial-coach, multi-perspective-reviewer…) × cq_juiz.
- **Continuidade:** active.md (CCGS) × continuity-kit (handoff, pre-clear, doc-rollup) × operator-kit
  autoprompt_resume/pre-clear-boot-block × session-stop.sh.

Resolução (sem apagar conhecimento): precedência explícita no `CLAUDE.md` (leis > pedido > CLAUDE.md > CCGS >
plugins de processo); a injeção do godmode saiu (as skills continuam disponíveis pela descrição); roteamento em 3
níveis; continuidade = active.md + handoff automático; conclusão = escada de evidência + cq_juiz.

Agentes alterados:
- 18 agentes de implementação do projeto (programadores, `unity-*`, security, qa-tester, prototyper, lead,
  technical-artist, devops, performance): o bloco "Collaboration Protocol" (perguntar arquitetura, propor, "May I
  write" por arquivo) virou o "Protocolo de trabalho" (inspecionar → planejar o necessário → implementar o
  autorizado → validar → relatar). Os `unity-*` ganharam as regras do Unity deste projeto. `maxTurns` 20→50.
- `controle-qualidade`: níveis, escada de evidência, aprovação certa × desnecessária, sem "limite de 2 agentes".
- Usuário (`~/.claude/agents`): gatilhos "PROACTIVELY/Mandatory/Use immediately" de 10 agentes viraram gatilhos
  por risco/pedido; `spec-interviewer` ganhou a regra de proporcionalidade (uma rodada, nada que o contexto responde).
- Não alterados (domínio de design, onde perguntar ao Eduardo é o trabalho): diretores, designers, writer etc.

## 5. Como manter e como desfazer

- **Atualização de plugin desfaz os ajustes** (pasta de versão nova). O `session-start.sh` avisa; reaplicar:
  `python tools/claude/plugins_ajuste.py --aplicar` · conferir: `--conferir`.
- Originais dos plugins: `~/.claude/backups/plugins_ajuste/` · cópia de tudo antes da mudança:
  `~/.claude/backups/reengenharia-2026-12-12/` (projeto, usuário, plugins).
- Projeto: `git revert` do commit da reengenharia.
- Hooks de plugin carregam no INÍCIO da sessão: as mudanças em `hooks.json` valem a partir da próxima sessão.
- Testes: `python -m unittest discover -s tests/unit/ambiente_claude -p "*_test.py"` e
  `python -m unittest discover -s tests/integration/ambiente_claude -p "*_test.py"`.

## 6. Medições (12/12/2026)

| Medida | Antes | Depois |
|---|---|---|
| Processos de hook por chamada Bash (Pre+Post, sem Orca) | 8 + 2 | 5 + 2 |
| Processos por Write/Edit (Pre+Post, sem Orca) | 5 + 3 | 3 + 2 |
| Heartbeat do lane-kit (PostToolUse, toda ferramenta) | 2.279 ms | 261 ms |
| Handoff no Stop | bloqueio + nova rodada; checkpoint ~20 s que falhava | 0,36–0,46 s, sem bloqueio |
| cq_juiz em turno de leitura / mudança pequena | Opus (duração não registrada antes) | ~0,1 s, sem modelo |
| cq_juiz nível 2 (1 execução real) | — | 13,4 s (sonnet) |
Não há medição anterior da duração dos julgamentos Opus (o vereditos.md não guardava tempo); daqui para frente
o `metricas.jsonl` guarda.
