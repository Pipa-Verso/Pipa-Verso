#!/bin/bash
# post-write.sh — PostToolUse(Write|Edit): despachante único para validate-assets.sh e validate-skill-change.sh.
#
# Reengenharia 12/12/2026: os dois eram registrados separados e abriam um bash cada em TODA escrita, para
# sair logo em seguida quando o caminho não era `assets/` (convenção CCGS; o Unity usa `Assets/`, que não
# casa) nem `.claude/skills/`. Agora só o script do caminho certo roda. Os scripts originais não mudaram.
INPUT=$(cat)
DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
CAMINHO=$(printf '%s' "$INPUT" | grep -oE '"file_path"[[:space:]]*:[[:space:]]*"[^"]*"' | head -1 | sed 's|\\\\|/|g; s|\\|/|g')
RC=0
case "$CAMINHO" in
    *assets/*) printf '%s' "$INPUT" | bash "$DIR/validate-assets.sh" || RC=$? ;;
esac
case "$CAMINHO" in
    *.claude/skills/*) printf '%s' "$INPUT" | bash "$DIR/validate-skill-change.sh" || { r=$?; [ "$r" -gt "$RC" ] && RC=$r; } ;;
esac
exit $RC
