#!/bin/bash
# t20: uso bash fotos.sh antes|depois -> mesmas vistas e mesma hora (10h) na Alameda do Parque
cd "D:/Pipa Verse/Pipa-Verse/tools"; F=agentes_12-11/t20_sombra_chao/fotos; tag=$1
vistas=( "766;286;748;330;7;A_alameda_trilha1" "722;306;742;333;7;B_alameda_bosque" "760;300;752;318;4;C_perto_curva" "703;300;712;338;7;D_trilha_bosque_grama" )
# aquece: leva o jogador à Alameda e espera o streaming do Parque
sed "s#@ARG@#766;286;748;330;7;${tag}_aquece;10#" ue/rs/t20s_foto_tpl.cs > ue/rs/t20s_foto_tmp.cs; timeout 100 bash rs.sh t20s_foto_tmp.cs 80 >/dev/null 2>&1; sleep 25; rm -f $F/${tag}_aquece.png
for v in "${vistas[@]}"; do
  IFS=';' read -r px pz tx tz d n <<< "$v"; nome="${tag}_$n"; rm -f $F/$nome.png
  sed "s#@ARG@#$px;$pz;$tx;$tz;$d;$nome;10#" ue/rs/t20s_foto_tpl.cs > ue/rs/t20s_foto_tmp.cs
  timeout 100 bash rs.sh t20s_foto_tmp.cs 80 2>&1 | grep -o '"result":"[^"]*"\|"error":"[^"]*"' | head -2
  for i in $(seq 1 20); do [ -f $F/$nome.png ] && break; sleep 1; done; ls -la $F/$nome.png 2>&1 | tail -1; sleep 1
done
