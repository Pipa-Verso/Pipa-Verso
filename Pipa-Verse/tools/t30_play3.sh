#!/bin/bash
cd "D:/Pipa Verse/Pipa-Verse/tools"
R(){ python -c "import sys;open('ue/rs/t30_p_tmp.cs','w',encoding='utf-8').write(open('ue/rs/'+sys.argv[1],encoding='utf-8').read().replace('@ARG@',sys.argv[2]))" "$1" "$2"; timeout 60 bash rs.sh t30_p_tmp.cs 40 2>&1 | grep -o '"result":"[^"]*"\|"error":"[^"]*"' | head -1; }
V(){ R t30_tel.cs "$2"; sleep 4; R t30_foto_play2.cs "set $3"; sleep 2; R t30_foto_play2.cs "foto $1"; sleep 2; }
SV="$(cygpath -m "$USERPROFILE")/AppData/LocalLow/Pipa Verse/Pipa Verse/save"; B=agentes_29-10/predios/save_bk3; mkdir -p $B; cp "$SV/jogador.json" "$SV/jogador.json.bak" $B/
for s in sem_gravar.cs play_on.cs; do bash rs.sh $s 120 | grep -o '"result":"[^"]*"\|"error":"[^"]*"'; done
until bash rs.sh so_play.cs 30 | grep -q "play=True compilando=False"; do sleep 5; done; sleep 8
bash rs.sh fundo_on.cs 60 | grep -o '"result":"[^"]*"'; sleep 3
for i in 1 2 3 4 5; do r=$(bash rs.sh inicio_rs.cs 60 | grep -o '"result":"[^"]*"'); echo "$r"; echo "$r" | grep -q "no jogo" && break; sleep 4; done
sleep 3; bash rs.sh t30_sol_volta.cs 60 | grep -o '"result":"[^"]*"'; bash rs.sh fundo_on.cs 60 | grep -o '"result":"[^"]*"'; sleep 4
# NPCs no Centro (NavMesh novo)
R t30_tel.cs "370;330"; sleep 12; R t30_npc.cs ini; sleep 20; R t30_npc.cs fim
R t30_foto_play2.cs "set 370;30;300;385;0;345"; sleep 2; R t30_foto_play2.cs "foto T30_predios/c20_centro_npcs"; sleep 2; R t30_foto_play2.cs fim
# T07: NavMesh dentro das casas, fps e prints no ângulo do print 40
R t07x_nav.cs x
V T07/t07_print40_igual "577;118" "578;3;126;584;2;30"
R t30_foto_play2.cs fim; sleep 1; R t07x_fps.cs print40; sleep 6
V T07/t07_print40_alto "577;118" "574;9;132;586;1;40"
V T07/t07_avenida_sul  "576;-30" "576;3;-40;584;2;60"
V T07/t07_praca_alto   "560;40"  "540;55;40;600;0;40"
V T07/t07_praca_leste  "960;40"  "990;45;40;930;0;40"
V T07/t07_vila_alto    "0;-60"   "-60;55;-120;10;0;-40"
V T07/t07_vila_rua     "-120;-40" "-120;1.8;-40;-80;3;-40"
V T07/t07_laje_n_alto  "-10;420" "-80;55;470;0;5;380"
V T07/t07_laje_rua     "-60;440" "-60;1.8;440;-20;3;440"
V T07/t07_parque_n     "760;470" "760;45;520;760;0;440"
R t30_foto_play2.cs fim; R t30_tel.cs "-60;-30"; sleep 3; R t07x_fps.cs vila; sleep 6
bash rs.sh parar_play.cs 60 | grep -o '"result":"[^"]*"'
until bash rs.sh so_play.cs 30 | grep -q "play=False"; do sleep 3; done
cp $B/jogador.json "$SV/jogador.json"; cp $B/jogador.json.bak "$SV/jogador.json.bak"; cmp $B/jogador.json "$SV/jogador.json" && cmp $B/jogador.json.bak "$SV/jogador.json.bak" && echo SAVE_OK
bash rs.sh com_gravar.cs 60 | grep -o '"result":"[^"]*"'
cat agentes_29-10/t07/*.txt agentes_29-10/predios/npc_centro.txt 2>/dev/null | head -20
