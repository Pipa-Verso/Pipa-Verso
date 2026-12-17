#!/bin/bash
# uso: bash play_medir.sh antes|depois   (precisa da trava já pega)
cd "D:/Pipa Verse/Pipa-Verse/tools"
N=$1; D=agentes_29-10/item06_linha_fina
SV="C:/Users/Usuário/AppData/LocalLow/Pipa Verse/Pipa Verse/save"; B=$D/save_$N; mkdir -p $B
cp "$SV/jogador.json" $B/; cp "$SV/jogador.json.bak" $B/ 2>/dev/null
r=$(bash rs.sh so_play.cs 50); [[ "$r" == *"play=False"* && "$r" == *"compilando=False"* ]] || { echo "nao esta livre"; exit 1; }
for s in sem_gravar.cs play_on.cs; do bash rs.sh $s 120 | grep -o '"result":"[^"]*"\|"error":"[^"]*"'; done
for i in $(seq 1 40); do bash rs.sh so_play.cs 30 | grep -q "play=True compilando=False" && break; sleep 5; done
sleep 8
for s in fundo_on.cs continuar_sem_gravar.cs fundo_on.cs; do bash rs.sh $s 60 | grep -o '"result":"[^"]*"\|"error":"[^"]*"'; sleep 3; done
sleep 6
sed "s#@ARG@#$N#g" ue/rs/item06_linha_medir.cs > ue/rs/item06_medir_$N.cs
rm -f $D/${N}_pronto.txt
bash rs.sh item06_medir_$N.cs 60 | grep -o '"result":"[^"]*"\|"error":"[^"]*"'
for i in $(seq 1 40); do [ -f $D/${N}_pronto.txt ] && break; sleep 3; done
cat $D/$N.txt
bash rs.sh parar_play.cs 60 | grep -o '"result":"[^"]*"'
for i in $(seq 1 30); do bash rs.sh so_play.cs 30 | grep -q "play=False" && break; sleep 3; done
cp $B/jogador.json "$SV/jogador.json"; [ -f $B/jogador.json.bak ] && cp $B/jogador.json.bak "$SV/jogador.json.bak"
cmp $B/jogador.json "$SV/jogador.json" && echo "save devolvido OK"
bash rs.sh com_gravar.cs 60 | grep -o '"result":"[^"]*"'
