#!/bin/bash
# P07 (25/11): commit SÓ dos caminhos do P07 — nunca o índice inteiro (o 4803e70e9 levou arquivos da outra sessão que estavam no
# índice; o e06fea3bc levou um desfazer pela metade). Regra do REGRAS.md: `git commit ... -- <seus caminhos>`, nunca add -A / commit -a.
# Uso: bash commit_meus.sh <arquivo_da_mensagem> <caminho> [caminho...]   (rodar na raiz do repositório)
# Cada caminho entra se existe no disco ou se o git já o conhece (apagado = a remoção entra); os outros são ignorados (com aviso).
# `git commit -- <caminhos>` grava só esses caminhos, mesmo que outra sessão tenha coisas no índice.
MSG="$1"; shift; cd "D:/Pipa Verse/Pipa-Verse" || exit 1
OK=()
for p in "$@"; do
  if [ -e "$p" ] || [ -n "$(git ls-files -- "$p" 2>/dev/null | head -1)" ]; then OK+=("$p"); else echo "commit_meus: ignorado (não existe nem é conhecido): $p"; fi
done
[ ${#OK[@]} -eq 0 ] && { echo "commit_meus: nenhum caminho"; exit 1; }
git add -- "${OK[@]}" 2>/dev/null
git -c user.name="iMagik367" -c user.email="imagikstudiosproducoes@gmail.com" commit -q -F "$MSG" -- "${OK[@]}" && git log --oneline -1 | cut -c1-120
