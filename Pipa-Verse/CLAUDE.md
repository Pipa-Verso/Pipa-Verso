# Claude Code Game Studios -- Game Studio Agent Architecture

Indie game development managed through 49 coordinated Claude Code subagents.
Each agent owns a specific domain, enforcing separation of concerns and quality.

## Technology Stack

- **Engine**: Unity 6000.3.25f1 (Unity 6.3 LTS) — projeto `PipaVerse-Unity63/`
- **Language**: C# — scripts em `PipaVerse-Unity63/Assets/PipaVerse/Scripts`
- **3D**: Blender 5.2 (só pela interface — ver leis em `.claude/cerebro/LEIS.md`)
- **Version Control**: Git (branch de trabalho; commit por caminho, sem push sem ordem)

> Especialistas de motor: use os agentes `unity-*`. Os de Godot e Unreal não se aplicam
> (o projeto Godot foi apagado em 11/12/2026).

## Project Structure

@.claude/docs/directory-structure.md

## Engine Version Reference

<!-- ENGINE-REFERENCE-IMPORT: the line below is engine-specific. /setup-engine
     rewrites it to @docs/engine-reference/<engine>/VERSION.md for the chosen
     engine, so a Unity or Unreal project stops loading the Godot reference every
     session. It defaults to Godot (the template's example engine); skills that
     need the pinned version read docs/engine-reference/<engine>/VERSION.md on
     demand regardless of this import. -->
@docs/engine-reference/unity/VERSION.md


## Technical Preferences

`project.yaml` at the repo root is the primary config store — engine, specialists,
naming, platform, performance, modes. Skills resolve it via `resolve_config`
(see `.claude/docs/config-resolution.md`).

`.claude/docs/technical-preferences.md` is the **legacy fallback**, read on demand
when a key is absent from `project.yaml`. It is no longer imported here: before
`/setup-engine` runs it is almost entirely `[TO BE CONFIGURED]` placeholders, and
after it runs `project.yaml` holds the real values.

## Coordination Rules

@.claude/docs/coordination-rules.md

## Como trabalhar (reengenharia 12/12/2026 — vale para a sessão principal, agentes e skills)

### Precedência (quando duas instruções disputam)
1. Leis do Eduardo — `.claude/cerebro/LEIS.md` e a LEI DO EDUARDO abaixo. Nada passa por cima.
2. O pedido atual do Eduardo (escopo, autorização dada).
3. Este CLAUDE.md (autorização, roteamento, conclusão).
4. Skills e agentes do projeto (CCGS) — conhecimento do domínio e do processo de jogo.
5. Skills de processo dos plugins (godmode, operator-kit, lane-kit, continuity-kit, dev-squad-kit) — só quando
   o nível 3 pedir; nunca uma inspeção de todas as skills antes de responder.

Onde uma skill/agente CCGS diz "May I write this to [filepath]?", "propose architecture before implementing"
ou "ask architecture questions", vale a regra de autorização abaixo: o pedido do Eduardo que manda alterar
JÁ é o "sim" para os arquivos dentro do escopo.

### Autorização e aprovação — quatro coisas diferentes
- **Autorização para executar:** o Eduardo mandou fazer → faça, em todos os arquivos necessários dentro do
  escopo, sem pedir licença por arquivo e sem pedir de novo o que já foi autorizado.
- **Aprovação de decisão de arquitetura:** só quando surgir uma decisão NÃO prevista no pedido que muda a
  estrutura de um sistema (nova dependência, novo subsistema, troca de padrão estabelecido).
- **Aprovação de mudança de escopo:** antes de fazer qualquer coisa além do pedido (lei "só o que ele mandou").
- **Aprovação de ação destrutiva/irreversível/externa:** apagar ou sobrescrever trabalho, push, build/.exe,
  publicar/deploy, gastar dinheiro, mexer em credenciais/permissões, risco de perda de dados, Play dele, e tudo
  que uma lei exige "aprovado" (ex.: Blender antes do Unity, build só com ordem).
Perguntar só quando há ambiguidade que impede executar e que não se resolve lendo o projeto, a memória ou as
leis; nesse caso, todas as perguntas numa rodada só, priorizando as que mudam decisão.

### Roteamento — o nível decide quanto processo usar
- **Nível 1 — direto:** pergunta, correção pequena, ajuste localizado, configuração, escopo evidente. Faça
  você mesmo: sem plano escrito, sem agente, sem skill de processo.
- **Nível 2 — especialista:** área técnica específica (Unity/C#, shader, UI, rede, ferramentas, otimização,
  segurança, testes). Use UM especialista (ou a skill do domínio) só se ele agrega conhecimento que você não
  tem no contexto; senão faça direto seguindo o arquivo do especialista como referência.
- **Nível 3 — coordenado:** vários subsistemas, refatoração arquitetural, alto risco de regressão, ou trabalho
  paralelo de verdade (ex.: lotes do Eduardo com fazedor+corretor em `tools/pedidos_*`). Aí sim: plano curto,
  delegação com as leis coladas no brief, revisão e validação proporcionais.
Nunca use equipe para o que um agente resolve. Delegar exige motivo técnico (paralelismo real, contexto que
não cabe, revisão independente).

### Conclusão por evidência
Diga exatamente em que degrau parou: arquivo criado → código implementado → teste executado → teste aprovado
→ build executado → build aprovado → funcionalidade validada (Play/jogo, com print/medida). Nunca apresente um
degrau como outro. O que não foi executado é dito como "não executado", com o motivo. Validação proporcional:
mudança trivial não exige suíte inteira; mudança de risco exige prova do risco.
O hook `cq_juiz.py` confere isso por risco (níveis 0–3; ver `production/qa/controle/config.json`).

## Coding Standards

@.claude/docs/coding-standards.md

## Context Management

Read `.claude/docs/context-management.md` on demand — it is a reference, not
session context. Two of its conventions are load-bearing and cited by name
elsewhere in the repo, so they are restated here rather than lost:

- **`production/session-state/active.md` is the session checkpoint.** The file is
  the memory, not the conversation. Read it first after any compaction, crash, or
  `/clear`.
- **Helpers in `.claude/scripts/` emit observations, never verdicts.** A script
  that scores or judges will eventually contradict a mode or override it cannot
  see. (Cited by `artifact-check.sh` and `adr-dep-graph.sh`.)

## LEI DO EDUARDO — NUNCA TORCER OU DISTORCER MEMBROS DO CORPO (14/10/2026, repetida pela 4ª vez)

**Nenhum membro do corpo humano pode ser torcido, dobrado ou esmagado fora do que a anatomia permite, em NENHUM quadro de
NENHUMA animação.** Tornozelo: ponta do pé no máximo 20° para cima e 35° para baixo, e o pé NUNCA girado em volta da canela além
de ±30° (inversão/eversão) nem fora do plano da perna além de ±45°. Punho ±80°/±30°, torção do antebraço distribuída nos ossos
*Twist* (≤36°). Joelho só dobra para trás (0…140°), cotovelo só para a palma (0…145°). Toda junta dentro de
`tools/animacao/biomecanica.py` (classe `Biomecanica`) — o conferidor é OBRIGATÓRIO em todo gerador, em todos os quadros.

Como cumprir, sem exceção:
1. Toda rotação aplicada a um pé/mão é SÓ a inclinação da superfície onde ele apoia (pitch/roll) mais o giro pedido para aquele
   pé; nunca aplicar a um osso a matriz de outro objeto inteira (foi assim que o pé girou 90° no skate em 14/10).
2. Antes de mostrar qualquer animação ao Eduardo: rodar `Biomecanica` em TODOS os quadros, medir o tornozelo de verdade
   (canela × pé), olhar fotos em zoom de CADA junta (tornozelos, joelhos, punhos, cotovelos, pescoço) em cada fase.
   Se qualquer uma estiver fora, NÃO mostrar — corrigir primeiro. Nunca mandar aprovar com um membro danificado.
3. Malha nunca distorcida: medir a distorção da malha nas juntas; contato (pé no chão/shape, mão no objeto) na MALHA, a ≤ 8 mm.
4. NENHUM membro entra no corpo (14/10/2026, mãos dentro do quadril no skate): em TODO quadro medir a malha de braços, mãos e
   pernas contra a malha do tronco/quadril/outra perna (BVH, vértice dentro = falha) e corrigir afastando o membro antes de
   mostrar. Vale também para animação vinda de outro jogo/clipe (proporções diferentes do nosso avatar causam colisão).
5. OBJETOS SÃO SÓLIDOS — NADA ENTRA EM NADA (15/10/2026, pé dentro do shape na remada e no ollie): medir em TODO quadro a
   MALHA do pé/mão contra a MALHA do objeto (shape, bola, bike, chão real z=0 — nunca uma altura estimada) e corrigir antes de
   mostrar: no apoio o membro sobe o necessário; quando o objeto segue o corpo (ollie), o objeto se afasta. Relatório do
   gerador deve trazer "PÉ×OBJETO" em mm (≤ 1 mm). `tools/animacao/colisao.py` (pe_no_shape).
6. Isto vale para TODAS as animações (pessoas, animais, NPCs, jogador), em Blender e no Unity (poses calculadas também).
