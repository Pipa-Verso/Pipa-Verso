#!/bin/bash
# 29/10/2026 — instala a forma do menino/menina (FormaCorpo + ganchos) no projeto. Desfaz sozinho se a compilação quebrar.
T="D:/Pipa Verse/Pipa-Verse/tools"; S="D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63/Assets/PipaVerse/Scripts"; U="$T/corpos/unity"
cd "$T"
r=$(bash rs.sh so_play.cs 50 | grep -o 'play=[A-Za-z]* compilando=[A-Za-z]*'); echo "$r"
[ "$r" = "play=False compilando=False" ] || { echo "PARADO: Unity ocupado"; exit 1; }
grep -q pipa-verse-74 .trava_unity/dono.txt 2>/dev/null || mkdir .trava_unity 2>/dev/null || { echo "PARADO: trava ocupada ($(cat .trava_unity/dono.txt))"; exit 1; }
echo "corpos menino/menina (pipa-verse-74) 29/10" > .trava_unity/dono.txt
LOG="$LOCALAPPDATA/Unity/Editor/Editor.log"; ANTES=$(wc -l < "$LOG")
cp "$U/FormaCorpo.cs" "$S/AvatarProprio/FormaCorpo.cs"
cp "$U/AvatarMontado.cs" "$S/AvatarProprio/AvatarMontado.cs"
cp "$U/RoupasGenies.cs" "$S/Demo/RoupasGenies.cs"
cp "$U/RoupaArtForge.cs" "$S/Avatar/RoupaArtForge.cs"
cp "$U/FormaCorpoOssos.cs" "$S/AvatarProprio/FormaCorpoOssos.cs"
bash rs.sh refresh.cs 120 >/dev/null 2>&1 || true
for i in $(seq 1 40); do r=$(bash rs.sh so_play.cs 50 | grep -o 'compilando=[A-Za-z]*'); [ "$r" = "compilando=False" ] && break; sleep 5; done
sleep 3
ERR=$(tail -n +$ANTES "$LOG" | grep "error CS" | sort -u)
if [ -n "$ERR" ]; then
  echo "ERRO DE COMPILAÇÃO — desfazendo:"; echo "$ERR"
  rm -f "$S/AvatarProprio/FormaCorpo.cs" "$S/AvatarProprio/FormaCorpo.cs.meta" "$S/AvatarProprio/FormaCorpoOssos.cs" "$S/AvatarProprio/FormaCorpoOssos.cs.meta"
  cp "$U/antes/AvatarMontado.cs" "$S/AvatarProprio/AvatarMontado.cs"; cp "$U/antes/RoupasGenies.cs" "$S/Demo/RoupasGenies.cs"; cp "$U/antes/RoupaArtForge.cs" "$S/Avatar/RoupaArtForge.cs"
  bash rs.sh refresh.cs 120 >/dev/null 2>&1 || true
  rm -f .trava_unity/dono.txt; rmdir .trava_unity; exit 1
fi
echo "compilou: 0 error CS"   # a trava fica comigo para o teste; solto no fim
