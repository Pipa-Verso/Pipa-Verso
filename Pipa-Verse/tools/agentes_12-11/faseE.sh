#!/bin/bash
# Rodada 4 (Fase E) — um Play, cidade carregada uma vez; roda o rodada3/prova.sh de cada tópico.
cd "D:/Pipa Verse/Pipa-Verse/tools"; D=agentes_12-11/faseE; mkdir -p $D; L=$D/faseE.log
S="C:/Users/Usuário/AppData/LocalLow/Pipa Verse/Pipa Verse/save"
cp "$S/jogador.json" $D/; cp "$S/jogador.json.bak" $D/ 2>/dev/null
md5sum $D/jogador.json >> $L
r(){ bash rs.sh $1 ${2:-60} 2>&1 | grep -o '"result":"[^"]*"' | cut -c1-300; }
fim(){ echo "$(date +%T) saindo do Play" >> $L; r parar_play.cs 120 >> $L; sleep 15
  cp $D/jogador.json "$S/jogador.json"; [ -f $D/jogador.json.bak ] && cp $D/jogador.json.bak "$S/jogador.json.bak"
  md5sum "$S/jogador.json" >> $L; r com_gravar.cs >> $L; echo "=== FIM FASE E $(date +%T)" >> $L; }
echo "$(date +%T) entrando no Play" >> $L
r sem_gravar.cs >> $L; r play_on.cs 120 >> $L; sleep 30; r fundo_on.cs >> $L; r continuar_sem_gravar.cs >> $L; r fundo_on.cs >> $L
for k in $(seq 1 90); do x=$(r db_entrar_cidade.cs 50); echo "$(date +%T) $x" >> $L; [[ "$x" == *"jogo=True"* ]] && break; sleep 20; done
[[ "$x" == *"jogo=True"* ]] || { echo "CIDADE NÃO CARREGOU" >> $L; fim; exit 1; }
sleep 120; r db_modo_livre.cs >> $L; r fechar_dialogo.cs >> $L
p(){ # pasta rodada [arg]
  for k in $(seq 1 30); do x=$(timeout 80 bash rs.sh so_play.cs 50 | grep -o 'play=[A-Za-z]*'); [ -n "$x" ] && break; sleep 20; done
  [[ "$x" == "play=True" ]] || { echo "$(date +%T) PLAY CAIU antes de $1 ($x)" >> $L; fim; exit 1; }
  m=$(powershell -NoProfile -Command '[math]::Round((Get-CimInstance Win32_OperatingSystem).FreePhysicalMemory/1MB,1)')
  echo "=== $(date +%T) $1 $2 $3 (livre $m GB)" >> $L
  awk "BEGIN{exit !(${m/,/.} < 2.0)}" && { echo "MEMÓRIA BAIXA ($m GB): parei antes de $1" >> $L; fim; exit 1; }
  timeout 1500 bash agentes_12-11/$1/$2/prova.sh $3 > $D/$1_$2.txt 2>&1
  grep -v '^Comando\|run_script' $D/$1_$2.txt | tail -6 | cut -c1-400 >> $L
}
p t25_predios rodada4
p t25_predios rodada2 depois
p t14_sombra_V rodada4
p t18_casas_distancia rodada4
p t27_noite rodada4
p t32_sol_lua rodada4
p t23_texturas rodada3
p t13_pipa_mouse rodada4
p t02_manobras_bike1 rodada4
p t03_re_bike rodada4
p t19_bike_parede rodada3
p t17_andar rodada3
p t15_npcs_noite rodada3
fim
