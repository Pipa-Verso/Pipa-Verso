"""handoff_sem_bloqueio — invólucro do handoff_guard (continuity-kit) para Stop e PreCompact. NUNCA bloqueia.

Por quê (reengenharia 12/12/2026):
  - o handoff_guard original BLOQUEAVA o primeiro Stop de toda tarefa pedindo /pre-clear, o que gerava uma
    segunda rodada de trabalho e um segundo julgamento do cq_juiz a cada resposta;
  - a cada Stop/PreCompact ele tentava um checkpoint git (`git add -A` num índice privado) que neste repositório
    leva ~20 s, estoura o orçamento e NUNCA gravou nada (0 refs em refs/hpp/).

O que faz: marca o payload como 2ª tentativa (`stop_hook_active=True`), então o guard grava o handoff
automático (degraded-auto) quando não há um recente (<15 min) e libera; desliga o checkpoint git
(HPP_TURN_CHECKPOINT=off, chave oficial do kit; quem quiser ligar exporta HPP_TURN_CHECKPOINT=on).
Mensagens de sucesso viram silêncio; falhas aparecem. Qualquer erro = {} (fail-open).

Instalado por tools/claude/plugins_ajuste.py em <continuity-kit>/hooks/ (fonte versionada: tools/claude/).
"""
import json
import os
import sys


def main() -> int:
    try:
        payload = json.loads(sys.stdin.read() or "{}")
    except ValueError:
        payload = {}
    os.environ.setdefault("HPP_TURN_CHECKPOINT", "off")
    resultado = {}
    try:
        sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
        import handoff_guard  # noqa: E402 — vive na mesma pasta do plugin

        if payload.get("hook_event_name", "Stop") == "Stop":
            payload["stop_hook_active"] = True
        resultado = handoff_guard.handle(payload) or {}
        resultado.pop("decision", None)
        resultado.pop("reason", None)
        msg = resultado.get("systemMessage", "")
        if msg and "failed" not in msg and "error" not in msg:
            resultado.pop("systemMessage", None)
    except Exception as e:  # noqa: BLE001 — continuidade é auxiliar: nunca derruba o fim da resposta
        resultado = {"systemMessage": f"handoff: erro ignorado ({e})"}
    sys.stdout.write(json.dumps(resultado, ensure_ascii=False))
    return 0


if __name__ == "__main__":
    sys.exit(main())
