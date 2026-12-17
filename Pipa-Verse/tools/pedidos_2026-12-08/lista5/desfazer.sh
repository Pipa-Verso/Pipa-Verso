#!/bin/bash
R="D:/Pipa Verse/Pipa-Verse"; L="$R/tools/pedidos_2026-12-08/lista5"; A="$R/PipaVerse-Unity63/Assets/PipaVerse"
for f in $(cd "$L/antes" && find . -type f | sed "s#^./##"); do cp "$L/antes/$f" "$A/$f"; echo "voltou $f"; done
for f in $(cd "$L/novos" && find . -type f -name "*.cs" | sed "s#^./##"); do rm -f "$A/$f" "$A/$f.meta"; echo "removido $f"; done
