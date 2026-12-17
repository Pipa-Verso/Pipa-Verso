#!/bin/bash
# 25/11/2026 19:10 (P01, ordem do coordenador 19:03): espera a trava, roda UM editor/UM Play (bowl que falta + regressão + fotos)
# e SEMPRE limpa ao sair (trap EXIT — também se a rodada falhar ou este laço morrer esperando): fecha o Unity do P01 se aberto,
# restaura o QualitySettings, tira o P01 da fila e solta as duas travas (só se o dono for o P01).
R="/d/Pipa Verse/Pipa-Verse"; T="$R/tools"; P="$T/pedidos_2026-11-23/p01_skate_rampa"; S="$P/medidas/rodada_p01s6_saida.txt"
PEGUEI=0
limpar() {
  local cod=$?
  if [ "$PEGUEI" = 1 ]; then
    if [ "$(tasklist | grep -ci unity.exe)" != 0 ]; then
      powershell -c "\$p=Get-Process Unity -ErrorAction SilentlyContinue | Where-Object { \$_.MainWindowTitle -match 'PipaVerse-Unity63' }; if(\$p){\$p.CloseMainWindow() | Out-Null; Start-Sleep 20; \$p=Get-Process -Id \$p.Id -ErrorAction SilentlyContinue; if(\$p){Stop-Process -Id \$p.Id -Force}}" >/dev/null 2>&1
    fi
    git -C "$R" checkout -- PipaVerse-Unity63/ProjectSettings/QualitySettings.asset
    grep -v "^P01" "$T/.fila_unity.txt" > "$T/.fila_tmp" && mv "$T/.fila_tmp" "$T/.fila_unity.txt"
    for d in .trava_unity .trava_codigo; do grep -q "^P01" "$T/$d/dono.txt" 2>/dev/null && { rm -f "$T/$d/dono.txt"; rmdir "$T/$d"; }; done
    echo "$(date +%T) LIMPEZA: Unity fechado ($(tasklist | grep -ci unity.exe) Unity.exe), QualitySettings restaurado, fila sem P01, travas soltas ($(ls -d "$T"/.trava_* 2>/dev/null | wc -l) travas no disco)" >> "$S"
  fi
  echo "saida=$cod" >> "$S"
}
trap limpar EXIT
trap 'exit 130' INT TERM
until mkdir "$T/.trava_unity" 2>/dev/null; do sleep 20; done
PEGUEI=1; echo "P01 — bowl — $(date +%H:%M)" > "$T/.trava_unity/dono.txt"
until mkdir "$T/.trava_codigo" 2>/dev/null; do sleep 20; done
cp "$T/.trava_unity/dono.txt" "$T/.trava_codigo/"
echo "$(date +%T) trava pega" > "$S"
until [ "$(tasklist | grep -ci unity.exe)" = 0 ]; do sleep 5; done
cd "$P" && rm -f medidas/p01s6_etapas.txt
bash rodada_p01_skate.sh >> "$S" 2>&1
