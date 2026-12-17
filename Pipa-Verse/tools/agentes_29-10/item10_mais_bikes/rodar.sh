#!/bin/bash
# ITEM 10 — tudo numa rodada (com a trava já pega): fotos ANTES, aplicar (1 script que coloca, confere e salva), fotos DEPOIS, Play: montar/descer cada uma.
cd "D:/Pipa Verse/Pipa-Verse/tools"
D=agentes_29-10/item10_mais_bikes; CENA=../PipaVerse-Unity63/Assets/PipaVerse/Cenas/ReeloCity.unity
livre(){ r=$(bash rs.sh so_play.cs 50); [[ "$r" == *"play=False"* && "$r" == *"compilando=False"* ]]; }
res(){ python -c "import sys,json
t=sys.stdin.read().split('\n')
for l in t:
  if l.startswith('run_script'):
    d=json.loads(l.split('\t')[2]); print(d.get('result') or d)"; }
foto(){ sed "s#@ARG@#$1#g" ue/rs/i10_foto.cs > ue/rs/i10_foto_tmp.cs; bash rs.sh i10_foto_tmp.cs 60 | res; }
livre || { echo "NAO LIVRE"; exit 1; }
foto "laje|ANTES_perto|4;1.7;7.5|0;0.4;2.2|65"
foto "laje|ANTES_esquerda|-1;1.7;7.5|-4;0.4;2.2|65"
livre || { echo "NAO LIVRE"; exit 1; }
sed "s#@ARG@#aplicar|laje|6.0,8.0,-2.2,-4.15|2.2|1;0#g" $D/i10_bikes.cs > ue/rs/i10_bikes_tmp.cs
bash rs.sh i10_bikes_tmp.cs 200 | res
echo "blocos !u!115 na cena: $(grep -c -- '--- !u!115' $CENA)"
foto "laje|DEPOIS_esquina|10;2.2;11|1;0.8;2|60"
foto "laje|DEPOIS_perto|4;1.7;7.5|0;0.4;2.2|65"
foto "laje|DEPOIS_esquerda|-1;1.7;7.5|-4;0.4;2.2|65"
foto "laje|DEPOIS_cima|2;7;6|2;0;1.5|60"
foto "laje|DEPOIS_rodas_baixo|8.6;0.25;3.4|6;0.3;2.2|55"
# ---- Play: montar/descer cada uma (protocolo do save)
SV="C:/Users/Usuário/AppData/LocalLow/Pipa Verse/Pipa Verse/save"; B=$D/save; mkdir -p $B
cp "$SV/jogador.json" $B/; cp "$SV/jogador.json.bak" $B/ 2>/dev/null
livre || { echo "NAO LIVRE p/ Play"; exit 1; }
for s in sem_gravar.cs play_on.cs; do bash rs.sh $s 120 | res; done
for i in $(seq 1 40); do bash rs.sh so_play.cs 30 | grep -q "play=True compilando=False" && break; sleep 5; done
sleep 8
for s in fundo_on.cs continuar_sem_gravar.cs fundo_on.cs; do bash rs.sh $s 60 | res; sleep 3; done
sleep 6
rm -f $D/play_pronto.txt
bash rs.sh i10_teste_montar.cs 60 | res
for i in $(seq 1 60); do [ -f $D/play_pronto.txt ] && break; sleep 3; done
cat $D/play_teste.txt
bash rs.sh parar_play.cs 60 | res
for i in $(seq 1 30); do bash rs.sh so_play.cs 30 | grep -q "play=False" && break; sleep 3; done
cp $B/jogador.json "$SV/jogador.json"; [ -f $B/jogador.json.bak ] && cp $B/jogador.json.bak "$SV/jogador.json.bak"
cmp $B/jogador.json "$SV/jogador.json" && echo "save devolvido OK"
[ -f $B/jogador.json.bak ] && cmp $B/jogador.json.bak "$SV/jogador.json.bak" && echo "bak devolvido OK"
bash rs.sh com_gravar.cs 60 | res
