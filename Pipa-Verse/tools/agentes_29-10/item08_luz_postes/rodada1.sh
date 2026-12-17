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
echo "ITEM 8 luz dos postes (agente 29/10) rodada 1" > .trava_unity/dono.txt; date +%H:%M:%S
x=$(timeout 80 bash rs.sh so_play.cs 50 | grep -o 'play=[A-Za-z]* compilando=[A-Za-z]*'); echo "$x"
[ "$x" = "play=False compilando=False" ] || { rm -f .trava_unity/dono.txt; rmdir .trava_unity; echo ABORTA; exit 1; }
cp -p "$SV/jogador.json" "$SV/jogador.json.bak" $B/
# shader: aplica só a linha nova sobre o arquivo ATUAL do Assets
if ! grep -q "_CLUSTER_LIGHT_LOOP" $SH; then
  L0=$(wc -l < "$LOG")
  python - "$SH" <<'E'
import sys; p=sys.argv[1]; b=open(p,'rb').read().decode('utf-8')
old='            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS\r\n            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS\r\n'
assert b.count(old)==1, "trecho não achado"
new='            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS\r\n            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP   // 29/10/2026 (item 8): Forward+ — sem isto as luzes dos postes não chegam nas paredes/calçadas Triplanar\r\n            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS\r\n'
open(p,'wb').write(b.replace(old,new).encode('utf-8')); print("shader aplicado")
E
  r i08_refresh.cs 200
  for i in $(seq 1 30); do x=$(timeout 150 bash rs.sh estado.cs 120 | grep -o 'play=[A-Za-z]* compilando=[A-Za-z]*'); echo "$x" | grep -q 'compilando=False' && break; sleep 6; done
  E=$(tail -n +$L0 "$LOG" | grep -a -i "Shader error\|error CS" | sort -u | head); echo "erros: $E"
  if [ -n "$E" ]; then cp $I/antes/Triplanar.shader $SH; r i08_refresh.cs 200; echo DESFEITO; rm -f .trava_unity/dono.txt; rmdir .trava_unity; exit 1; fi
fi
date +%H:%M:%S; r sem_gravar.cs; r play_on.cs
for i in $(seq 1 25); do x=$(timeout 80 bash rs.sh so_play.cs 50 | grep -o 'play=[A-Za-z]*'); [ "$x" = "play=True" ] && break; sleep 5; done; echo "$x"
[ "$x" = "play=True" ] || { echo "NAO ENTROU NO PLAY"; fim; exit 1; }
r fundo_on.cs; r continuar_sem_gravar.cs; r fundo_on.cs; sleep 22; r inicio_rs.cs; r t29m_prep.cs; bash pg.sh claro
bash pg.sh "hora 3.33"
for lugar in "rua -80;0.2;186;90;0.12" "bikes -91;0.2;258;0;0.12" "vila -31.4;0.2;57.4;90;0.12"; do
  nm=${lugar%% *}; ps=${lugar#* }
  bash pg.sh "pos $ps"; sleep 9; bash pg.sh "hora 3.33"; sleep 2
  a i08_play "${nm}_atual"; sleep 2
  for v in "F2_A1.4_P0.0|2;1.4;0" "F2.5_A1.6_P0.15|2.5;1.6;0.15" "F3_A1.5_P0.25|3;1.5;0.25"; do
    a i08_play "tune ${v#*|}"; sleep 2; a i08_play "${nm}_${v%|*}"; sleep 2; a i08_play volta; sleep 3
  done
done
date +%H:%M:%S; fim; date +%H:%M:%S
