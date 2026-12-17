#!/bin/bash
# Lote do coordenador: roda os aplicar.sh prontos, um por vez, cuidando da trava.
cd "D:/Pipa Verse/Pipa-Verse/tools"; A=agentes_12-11; L=$A/lote.log
pegar(){ until mkdir .trava_unity 2>/dev/null; do sleep 1; done; echo "COORDENADOR f7 LOTE $1 $(date +%T)" > .trava_unity/dono.txt; }
soltar(){ rm -f .trava_unity/dono.txt; rmdir .trava_unity 2>/dev/null; }
run(){ # $1=tópico $2=modo(solta|segura|t20) $3=comando
  echo "=== $1 $(date +%T)" >> $L
  r=$(bash rs.sh so_play.cs 50); [[ "$r" == *"play=False"* ]] || { echo "PLAY ATIVO - parei" >> $L; exit 1; }
  case $2 in
    solta) soltar; eval "$3" >> $L 2>&1; echo "rc=$?" >> $L; pegar $1 ;;   # script pega/solta a trava sozinho
    t20)   echo "t20 (lote coordenador)" > .trava_unity/dono.txt; eval "$3" >> $L 2>&1; echo "rc=$?" >> $L; [ -d .trava_unity ] || pegar $1 ;;
    *)     eval "$3" >> $L 2>&1; echo "rc=$?" >> $L; [ -d .trava_unity ] || pegar $1 ;;
  esac
  grep -c "error CS" "$LOCALAPPDATA/Unity/Editor/Editor.log" | sed "s/^/errorCS_total_log=/" >> $L
}
pegar inicio
comp(){ for i in $(seq 1 40); do e=$(bash rs.sh estado.cs 120 | grep -o 'compilando=[A-Za-z]*'); [ "$e" = "compilando=False" ] && break; sleep 5; done; echo "compilou $e" >> $L; }
run t29 segura "bash $A/t29_planar_rabiola/aplicar.sh"
run t13 segura "bash $A/t13_pipa_mouse/aplicar.sh"
run t11 segura "bash $A/t11_pipas_tremendo/aplicar.sh"
run t03 segura "python $A/t03_re_bike/aplicar.py && comp"
run t08 segura "python $A/t08_npcs_voando/patch_pes.py && comp"
run t36 segura "bash $A/t36_resolucao/aplicar.sh"
run t04 segura "bash $A/t04_nado/aplicar.sh"
run t15 segura "bash $A/t15_npcs_noite/aplicar.sh"
run t12 segura "bash $A/t12_interior_predio/aplicar.sh"
run t06 segura "bash $A/t06_janelas_noite/aplicar.sh"
run t23 segura "bash $A/t23_texturas/aplicar.sh"
run t21 segura "bash $A/t21_asfalto/aplicar.sh"
run t20 t20 "bash $A/t20_sombra_chao/aplicar.sh"
run t10 solta "bash $A/t10_campo_grama/aplicar.sh"
echo "=== FIM LOTE $(date +%T)" >> $L
