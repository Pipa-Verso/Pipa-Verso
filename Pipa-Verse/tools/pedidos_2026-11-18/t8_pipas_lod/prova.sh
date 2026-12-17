#!/bin/bash
# T8 (18/11/2026): um Play por setores; em Vila e Praça do Vento mede as pipas-modelo de NPC: LOD normal x ForceLOD(0) (= sem LOD)
# x sem pipas (peso delas na tela), e tira fotos de uma pipa perto (LOD0) e a 40/80/120 m, normal e forçada no LOD0.
# Pré-requisito: trava do Unity com o T8. FASE=diag (só medir) ou FASE=final.
cd "D:/Pipa Verse/Pipa-Verse/tools"; D=pedidos_2026-11-18/t8_pipas_lod; L=$D/prova_${FASE:-diag}.log
S="C:/Users/Usuário/AppData/LocalLow/Pipa Verse/Pipa Verse/save"
[ -z "$CONTINUAR" ] && { mkdir -p $D/save; cp "$S/jogador.json" $D/save/; cp "$S/jogador.json.bak" $D/save/ 2>/dev/null; }
echo "$(date +%T) save antes: $(md5sum "$S/jogador.json")" >> $L
r(){ bash rs.sh $1 ${2:-60} 2>&1 | grep -o '"result":"[^"]*"' | cut -c1-3000; }
m(){ sed "s#@ARG@#$1#g" $D/t8_medir.cs > ue/rs/t8_m.cs; r t8_m.cs ${2:-60}; }
f(){ sed "s#@ARG@#$1#g" $D/t8_foto.cs > ue/rs/t8_f.cs; r t8_f.cs 60; }
fim(){ echo "$(date +%T) saindo do Play" >> $L; f fim >> $L; m "forcar -1" >> $L; r parar_play.cs 120 >> $L; sleep 15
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
sed "s#@ARG@#hora 11#g" $D/../t1_pipas_longe/t1pl_medir.cs > ue/rs/t1pl_m.cs; r t1pl_m.cs >> $L
sed "s#@ARG@#decolar 1#g" $D/../t1_pipas_longe/t1pl_medir.cs > ue/rs/t1pl_m.cs; r t1pl_m.cs >> $L; sleep 120
sed "s#@ARG@#decolar 0#g" $D/../t1_pipas_longe/t1pl_medir.cs > ue/rs/t1pl_m.cs; r t1pl_m.cs >> $L
[ -n "$QUAL" ] && { sed "s#@ARG@#qual $QUAL#g" $D/../t1_pipas_longe/t1pl_medir.cs > ue/rs/t1pl_m.cs; r t1pl_m.cs >> $L; }
fi
ponto(){ N=$1; X=$2; Z=$3
  vivo; echo "=== $(date +%T) $N" >> $L
  m "ir $X $Z" >> $L; sleep 50
  for B in 2 0.7; do
    m "bias $B" >> $L; m "forcar -1" >> $L
    m "limiar 0.25" >> $L; sleep 3; m rec >> $L; sleep 10; m "medir ${N}_b${B}_antes" >> $L
    m "limiar 0.5" >> $L; sleep 3; m rec >> $L; sleep 10; m "medir ${N}_b${B}_depois" >> $L
    m "sem 1" >> $L; m rec >> $L; sleep 10; m "medir ${N}_b${B}_semPipas" >> $L; m "sem 0" >> $L
  done
  m "bias 2" >> $L; m "limiar 0.5" >> $L
  f "perto 0 6" >> $L; sleep 4
  for dd in 6 12 20 40 80 120; do
    f "perto m $dd" >> $L; sleep 4
    m "forcar -1" >> $L; sleep 2; f "foto ${N}_${dd}m_depois" >> $L; sleep 3
    m "forcar 0" >> $L; sleep 2; f "foto ${N}_${dd}m_lod0" >> $L; sleep 3
    if [ $dd = 6 ]; then m "forcar 1" >> $L; sleep 2; f "foto ${N}_${dd}m_forcaLOD1" >> $L; sleep 3; m "forcar 2" >> $L; sleep 2; f "foto ${N}_${dd}m_forcaLOD2" >> $L; sleep 3; fi
    m "forcar -1" >> $L
  done
  f fim >> $L
}
ponto Vila 0 -50
ponto PracaDoVento 775 36
fim
