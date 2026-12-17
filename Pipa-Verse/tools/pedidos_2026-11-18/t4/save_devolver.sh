#!/bin/bash
# devolve o save do Eduardo e confere (cmp + md5)
S="C:/Users/Usuário/AppData/LocalLow/Pipa Verse/Pipa Verse/save"; T="D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-11-18/t4"
cp "$S/jogador.json" "$T/save_teste_depois.json" 2>/dev/null
cp "$T/jogador_eduardo_original.json" "$S/jogador.json"; cp "$T/jogador_eduardo_original.json.bak" "$S/jogador.json.bak"; rm -f "$S/jogador.json.tmp"
cmp "$S/jogador.json" "$T/jogador_eduardo_original.json" && cmp "$S/jogador.json.bak" "$T/jogador_eduardo_original.json.bak" && md5sum "$S/jogador.json" "$S/jogador.json.bak"
