#!/bin/bash
# T7 — passo 3 (depois das cenas gravadas por t07_cenas.cs): apaga Historia/FolhasNoVento.cs (+.meta) e o VentoAtual do JogoQuarto
# (só o FolhasNoVento usava). Exige a trava do Unity com a T7, fora do Play, e as cenas já sem o GUID do script.
set -u
T="D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-12-12b/t7_sem_digo"; TOOLS="D:/Pipa Verse/Pipa-Verse/tools"
PV="D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63/Assets/PipaVerse"; S="$PV/Scripts"; TR="$TOOLS/pedidos_2026-12-12b/travas"
G=e7d4caf798984494b7918341f478eebd
grep -q "^t7" "$TOOLS/.trava_unity/dono.txt" 2>/dev/null || { echo "SEM TRAVA DO UNITY"; exit 1; }
for c in "Cenas/ReeloCity.unity" "Gerado/Cidade/Setores/Perto_-1_-1.unity"; do grep -q "$G" "$PV/$c" && { echo "CENA AINDA USA FolhasNoVento: $c"; exit 1; }; done
cd "$T"
cmp -s "$S/JogoQuarto.cs" final/JogoQuarto.cs || { echo "JogoQuarto.cs DO ASSETS DIFERENTE DO final/"; exit 1; }
mkdir "$TR/JogoQuarto.cs" || exit 1; mkdir "$TR/FolhasNoVento.cs" || { rmdir "$TR/JogoQuarto.cs"; exit 1; }
solta() { rmdir "$TR/JogoQuarto.cs" "$TR/FolhasNoVento.cs" 2>/dev/null; }
python -I -X utf8 compilar/compilar.py compilar/subs_passo3.txt > compilar/saida_passo3.txt 2>&1
head -1 compilar/saida_passo3.txt | grep -q "error CS: 0" || { echo "COMPILACAO OFFLINE COM ERRO"; solta; exit 1; }
r=$(cd "$TOOLS" && bash rs.sh so_play.cs 50); [[ "$r" == *"play=False"* ]] || { echo "EDITOR EM PLAY: $r"; solta; exit 1; }
mkdir -p antes/Scripts/Historia antes/passo3; cp -p "$S/Historia/FolhasNoVento.cs" "$S/Historia/FolhasNoVento.cs.meta" antes/Scripts/Historia/; cp -p "$S/JogoQuarto.cs" antes/passo3/
cp passo3/JogoQuarto.cs "$S/JogoQuarto.cs"; echo "escrito Scripts/JogoQuarto.cs" >> aplicado.txt
rm -f "$S/Historia/FolhasNoVento.cs" "$S/Historia/FolhasNoVento.cs.meta"; echo "apagado Scripts/Historia/FolhasNoVento.cs (+.meta)" >> aplicado.txt
cp passo3/JogoQuarto.cs final/JogoQuarto.cs; cp passo3/JogoQuarto.cs novo/JogoQuarto.cs
solta; echo "PASSO3 APLICADO"
