#!/bin/bash
# ITEM 8 (29/10/2026): rodada 1 — aplica o Triplanar.shader (Forward+), entra no Play às 03:20, mede o estado real da noite e prova
# variações (F = força dos postes, A = ambiente, P = exposição) nos 3 lugares; sai, devolve o save, solta a trava.
T="D:/Pipa Verse/Pipa-Verse/tools"; cd "$T"
I=agentes_29-10/item08_luz_postes; SH=../PipaVerse-Unity63/Assets/PipaVerse/Shaders/Triplanar.shader
SV="/c/Users/Usuário/AppData/LocalLow/Pipa Verse/Pipa Verse/save"; B=$I/save_backup; mkdir -p $B
LOG="$LOCALAPPDATA/Unity/Editor/Editor.log"
r(){ timeout 150 bash rs.sh "$1" "${2:-80}" | grep -o '"result":"[^"]*"\|error CS[^,]*\|"message":"[^U][^"]*' | head -3; }
a(){ sed "s#@ARG@#$2#" "ue/rs/$1.cs" > "ue/rs/$1_tmp.cs"; r "$1_tmp.cs"; }
fim(){ r parar_play.cs; for i in $(seq 1 20); do x=$(timeout 80 bash rs.sh so_play.cs 50 | grep -o 'play=[A-Za-z]* compilando=[A-Za-z]*'); [ "$x" = "play=False compilando=False" ] && break; sleep 5; done
  cmp "$SV/jogador.json" $B/jogador.json && cmp "$SV/jogador.json.bak" $B/jogador.json.bak && echo SAVE_IGUAL || { cp -p $B/jogador.json $B/jogador.json.bak "$SV/"; echo SAVE_DEVOLVIDO; cmp "$SV/jogador.json" $B/jogador.json && echo SAVE_CONFERIDO; }
  r com_gravar.cs; rm -f .trava_unity/dono.txt; rmdir .trava_unity && echo TRAVA_SOLTA; }
until mkdir .trava_unity 2>/dev/null; do echo "trava ocupada: $(cat .trava_unity/dono.txt 2>/dev/null)"; sleep 3; done
echo "ITEM 8 luz dos postes (agente 29/10) rodada 2" > .trava_unity/dono.txt; date +%H:%M:%S
x=$(timeout 80 bash rs.sh so_play.cs 50 | grep -o 'play=[A-Za-z]* compilando=[A-Za-z]*'); echo "$x"
[ "$x" = "play=False compilando=False" ] || { rm -f .trava_unity/dono.txt; rmdir .trava_unity; echo ABORTA; exit 1; }
cp -p "$SV/jogador.json" "$SV/jogador.json.bak" $B/
# CicloDiaNoite: aplica SÓ o trecho do item 8 sobre o arquivo ATUAL do Assets (item 11 pode ter mexido)
CI=../PipaVerse-Unity63/Assets/PipaVerse/Scripts/Mundo/CicloDiaNoite.cs
if ! grep -q "item 8" $CI; then
  cp -p $CI $I/antes/CicloDiaNoite_antes_rodada2.cs
  L0=$(wc -l < "$LOG")
  python $I/patch_ciclo.py $CI 5.0 0.5 0.05 || { rm -f .trava_unity/dono.txt; rmdir .trava_unity; echo ABORTA_PATCH; exit 1; }
  for i in $(seq 1 30); do x=$(timeout 150 bash rs.sh estado.cs 120 | grep -o 'play=[A-Za-z]* compilando=[A-Za-z]*'); echo "$x" | grep -q 'compilando=False' && break; sleep 6; done
  sleep 5; x=$(timeout 150 bash rs.sh estado.cs 120 | grep -o 'play=[A-Za-z]* compilando=[A-Za-z]*'); echo "$x"
  E=$(tail -n +$L0 "$LOG" | grep -a "error CS" | sort -u | head); echo "erros: $E"
  if [ -n "$E" ]; then cp -p $I/antes/CicloDiaNoite_antes_rodada2.cs $CI; r estado.cs 120; echo DESFEITO; rm -f .trava_unity/dono.txt; rmdir .trava_unity; exit 1; fi
fi
date +%H:%M:%S; r sem_gravar.cs; r play_on.cs
for i in $(seq 1 25); do x=$(timeout 80 bash rs.sh so_play.cs 50 | grep -o 'play=[A-Za-z]*'); [ "$x" = "play=True" ] && break; sleep 5; done; echo "$x"
[ "$x" = "play=True" ] || { echo "NAO ENTROU NO PLAY"; fim; exit 1; }
r fundo_on.cs; r continuar_sem_gravar.cs; r fundo_on.cs; sleep 22; r inicio_rs.cs; r t29m_prep.cs; bash pg.sh claro
bash pg.sh "hora 3.33"
for lugar in "rua -80;0.2;186;90;0.12" "bikes -91;0.2;258;0;0.12" "vila -31.4;0.2;57.4;90;0.12" "centro 240;1.8;440;90;0.12" "praca -9;0.2;262;0;0.12"; do
  nm=${lugar%% *}; ps=${lugar#* }
  bash pg.sh "pos $ps"; sleep 9; bash pg.sh "hora 3.33"; sleep 3
  a i08_play "${nm}_depois"; sleep 2
done
bash pg.sh "pos -80;0.2;186;90;0.12"; sleep 6; a i08_play "quem 1050,620"; a i08_play "quem 450,620"
date +%H:%M:%S; fim; date +%H:%M:%S
