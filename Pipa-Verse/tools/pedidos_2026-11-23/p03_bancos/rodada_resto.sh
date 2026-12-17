#!/bin/bash
# 23/11/2026 (P03): prova dos 174 objetos de rua (um por um, por nome), Play por setores, sem gravar.
# Quem chama já pegou a trava, conferiu tools/.PARAR_MEMORIA e copiou o save. Uso: rodada_174.sh
R="D:/Pipa Verse/Pipa-Verse"; T="$R/tools"; RS="$T/ue/rs"; EV="$R/production/qa/evidence/pedidos_2026-11-23/p03_bancos/todos"
cd "$T"
rs() { timeout $(( ${2:-60} + 40 )) bash rs.sh "$1" "${2:-60}" 2>&1 | grep -o '"result":"[^"]*"\|"error":"[^"]*"\|error CS[^"]*' | head -3; }
echo "== $(date +%T) rodada do resto (Unity fechado pela vigia às 14:38 na 1ª)"
rs sem_gravar.cs 30
rs play_on.cs 30; sleep 25
for i in $(seq 1 20); do r=$(rs so_play.cs 20); echo "$r" | grep -q "play=True" && break; sleep 5; done; echo "play: $r"
rs fundo_on.cs 30; sleep 3
for i in $(seq 1 30); do r=$(rs db_entrar_cidade.cs 40); echo "$r" | grep -q "jogo=True" && break; sleep 8; done; echo "cidade: $r"
sleep 15; rs continuar_sem_gravar.cs 40; sleep 25; rs fundo_on.cs 30; rs db_modo_livre.cs 40; sleep 8; rs db_modo_livre.cs 40; sleep 10
L=$(cat "$T/pedidos_2026-11-23/p03_bancos/lista_resto.txt")
python -c "import sys;s=open(sys.argv[1],encoding='utf-8').read().replace('@LISTA@',open(sys.argv[2],encoding='utf-8').read().strip());open(sys.argv[3],'w',encoding='utf-8').write(s)" "$RS/p03_todos.cs" "$T/pedidos_2026-11-23/p03_bancos/lista_resto.txt" "$RS/p03tmp_todos.cs"
rs sem_cartao.cs 20; rs p03tmp_todos.cs 60
for i in $(seq 1 240); do [ -f "$EV/pronto.txt" ] && break; [ -f "$T/.PARAR_MEMORIA" ] && echo "PARAR_MEMORIA apareceu" && break; sleep 10; done
cat "$EV/todos.txt"
# os 3 bancos das fotos do Eduardo, de perto e como o jogador vê (depois do conserto)
sed -e "s#@PASTA@#fotos_eduardo_depois#g" -e "s#@MODO@#ronda#g" -e "s#@ALVO@#Banco_027|Banco_025|Banco_passeio_012#g" "$RS/p03_sonda.cs" > "$RS/p03tmp_sonda.cs"; rs p03tmp_sonda.cs 60
E2="$R/production/qa/evidence/pedidos_2026-11-23/p03_bancos/fotos_eduardo_depois"
for i in $(seq 1 60); do [ -f "$E2/pronto.txt" ] && break; sleep 10; done; cat "$E2/sonda.txt" | head -40
rs parar_play.cs 40; sleep 8; rs so_play.cs 20; rs com_gravar.cs 30
# batida no limite (610 N·s) nos 3 bancos das fotos do Eduardo, depois do conserto: o lugar tem de ficar livre (sem banco invisível)
for B in Banco_027 Banco_025 Banco_passeio_012; do
  sed -e "s#@PASTA@#depois_bater_$B#g" -e "s#@MODO@#bater#g" -e "s#@ALVO@#$B@610#g" "$RS/p03_sonda.cs" > "$RS/p03tmp_sonda.cs"; rs p03tmp_sonda.cs 60
  E4="$R/production/qa/evidence/pedidos_2026-11-23/p03_bancos/depois_bater_$B"
  for i in $(seq 1 40); do [ -f "$E4/pronto.txt" ] && break; sleep 10; done; sed -n '/BATIDA/,$p' "$E4/sonda.txt"
done
# fotos por tipo (jogador ao lado, sem diálogo nem cartão), inclusive os 3 bancos das fotos do Eduardo
python -c "import sys;s=open(sys.argv[1],encoding='utf-8').read().replace('@LISTA@',open(sys.argv[2],encoding='utf-8').read().strip());open(sys.argv[3],'w',encoding='utf-8').write(s)" "$RS/p03_fotos_tipos.cs" "$T/pedidos_2026-11-23/p03_bancos/lista_tipos.txt" "$RS/p03tmp_tipos.cs"
rs sem_cartao.cs 20; rs p03tmp_tipos.cs 60; E5="$R/production/qa/evidence/pedidos_2026-11-23/p03_bancos/tipos"
for i in $(seq 1 60); do [ -f "$E5/pronto.txt" ] && break; sleep 10; done; cat "$E5/tipos.txt"
# prédios da O12 (o tipo K e o encolhido pelo O12L), de perto e como o jogador vê
rs p03_fotos_objetos.cs 60; E3="$R/production/qa/evidence/pedidos_2026-11-23/p03_bancos/o12_objetos"
for i in $(seq 1 30); do [ -f "$E3/pronto.txt" ] && break; sleep 10; done; cat "$E3/fotos.txt"
cd "$R" && git checkout -- PipaVerse-Unity63/ProjectSettings/QualitySettings.asset && echo "QualitySettings devolvido"
echo "== fim $(date +%T)"
