#!/bin/bash
# T6: espera a vez — 1ª da fila_trava.txt, trava do Unity livre E 0 "error CS" depois da última compilação pedida no Editor.log.
cd "/d/Pipa Verse/Pipa-Verse/tools"; L="$LOCALAPPDATA/Unity/Editor/Editor.log"
erros(){ awk '/\[ScriptCompilation\] Requested/{n=0} /error CS/{n++} END{print n+0}' "$L"; }
until [ "$(head -1 pedidos_2026-12-12b/fila_trava.txt)" = "t6" ] && [ ! -d .trava_unity ] && [ "$(erros)" = "0" ]; do sleep 5; done
echo "MINHA VEZ $(date) erros_cs=$(erros)"
