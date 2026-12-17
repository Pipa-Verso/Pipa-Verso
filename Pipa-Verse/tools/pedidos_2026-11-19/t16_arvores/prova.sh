#!/bin/bash
# T16 (19/11/2026): um Play por setores (save de teste, sem gravar), fotos e medidas das árvores de longe nas mesmas vistas.
# FASE=antes (LOD longe antigo, quebrado) ou FASE=depois (LOD médio novo). Em cada vista: "antigo" = desenho de antes do o12h
# (árvore cheia até 160 m: a referência de qualidade) e "leve" = o jogo de hoje. Pré-requisito: trava do Unity com o T16.
cd "D:/Pipa Verse/Pipa-Verse/tools"; D=pedidos_2026-11-19/t16_arvores; F=${FASE:-antes}; L=$D/prova_$F.log
EV="D:/Pipa Verse/Pipa-Verse/production/qa/evidence/pedidos_2026-11-19/t16_arvores/play"
S="C:/Users/Usuário/AppData/LocalLow/Pipa Verse/Pipa Verse/save"
mkdir -p $D/save; cp "$S/jogador.json" $D/save/; rm -f "$EV/andamento.txt"; cp "$S/jogador.json.bak" $D/save/ 2>/dev/null
echo "$(date +%T) save antes: $(md5sum "$S/jogador.json")" >> $L
r(){ bash rs.sh $1 ${2:-60} 2>&1 | grep -o '"result":"[^"]*"' | cut -c1-3000; }
fim(){ echo "$(date +%T) saindo do Play" >> $L; r parar_play.cs 120 >> $L; sleep 15
  cp $D/save/jogador.json "$S/jogador.json"; [ -f $D/save/jogador.json.bak ] && cp $D/save/jogador.json.bak "$S/jogador.json.bak"
  cmp "$S/jogador.json" $D/save/jogador.json && echo "save devolvido (cmp ok): $(md5sum "$S/jogador.json")" >> $L
  r com_gravar.cs >> $L; echo "=== FIM $(date +%T)" >> $L; }
echo "$(date +%T) entrando no Play ($F)" >> $L
r sem_gravar.cs >> $L; r play_on.cs 120 >> $L; sleep 30; r fundo_on.cs >> $L; r continuar_sem_gravar.cs >> $L; r fundo_on.cs >> $L
for k in $(seq 1 90); do x=$(r db_entrar_cidade.cs 50); echo "$(date +%T) $x" >> $L; [[ "$x" == *"jogo=True"* ]] && break; sleep 20; done
[[ "$x" == *"jogo=True"* ]] || { echo "CIDADE NÃO CARREGOU" >> $L; fim; exit 1; }
sleep 90; r db_modo_livre.cs >> $L; r fechar_dialogo.cs >> $L
# vistas: nome,px,pz,tx,tz,altura do alvo — perimetral oeste (floresta começa em x=-222) olhando ao longo dela, e a fileira sul
# vistas como a do Eduardo (avenida com a fileira de árvores): câmera na avenida, mirando o mesmo grupo de árvores a 30/80/150/250 m
T="S_30m,570,-137,600,-178,5|S_80m,520,-137,600,-178,5|S_150m,450,-137,600,-178,5|S_250m,350,-137,600,-178,6"
T="$T|E_30m,1000,390,1030,420,5|E_80m,1000,340,1030,420,5|E_150m,1000,270,1030,420,6|E_250m,1000,170,1030,420,8|M_moitas_perto,-262,200,-276,212,0.6"
sed "s#@ARG@#$F;antigo,leve;$T#g" $D/t16_medir.cs > ue/rs/t16_m.cs
echo "$(date +%T) $(r t16_m.cs 60)" >> $L
N=$(echo "$T" | tr '|' '\n' | wc -l)
for k in $(seq 1 120); do sleep 15
  x=$(timeout 80 bash rs.sh so_play.cs 50 | grep -o 'play=[A-Za-z]*'); [[ "$x" == "play=True" ]] || { echo "$(date +%T) PLAY CAIU ($x)" >> $L; break; }
  grep -q "^fim" "$EV/andamento.txt" 2>/dev/null && { echo "$(date +%T) medidas ok" >> $L; break; }
done
cat "$EV/andamento.txt" >> $L
fim
