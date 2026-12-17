#!/bin/bash
# 29/10/2026 (item 9): teste no Play pelo protocolo (trava, save copiado, sem_gravar, play_on, fundo_on ... parar, devolver save + cmp, com_gravar)
T="/d/Pipa Verse/Pipa-Verse/tools"; cd "$T" || exit 1
I="$T/agentes_29-10/item09_corte_aparar"; SAVE="/c/Users/Usuário/AppData/LocalLow/Pipa Verse/Pipa Verse/save"
R() { bash rs.sh "$1" "${2:-60}" | grep -o '"result":"[^"]*"' | sed 's/^"result":"//; s/"$//'; }
TST() { sed "s#@ARG@#$1#g" ue/rs/item09_teste.cs > ue/rs/item09_t_run.cs; R item09_t_run.cs 60; }
CAP() { sed "s#@ARG@#$1#g" ue/rs/cap_tela.cs > ue/rs/cap_item09.cs; R cap_item09.cs 30; }
log() { echo "$(date +%T) $*"; }
# trava
for i in $(seq 1 120); do mkdir .trava_unity 2>/dev/null && break; log "trava ocupada: $(cat .trava_unity/dono.txt 2>/dev/null)"; sleep 30; done
[ -d .trava_unity ] && echo "item09 corte/aparar (agente 29/10) Play" > .trava_unity/dono.txt || { log "sem trava"; exit 1; }
solta() { rm -f .trava_unity/dono.txt; rmdir .trava_unity; log "trava solta"; }
r=$(R so_play.cs 50); log "$r"; [[ "$r" == *"play=False"* && "$r" == *"compilando=False"* ]] || { solta; exit 1; }
mkdir -p "$I/save_copia"; cp "$SAVE/jogador.json" "$SAVE/jogador.json.bak" "$I/save_copia/" 2>/dev/null; ls -la "$I/save_copia"
log "$(R sem_gravar.cs)"; log "$(R play_on.cs)"
for i in $(seq 1 40); do sleep 3; r=$(R so_play.cs 50); [[ "$r" == *"play=True"* ]] && break; done; log "$r"
for i in $(seq 1 15); do sleep 2; m=$(R digo2_mundo.cs); [[ "$m" == *"mundo livre"* ]] && break; done; log "$m"; log "$(R fundo_on.cs)"
sleep 5; log "$(TST prep)"
sleep 10; log "$(TST estado)"
log "$(TST piloto)"
ok=0
for i in $(seq 1 30); do sleep 3; e=$(TST estado); if [[ "$e" =~ "emboladas na linha dele: "[1-9] ]]; then ok=1; break; fi; [[ $((i % 6)) == 0 ]] && log "$(TST piloto)"; done
log "$e"
if [ $ok == 1 ]; then
  log "$(TST olhar)"; sleep 1; log "$(CAP item09_1_embolada)"; sleep 2; log "$(TST olhar)"; sleep 1; log "$(CAP item09_2_embolada)"
  log "$(TST estado)"
  log "$(TST recolher)"; sleep 1.2; log "$(TST estado)"; log "$(TST olhar)"; log "$(CAP item09_3_recolhendo)"
  for i in $(seq 1 15); do sleep 1; e=$(TST estado); [[ "$e" == *"pipas aparadas 1"* || "$e" == *"pipas aparadas 2"* ]] && break; done
  log "$e"; log "$(CAP item09_4_aparada)"
fi
log "$(TST fim)"
log "$(R parar_play.cs)"
for i in $(seq 1 30); do sleep 3; r=$(R so_play.cs 50); [[ "$r" == *"play=False"* ]] && break; done; log "$r"
cp "$I/save_copia/jogador.json" "$SAVE/jogador.json"; cp "$I/save_copia/jogador.json.bak" "$SAVE/jogador.json.bak" 2>/dev/null
cmp "$I/save_copia/jogador.json" "$SAVE/jogador.json" && log "save devolvido (cmp igual)"
cmp "$I/save_copia/jogador.json.bak" "$SAVE/jogador.json.bak" && log "bak devolvido (cmp igual)"
log "$(R com_gravar.cs)"
solta
