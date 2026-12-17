#!/bin/bash
# T1 (18/11/2026, pipas longe): um Play, cidade por setores; em Vila, Centro e Praça do Vento mede ANTES (flag 0 = toda pipa
# carregada, como era) e DEPOIS (flag 1 = descarga por distância), com foto do céu para o outro lado e foto perto da turma.
# Pré-requisito: código já compilado (Missao.DescarregarLonge) e a trava do Unity com o T1.
cd "D:/Pipa Verse/Pipa-Verse/tools"; D=pedidos_2026-11-18/t1_pipas_longe; L=$D/prova${RODADA:-}.log
S="C:/Users/Usuário/AppData/LocalLow/Pipa Verse/Pipa Verse/save"
mkdir -p $D/save; cp "$S/jogador.json" $D/save/; cp "$S/jogador.json.bak" $D/save/ 2>/dev/null
echo "$(date +%T) save antes: $(md5sum "$S/jogador.json")" >> $L
r(){ bash rs.sh $1 ${2:-60} 2>&1 | grep -o '"result":"[^"]*"' | cut -c1-900; }
m(){ sed "s#@ARG@#$1#g" $D/t1pl_medir.cs > ue/rs/t1pl_m.cs; r t1pl_m.cs ${2:-60}; }
f(){ sed "s#@ARG@#$1#g" $D/t1pl_foto.cs > ue/rs/t1pl_f.cs; r t1pl_f.cs 60; }
fim(){ echo "$(date +%T) saindo do Play" >> $L; f fim >> $L; r parar_play.cs 120 >> $L; sleep 15
  cp $D/save/jogador.json "$S/jogador.json"; [ -f $D/save/jogador.json.bak ] && cp $D/save/jogador.json.bak "$S/jogador.json.bak"
  cmp "$S/jogador.json" $D/save/jogador.json && echo "save devolvido (cmp ok): $(md5sum "$S/jogador.json")" >> $L
  r com_gravar.cs >> $L; echo "=== FIM $(date +%T)" >> $L; }
vivo(){ x=$(timeout 80 bash rs.sh so_play.cs 50 | grep -o 'play=[A-Za-z]*'); [[ "$x" == "play=True" ]] || { echo "$(date +%T) PLAY CAIU ($x)" >> $L; fim; exit 1; }; }
if [ -z "$CONTINUAR" ]; then
echo "$(date +%T) entrando no Play" >> $L
r sem_gravar.cs >> $L; r play_on.cs 120 >> $L; sleep 30; r fundo_on.cs >> $L; r continuar_sem_gravar.cs >> $L; r fundo_on.cs >> $L
for k in $(seq 1 90); do x=$(r db_entrar_cidade.cs 50); echo "$(date +%T) $x" >> $L; [[ "$x" == *"jogo=True"* ]] && break; sleep 20; done
[[ "$x" == *"jogo=True"* ]] || { echo "CIDADE NÃO CARREGOU" >> $L; fim; exit 1; }
sleep 90; r db_modo_livre.cs >> $L; r fechar_dialogo.cs >> $L; r terceira_pessoa.cs >> $L
fi
m "hora 11" >> $L
[ -n "$QUAL" ] && m "qual $QUAL" >> $L
sleep 60
# sessão longa: as pipas da cidade inteira sobem (flag 0, nada descarregado, calculadas fora da tela), depois o padrão
m "flag 0" >> $L; m "decolar 1" >> $L; sleep 150; m "decolar 0" >> $L

# ponto NOME X Z (onde o jogador fica) ; XL ZL = turma do outro lado (foto do céu) ; XP ZP = turma perto (foto da turma; "-" = sem)
ponto(){ N=$1; X=$2; Z=$3; XL=$4; ZL=$5; XP=$6; ZP=$7
  vivo; echo "=== $(date +%T) $N" >> $L
  p=$(m "ir $X $Z"); echo "$p" >> $L; sleep 45
  y=$(echo "$p" | sed -n 's/.*jogador em (\([^,]*\), \([^,]*\), \([^)]*\)).*/\2/p'); y=${y:-1}
  cy=$(awk -v a="$y" "BEGIN{print a+${ALTF:-1.7}}")
  for fl in 0 1; do
    tag=$([ $fl = 0 ] && echo antes || echo depois)
    m "flag $fl" >> $L; sleep 15; m rec >> $L; sleep 12
    m "medir ${N}_$tag" >> $L
    al=$(m "alvo $XL $ZL"); echo "alvo longe: $al" >> $L
    set -- $(echo "$al" | tr -d '"' | sed 's/^result:\(.*\)$/\1/')
    if [[ "$al" != *"ninguém"* ]]; then f "set $X $cy $Z $4 $5 $6" >> $L; sleep 3; f "foto ${N}_ceu_outro_lado_$tag${RODADA:-}" >> $L; sleep 3; f fim >> $L; fi
    if [ "$XP" != "-" ]; then
      ap=$(m "alvo $XP $ZP"); echo "alvo perto: $ap" >> $L
      set -- $(echo "$ap" | tr -d '"' | sed 's/^result:\(.*\)$/\1/')
      if [[ "$ap" != *"ninguém"* ]]; then
        cx=$(awk -v a="$1" -v b="$4" "BEGIN{print a-(b-a)*0.25}"); cz=$(awk -v a="$3" -v b="$6" "BEGIN{print a-(b-a)*0.25}"); cyy=$(awk -v a="$2" "BEGIN{print a+3}")
        f "set $cx $cyy $cz $4 $5 $6" >> $L; sleep 3; f "foto ${N}_turma_perto_$tag${RODADA:-}" >> $L; sleep 3; f fim >> $L
      fi
    fi
  done
}
ponto Vila 0 -50  -33.5 233  -26 -26
ponto Centro 371 330  371 49  - -
ponto PracaDoVento 775 36  371 49  775 36
fim
