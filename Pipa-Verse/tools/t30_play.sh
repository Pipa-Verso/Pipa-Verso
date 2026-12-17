#!/bin/bash
# T30 29/10: sessão de Play (prints + corrida contra paredes). Uso: bash t30_play.sh
cd "D:/Pipa Verse/Pipa-Verse/tools"
R(){ python -c "import sys;open('ue/rs/t30_p_tmp.cs','w',encoding='utf-8').write(open('ue/rs/'+sys.argv[1],encoding='utf-8').read().replace('@ARG@',sys.argv[2]))" "$1" "$2"; timeout 60 bash rs.sh t30_p_tmp.cs 40 2>&1 | grep -o '"result":"[^"]*"\|"error":"[^"]*"' | head -1; }
VISTA(){ R t30_tel.cs "$2"; sleep 4; R t30_foto_play.cs "set $3"; sleep 2; R t30_foto_play.cs "foto $1"; sleep 2; }
SV="$(cygpath -m "$USERPROFILE")/AppData/LocalLow/Pipa Verse/Pipa Verse/save"; B=agentes_29-10/predios/save_bk; mkdir -p $B; cp "$SV/jogador.json" "$SV/jogador.json.bak" $B/; ls $B
for s in sem_gravar.cs play_on.cs; do bash rs.sh $s 120 | grep -o '"result":"[^"]*"\|"error":"[^"]*"'; done
until bash rs.sh so_play.cs 30 | grep -q "play=True compilando=False"; do sleep 5; done; sleep 8
for s in fundo_on.cs continuar_sem_gravar.cs fundo_on.cs; do bash rs.sh $s 60 | grep -o '"result":"[^"]*"\|"error":"[^"]*"'; sleep 4; done
sleep 6
# ---- CENTRO
VISTA c01_190_B263      "478;240"  "470;22;228;494;5;256"
VISTA c02_B154          "490;292"  "480;20;285;503;4;300"
VISTA c03_93_B116       "405;395"  "380;28;405;410;6;378"
VISTA c04_131           "340;245"  "330;22;240;349;6;258"
VISTA c05_203_Q4        "405;235"  "395;24;228;420;4;254"
VISTA c06_95_117        "238;215"  "225;35;210;246;12;238"
VISTA c07_83_Q6         "255;270"  "262;30;262;238;10;292"
VISTA c08_libertad_248  "318;398"  "322;24;405;314;5;381"
VISTA c09_70            "520;450"  "535;35;440;500;18;465"
VISTA c10_111           "470;215"  "480;35;205;457;18;232"
VISTA c11_centro_geral_S "370;215" "370;60;180;370;0;380"
VISTA c12_centro_geral_L "530;380" "560;60;380;370;0;380"
VISTA c13_centro_rua    "300;330"  "300;1.7;330;360;8;335"
VISTA c14_centro_rua2   "420;300"  "420;1.7;300;420;8;360"
# ---- LAJE NOVA
VISTA l01_laje_S        "-10;262"  "-10;40;230;-10;8;330"
VISTA l02_laje_O        "-120;300" "-150;40;330;-10;8;330"
VISTA l03_laje_L        "120;300"  "150;40;330;0;8;330"
VISTA l04_laje_N        "-10;400"  "-10;40;450;-10;8;330"
VISTA l05_laje_favela1  "60;300"   "60;20;295;30;8;330"
VISTA l06_laje_favela2  "-70;270"  "-80;20;280;-50;5;300"
VISTA l07_laje_rua      "0;260"    "0;1.7;260;40;5;258"
VISTA l08_laje_rua2     "-60;262"  "-60;1.7;262;-100;5;258"
# ---- T07 (quadra vazia) no ângulo do print 40
VISTA t07_print40_igual   "577;118"  "578;3;126;584;2;30"
VISTA t07_print40_alto    "577;118"  "574;9;132;586;1;40"
VISTA t07_praca_oeste_alto "560;40"  "540;55;40;600;0;40"
VISTA t07_vila_alto       "0;-60"    "-60;55;-120;10;0;-40"
VISTA t07_laje_n_alto     "-10;420"  "-80;55;470;0;5;380"
# ---- CORRIDA CONTRA PAREDES (câmera atrás do jogador)
C(){ R t30_foto_play.cs "set $3"; R t30_correr.cs "$1;$2"; sleep 2.8; R t30_foto_play.cs "foto r_$1_batendo"; sleep 3.5; }
C parede_vila_casa1  "-182.1;0.3;-57.5;0;1"   "-182.1;2.6;-61;-182.1;1.2;-54"
C portao_vila_casa1  "-175.5;0.3;-51.35;-1;0" "-171.5;2.6;-51.35;-179;1.2;-51.35"
C favela_LN001       "101.8;0.4;259.5;0;-1"   "101.8;2.6;263;101.8;1.4;255.6"
C centro_190         "503.5;0.3;252;-1;0"     "507;2.6;252;499;1.5;252"
C t07_praca_casa1_frente "573.5;0.3;80;1;0" "570;2.6;80;580;1.2;80"
C loja_bikes_vila    "-56.4;0.4;59;0;-1"      "-56.4;2.6;62.5;-56.4;1.2;55.3"
R t30_foto_play.cs "fim"
bash rs.sh parar_play.cs 60 | grep -o '"result":"[^"]*"'
until bash rs.sh so_play.cs 30 | grep -q "play=False"; do sleep 3; done
cp $B/jogador.json "$SV/jogador.json"; cp $B/jogador.json.bak "$SV/jogador.json.bak"; cmp $B/jogador.json "$SV/jogador.json" && cmp $B/jogador.json.bak "$SV/jogador.json.bak" && echo SAVE_OK
bash rs.sh com_gravar.cs 60 | grep -o '"result":"[^"]*"'
