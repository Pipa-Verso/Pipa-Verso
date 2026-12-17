#!/bin/bash
# o12f: $1 = teste (põe o save de teste; o do Eduardo, md5 5e2f9d..., já guardado em o12f_antes) | devolver (devolve o dele e confere)
SV="C:/Users/Usuário/AppData/LocalLow/Pipa Verse/Pipa Verse/save/jogador.json"
MEU="D:/Pipa Verse/Pipa-Verse/tools/agentes_2026-11-12/o12f_antes/save_eduardo_jogador.json"
TESTE="D:/Pipa Verse/Pipa-Verse/tools/agentes_2026-11-06/QQ_streaming/npcs_2026-11-10/save_antes/jogador.json"
md5sum "$MEU" | grep -q 5e2f9d401ff689a8586e90df1911060b || { echo "cópia do save dele errada"; exit 1; }
if [ "$1" = teste ]; then cp "$TESTE" "$SV"; md5sum "$SV"; echo "save de teste posto"
else cp "$MEU" "$SV"; cmp "$MEU" "$SV" && md5sum "$SV" && echo "save do Eduardo devolvido (cmp ok)"; fi
