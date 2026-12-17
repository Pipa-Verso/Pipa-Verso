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
until x=$(bash rs.sh so_play.cs 50); [[ "$x" == *"play=False compilando=False"* ]]; do sleep 15; done
comp(){ for i in $(seq 1 40); do e=$(bash rs.sh estado.cs 120 | grep -o 'compilando=[A-Za-z]*'); [ "$e" = "compilando=False" ] && break; sleep 5; done; echo "compilou $e" >> $L; }
run t12 segura "bash $A/t12_interior_predio/aplicar.sh"
run t06 segura "bash $A/t06_janelas_noite/aplicar.sh"
run t23 segura "bash $A/t23_texturas/aplicar.sh"
run t21 segura "bash $A/t21_asfalto/aplicar.sh"
run t20 t20 "bash $A/t20_sombra_chao/aplicar.sh"
run t10 solta "bash $A/t10_campo_grama/aplicar.sh"
until x=$(bash rs.sh so_play.cs 50); [[ "$x" == *"play=False compilando=False"* ]]; do sleep 15; done
r(){ echo "=== $1 $(date +%T)" >> $L; x=$(bash rs.sh so_play.cs 50); [[ "$x" == *"play=False"* ]] || { echo "PLAY - parei" >> $L; exit 1; }
     shift; bash rs.sh "$@" 2>&1 | grep -o '"result":"[^"]*"\|error[^"]*' | head -20 >> $L; }
r t05 t05_muro_apl.cs 300
r t01 t01_cena.cs 360
r t24 t24_cena.cs 400
r t34 t34_cena.cs 400
r t35a t35_restaura_apl2.cs 160
r t35b t35_frente_sim.cs 160
r t35c t35_recorte_sim.cs 160
echo "=== FIM LOTE5 $(date +%T)" >> $L
