#!/bin/bash
# T7 — desfaz o aplicar.sh: devolve do antes/ tudo o que foi escrito/apagado, apaga os .cs novos e devolve a foto_equipe.
PV="D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63/Assets/PipaVerse"; T="D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-12-12b/t7_sem_digo"
cd "$T" || exit 1
for f in Historia/Carteira.cs JogoAjudantes.cs JogoDigoPraca.cs JogoQuarto.cs; do rm -f "$PV/Scripts/$f" "$PV/Scripts/$f.meta"; done
cp -rp antes/Scripts/. "$PV/Scripts/"; cp -rp antes/PipaVerse/. "$PV/"; [ -d antes/Editor ] && cp -rp antes/Editor/. "$PV/Editor/"
mkdir -p "$PV/Resources/Prologo"; mv "$PV/Resources/Quarto/foto_equipe.png" "$PV/Resources/Quarto/foto_equipe.png.meta" "$PV/Resources/Prologo/" 2>/dev/null
rmdir "$PV/Resources/Quarto" 2>/dev/null; rm -f "$PV/Resources/Quarto.meta"
echo "revertido; conferir: diff -rq antes/Scripts \"$PV/Scripts\" | grep -v 'Only in'"
