#!/bin/bash
# P08 grama: Play por setores (padrão automático), save do Eduardo guardado e devolvido. Uso:
#   bash play.sh entrar       -> guarda o save, entra no Play e na cidade
#   bash play.sh c "ARG"      -> roda p08_play.cs com @ARG@
#   bash play.sh sair         -> sai do Play, devolve o save e confere (cmp + md5)
cd "D:/Pipa Verse/Pipa-Verse/tools"; D=pedidos_2026-11-23/p08_grama; L=$D/play.log
S="$(cygpath -m "$USERPROFILE")/AppData/LocalLow/Pipa Verse/Pipa Verse/save"
r(){ bash rs.sh $1 ${2:-60} 2>&1 | grep -o '"result":"[^"]*"' | cut -c1-900; }
c(){ sed "s#@ARG@#$1#g" $D/p08_play.cs > ue/rs/p08_p.cs; r p08_p.cs ${2:-60}; }
case "$1" in
entrar)
  [ -e .PARAR_MEMORIA ] && { echo "PARAR_MEMORIA existe: nada de Play"; exit 1; }
  mkdir -p $D/save; [ -f $D/save/jogador.json ] || { cp "$S/jogador.json" $D/save/; cp "$S/jogador.json.bak" $D/save/ 2>/dev/null; }
  echo "$(date +%T) save guardado: $(md5sum "$S/jogador.json")" >> $L
  r sem_gravar.cs >> $L; r play_on.cs 120 >> $L; sleep 30; r fundo_on.cs >> $L; r continuar_sem_gravar.cs >> $L; r fundo_on.cs >> $L
  for k in $(seq 1 90); do x=$(r db_entrar_cidade.cs 50); echo "$(date +%T) $x" >> $L; [[ "$x" == *"jogo=True"* ]] && break; sleep 20; done
  sleep 60; r db_modo_livre.cs >> $L; r fechar_dialogo.cs >> $L; r terceira_pessoa.cs >> $L; echo "$(date +%T) $x" ;;
c) x=$(c "$2" ${3:-60}); echo "$(date +%T) [$2] $x" >> $L; echo "$x" ;;
sair)
  r parar_play.cs 120 >> $L; sleep 15
  cp $D/save/jogador.json "$S/jogador.json"; [ -f $D/save/jogador.json.bak ] && cp $D/save/jogador.json.bak "$S/jogador.json.bak"
  cmp "$S/jogador.json" $D/save/jogador.json && echo "$(date +%T) save devolvido (cmp ok): $(md5sum "$S/jogador.json")" | tee -a $L
  r com_gravar.cs >> $L ;;
esac
