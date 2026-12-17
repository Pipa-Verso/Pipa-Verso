#!/bin/bash
# desfaz o instalar.sh: devolve os .cs "antes" (use com a trava e play=False)
cd "D:/Pipa Verse/Pipa-Verse/tools" || exit 9
B=pipas_3varetas/1B; S=../PipaVerse-Unity63/Assets/PipaVerse/Scripts
for f in $(cd $B/antes && find . -name "*.cs"); do cp "$B/antes/$f" "$S/$f"; done; echo devolvidos
