#!/bin/bash
# 10/12/2026 — condutor do teste FÍSICO da puxada: Espaço e mouse de verdade (SendInput) na Game view do Unity63 em foco.
# Cada fase: escreve o nome em fase_fisico.txt (o puxada_fisico.cs mede), toca o Espaço 8× a cada 333 ms movendo o mouse, tira print, volta a "-".
cd "D:/Pipa Verse/Pipa-Verse"
D=tools/pedidos_2026-12-10/puxada_mouse; FF=$D/play/fase_fisico.txt; EV=production/qa/evidence/puxada_mouse_2026-12-10
P="powershell -NoProfile -ExecutionPolicy Bypass -File $D/fisico/entrada.ps1"
fase() {  # nome dx dy k arquivo
  $P foco Unity >/dev/null; echo -n "$1" > $FF
  $P toques 0x20 8 333 $2 $3 $4 >/dev/null
  $P print "$(cygpath -w "$(pwd)/$EV/$5")" >/dev/null
  echo -n "-" > $FF; sleep 4
}
$P foco Unity; sleep 1   # cursor já travado por um clique na Game view (clicar de novo = puxão do botão esquerdo)
fase "F0 Espaço sem mexer o mouse" 0 0 0 u10_sem_mouse.png
fase "F1 Espaço + mouse para CIMA" 0 m25 2 u11_mouse_cima.png
fase "F2 Espaço + mouse para BAIXO" 0 25 2 u12_mouse_baixo.png
fase "F3 Espaço + mouse para a DIREITA" 20 0 8 u13_mouse_direita.png
fase "F4 Espaço + mouse para a ESQUERDA" m20 0 8 u14_mouse_esquerda.png
echo -n "FIM" > $FF
