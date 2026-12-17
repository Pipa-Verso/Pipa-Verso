#!/bin/bash
# gera a lista de substituições (novo/ x base/) e compila fora do Unity
T="D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-12-12b/t7_sem_digo"; L="$T/compilar/subs.txt"; : > "$L"
cd "$T/base"; for f in $(find . -name "*.cs" | sed 's#^\./##'); do
  if [ ! -f "$T/novo/$f" ]; then echo "PipaVerse/Scripts/$f|" >> "$L"; elif ! cmp -s "$f" "$T/novo/$f"; then echo "PipaVerse/Scripts/$f|$T/novo/$f" >> "$L"; fi; done
cd "$T/novo"; for f in $(find . -name "*.cs" | sed 's#^\./##'); do [ -f "$T/base/$f" ] || echo "PipaVerse/Scripts/$f|$T/novo/$f" >> "$L"; done
echo "mudados/apagados/novos: $(wc -l < "$L")"
cd "$T/compilar" && python -I compilar.py "$L" > saida.txt 2>&1; head -1 saida.txt
