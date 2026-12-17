#!/bin/bash
# põe o save de TESTE no lugar (o original do Eduardo está copiado aqui: jogador_eduardo_original.json/.bak)
S="C:/Users/Usuário/AppData/LocalLow/Pipa Verse/Pipa Verse/save"; T="D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-11-18/t4"
md5sum "$T/jogador_eduardo_original.json" | grep -q 5e2f9d401ff689a8586e90df1911060b || { echo "cópia do original errada!"; exit 1; }
cp "$T/save_teste.json" "$S/jogador.json"; echo "save de teste no lugar"
