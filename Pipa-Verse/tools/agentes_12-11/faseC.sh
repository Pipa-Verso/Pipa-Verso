#!/bin/bash
# Rodada 2 (Fase C) — um Play, cidade carregada uma vez; roda o rodada2/prova.sh de cada tópico.
cd "D:/Pipa Verse/Pipa-Verse/tools"; D=agentes_12-11/faseC; mkdir -p $D; L=$D/faseC.log
S="C:/Users/Usuário/AppData/LocalLow/Pipa Verse/Pipa Verse/save"
cp "$S/jogador.json" $D/; cp "$S/jogador.json.bak" $D/ 2>/dev/null
md5sum $D/jogador.json >> $L
r(){ bash rs.sh $1 ${2:-60} 2>&1 | grep -o '"result":"[^"]*"' | cut -c1-300; }
echo "$(date +%T) entrando no Play" >> $L
r sem_gravar.cs >> $L; r play_on.cs 120 >> $L; sleep 30; r fundo_on.cs >> $L; r continuar_sem_gravar.cs >> $L; r fundo_on.cs >> $L
for k in $(seq 1 90); do x=$(r db_entrar_cidade.cs 50); echo "$(date +%T) $x" >> $L; [[ "$x" == *"jogo=True"* ]] && break; sleep 20; done
[[ "$x" == *"jogo=True"* ]] || { echo "CIDADE NÃO CARREGOU" >> $L; exit 1; }
sleep 120; r db_modo_livre.cs >> $L; r fechar_dialogo.cs >> $L
p(){ # pasta [arg]
  for k in $(seq 1 30); do x=$(timeout 80 bash rs.sh so_play.cs 50 | grep -o 'play=[A-Za-z]*'); [ -n "$x" ] && break; sleep 20; done
  [[ "$x" == "play=True" ]] || { echo "$(date +%T) PLAY CAIU antes de $1 ($x)" >> $L; exit 1; }
  echo "=== $(date +%T) $1 $2 (livre $(powershell -NoProfile -Command '[math]::Round((Get-CimInstance Win32_OperatingSystem).FreePhysicalMemory/1MB,1)') GB)" >> $L
  timeout 1500 bash agentes_12-11/$1/rodada2/prova.sh $2 > $D/$1.txt 2>&1
  grep -v '^Comando\|run_script' $D/$1.txt | tail -6 | cut -c1-400 >> $L
}
p t25_predios antes
p t14_sombra_V
p t01_rampa
p t05_muro
p t20_sombra_chao
p t21_asfalto
p t24_chao_predio
p t34_solo
p t35_cerca
p t06_janelas_noite
p t07_janelas_predios
p t12_interior_predio
p t18_casas_distancia
p t23_texturas
p t27_noite
p t32_sol_lua
p t04_nado
p t11_pipas_tremendo
p t13_pipa_mouse
p t29_planar_rabiola
p t30_texto_area
p t02_manobras_bike1
p t03_re_bike
p t19_bike_parede
p t31_manobras_bike2
p t17_andar
p t26_elevador
p t15_npcs_noite
echo "=== FIM FASE C $(date +%T)" >> $L
