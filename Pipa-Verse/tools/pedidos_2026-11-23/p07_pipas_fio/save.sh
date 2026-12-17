#!/bin/bash
# save.sh guardar|devolver  (save do Eduardo, md5 5e2f9d401ff689a8586e90df1911060b)
S="$(cygpath -m "$USERPROFILE")/AppData/LocalLow/Pipa Verse/Pipa Verse/save/jogador.json"; C="D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-11-23/p07_pipas_fio/jogador_original.json"
if [ "$1" = guardar ]; then cp -p "$S" "$C"; md5sum "$C"; else cp -p "$C" "$S"; cmp "$S" "$C" && echo cmp_ok; md5sum "$S"; fi
