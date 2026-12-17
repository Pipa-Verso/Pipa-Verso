#!/bin/bash
# T7 — aplica no Assets (fonte) o que foi preparado e conferido fora: .cs (final/, merge de 3 vias), apagados, Resources.
# Exige: trava do Unity com o dono T7 e o editor fora do Play. Faz backup em antes/ e grava aplicado.txt.
set -u
T="D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-12-12b/t7_sem_digo"; TOOLS="D:/Pipa Verse/Pipa-Verse/tools"
PV="D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63/Assets/PipaVerse"; S="$PV/Scripts"; TR="$TOOLS/pedidos_2026-12-12b/travas"
grep -q "^t7" "$TOOLS/.trava_unity/dono.txt" 2>/dev/null || { echo "SEM TRAVA DO UNITY"; exit 1; }
cd "$T"
mapfile -t TOC < <(tr -d "\r" < tocados.txt)
pegas=()
solta() { for n in "${pegas[@]}"; do rmdir "$TR/$n" 2>/dev/null; done; }
for f in "${TOC[@]}"; do n=$(basename "$f"); if mkdir "$TR/$n" 2>/dev/null; then pegas+=("$n"); else echo "TRAVA DE .cs OCUPADA: $n"; solta; exit 1; fi; done
python -I preparar_final.py | tee preparar_final.txt | tail -1 | grep -q "^OK" || { echo "MERGE COM CONFLITO"; solta; exit 1; }
python -I -X utf8 compilar/compilar.py compilar/subs_final.txt > compilar/saida_final.txt 2>&1
head -1 compilar/saida_final.txt | grep -q "error CS: 0" || { echo "COMPILACAO OFFLINE COM ERRO"; head -1 compilar/saida_final.txt; solta; exit 1; }
if tasklist | grep -q "^Unity.exe"; then r=$(cd "$TOOLS" && bash rs.sh so_play.cs 50); [[ "$r" == *"play=False"* ]] || { echo "EDITOR EM PLAY: $r"; solta; exit 1; }; else echo "editor fechado: grava sem Play"; fi
# backup
rm -rf antes; mkdir -p antes/Scripts antes/PipaVerse
for f in "${TOC[@]}"; do [ -f "$S/$f" ] && { mkdir -p "antes/Scripts/$(dirname "$f")"; cp -p "$S/$f" "antes/Scripts/$f"; [ -f "$S/$f.meta" ] && cp -p "$S/$f.meta" "antes/Scripts/$f.meta"; }; done
mkdir -p antes/PipaVerse/Resources/Historia; cp -p "$PV/Resources/Historia/marcadores.json" antes/PipaVerse/Resources/Historia/
: > aplicado.txt
# .cs
for f in "${TOC[@]}"; do
  if [ -f "final/$f" ]; then mkdir -p "$S/$(dirname "$f")"; cp "final/$f" "$S/$f"; echo "escrito Scripts/$f" >> aplicado.txt
  else rm -f "$S/$f" "$S/$f.meta"; echo "apagado Scripts/$f (+.meta)" >> aplicado.txt; fi
done
# Resources e lixo (lista_apagar.txt); foto_equipe muda para Resources/Quarto com o mesmo .meta (GUID)
mkdir -p "$PV/Resources/Quarto"
mv "$PV/Resources/Prologo/foto_equipe.png" "$PV/Resources/Quarto/foto_equipe.png" && mv "$PV/Resources/Prologo/foto_equipe.png.meta" "$PV/Resources/Quarto/foto_equipe.png.meta" && echo "movido Resources/Prologo/foto_equipe.png -> Resources/Quarto/ (+.meta)" >> aplicado.txt
while IFS= read -r l; do
  l="${l%%#*}"; l="$(echo "$l" | sed 's/[[:space:]]*$//')"; [ -z "$l" ] && continue
  shopt -s nullglob; alvos=( "$PV"/${l%/} ); shopt -u nullglob
  for a in "${alvos[@]}"; do
    rel="${a#$PV/}"; mkdir -p "antes/PipaVerse/$(dirname "$rel")"
    cp -rp "$a" "antes/PipaVerse/$rel"; [ -f "$a.meta" ] && cp -p "$a.meta" "antes/PipaVerse/$rel.meta"
    rm -rf "$a" "$a.meta"; echo "apagado $rel (+.meta)" >> aplicado.txt
  done
done < lista_apagar.txt
cp novo_res/Resources/Historia/marcadores.json "$PV/Resources/Historia/marcadores.json"; echo "escrito Resources/Historia/marcadores.json" >> aplicado.txt
solta
echo "APLICADO: $(wc -l < aplicado.txt) linhas"
