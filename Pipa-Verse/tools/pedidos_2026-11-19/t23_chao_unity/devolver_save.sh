#!/bin/bash
# devolve o save do Eduardo e confere (cmp + md5)
S="C:/Users/Usuário/AppData/LocalLow/Pipa Verse/Pipa Verse/save"; W="D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-11-19/t23_chao_unity/save"
cp "$S/jogador.json" "$W/save_teste_depois.json" 2>/dev/null
cp "$W/jogador_eduardo_original.json" "$S/jogador.json"; cp "$W/jogador_eduardo_original.json.bak" "$S/jogador.json.bak"; rm -f "$S/jogador.json.tmp"
cmp "$S/jogador.json" "$W/jogador_eduardo_original.json" && cmp "$S/jogador.json.bak" "$W/jogador_eduardo_original.json.bak" && echo "cmp OK" && md5sum "$S/jogador.json" "$S/jogador.json.bak"
