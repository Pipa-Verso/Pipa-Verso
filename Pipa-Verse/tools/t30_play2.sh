#!/bin/bash
cd "D:/Pipa Verse/Pipa-Verse/tools"
R(){ python -c "import sys;open('ue/rs/t30_p_tmp.cs','w',encoding='utf-8').write(open('ue/rs/'+sys.argv[1],encoding='utf-8').read().replace('@ARG@',sys.argv[2]))" "$1" "$2"; timeout 60 bash rs.sh t30_p_tmp.cs 40 2>&1 | grep -o '"result":"[^"]*"\|"error":"[^"]*"' | head -1; }
SV="$(cygpath -m "$USERPROFILE")/AppData/LocalLow/Pipa Verse/Pipa Verse/save"; B=agentes_29-10/predios/save_bk2; mkdir -p $B; cp "$SV/jogador.json" "$SV/jogador.json.bak" $B/
for s in sem_gravar.cs play_on.cs; do bash rs.sh $s 120 | grep -o '"result":"[^"]*"\|"error":"[^"]*"'; done
until bash rs.sh so_play.cs 30 | grep -q "play=True compilando=False"; do sleep 5; done; sleep 8
for s in fundo_on.cs continuar_sem_gravar.cs fundo_on.cs; do bash rs.sh $s 60 | grep -o '"result":"[^"]*"\|"error":"[^"]*"'; sleep 4; done
sleep 5
C(){ R t30_foto_play.cs "set $3"; R t30_correr.cs "$1;$2"; sleep 5; R t30_foto_play.cs "foto r2_$1_batendo"; sleep 3.5; }
C favela_LN001        "101.8;0.4;259.5;0;-1"   "101.8;2.6;263;101.8;1.4;255.6"
C favela_LN007        "-102.6;0.4;255.2;0;-1"  "-102.6;2.6;259;-102.6;1.4;251.5"
C centro_190_oeste    "478.5;0.3;254;1;0"      "475;2.6;254;484;1.5;254"
C parede_vila_casa1   "-182.1;0.3;-57.5;0;1"   "-182.1;2.6;-61;-182.1;1.2;-54"
C t07_praca_casa1_frente "573.5;0.3;80;1;0" "570;2.6;80;580;1.2;80"
R t30_foto_play.cs "fim"
bash rs.sh parar_play.cs 60 | grep -o '"result":"[^"]*"'
until bash rs.sh so_play.cs 30 | grep -q "play=False"; do sleep 3; done
cp $B/jogador.json "$SV/jogador.json"; cp $B/jogador.json.bak "$SV/jogador.json.bak"; cmp $B/jogador.json "$SV/jogador.json" && cmp $B/jogador.json.bak "$SV/jogador.json.bak" && echo SAVE_OK
bash rs.sh com_gravar.cs 60 | grep -o '"result":"[^"]*"'
