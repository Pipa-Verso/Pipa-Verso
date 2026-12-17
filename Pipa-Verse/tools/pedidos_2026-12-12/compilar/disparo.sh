#!/bin/bash
# 12/12: dispara a compilação 1.1.27 quando o CQ aprovar o item 9 e soltar a trava.
# Antes, aplica a ordem do Eduardo (12/12 ~15:50): jogo novo começa com 20000 Reelo Coins.
cd "D:/Pipa Verse/Pipa-Verse" || exit 1
until [ ! -d tools/.trava_unity ] && ! tasklist | grep -q "^Unity.exe"; do sleep 15; done
M=$(git log -1 --format=%s)
echo "$(date +%T) trava livre; último commit: $M"
if echo "$M" | grep -qi "aprovad" && ! echo "$M" | grep -qi "reprovad\|pendente"; then
  F=PipaVerse-Unity63/Assets/PipaVerse/Scripts/Demo/EstadoDemo.cs
  mkdir tools/.trava_unity || { echo "trava ocupada"; exit 1; }
  echo "Claude coins 20000 $(date +%T)" > tools/.trava_unity/dono.txt
  sed -i 's/public const int COINS_INICIAIS = 2000, RUBIS_INICIAIS = 300;/public const int COINS_INICIAIS = 20000, RUBIS_INICIAIS = 300;/' "$F"
  sed -i 's|// saldo inicial de todo jogo novo (Novo/Resetar): 19/10/2026, o Eduardo fixou 2000 Reelo Coins + 300 Reelo Rubis|// saldo inicial de todo jogo novo (Novo/Resetar): 12/12/2026, o Eduardo mandou 20000 Reelo Coins (era 2000) + 300 Reelo Rubis|' "$F"
  grep -n "COINS_INICIAIS = " "$F"
  grep -q "COINS_INICIAIS = 20000" "$F" || { echo "FALHOU troca das coins"; rmdir_ok=$(rm -rf tools/.trava_unity); exit 1; }
  git add -- "$F" && git commit -q -m "feat(pedido-12-12): jogo novo começa com 20000 Reelo Coins (ordem do Eduardo)

Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>" -- "$F"; git log --oneline -1
  rm -rf tools/.trava_unity
  bash tools/pedidos_2026-12-12/compilar/gerar_lista.sh 2>/dev/null
  echo "$(date +%T) DISPARANDO COMPILAÇÃO 1.1.27"
  bash tools/pedidos_2026-12-12/compilar/compilar_1212.sh
else
  echo "$(date +%T) NÃO DISPAROU: veredito não é aprovação"
fi
