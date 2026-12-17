#!/bin/bash
# validate-git.sh — PreToolUse(Bash): despachante único para validate-commit.sh e validate-push.sh.
#
# Reengenharia 12/12/2026: antes os dois scripts eram registrados separados e AMBOS abriam um bash em
# TODO comando Bash (≈220 ms cada) só para descobrir que o comando não era git. Agora um processo lê a
# entrada uma vez e só chama o script certo quando o comando tem `git commit` / `git push`.
# Os scripts originais não mudaram. Código de saída: o do script chamado (2 = bloqueia, ex.: JSON inválido
# no commit); 0 quando não é git.
INPUT=$(cat)
DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
RC=0
if printf '%s' "$INPUT" | grep -qE '"command"[[:space:]]*:[[:space:]]*"[^"]*git[[:space:]]+(-C[[:space:]]+[^"]*[[:space:]]+)?commit'; then
    printf '%s' "$INPUT" | bash "$DIR/validate-commit.sh" || RC=$?
fi
if printf '%s' "$INPUT" | grep -qE '"command"[[:space:]]*:[[:space:]]*"[^"]*git[[:space:]]+(-C[[:space:]]+[^"]*[[:space:]]+)?push'; then
    printf '%s' "$INPUT" | bash "$DIR/validate-push.sh" || { r=$?; [ "$r" -gt "$RC" ] && RC=$r; }
fi
exit $RC
