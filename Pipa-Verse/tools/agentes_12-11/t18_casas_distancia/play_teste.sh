#!/bin/bash
# t18 (12/11/2026): teste no Play — fotos ANTES (materiais antigos), aplica os materiais, fotos DEPOIS, nos MESMOS pontos.
# Só roda com a trava .trava_unity já pega pelo t18. Uso: bash play_teste.sh
cd "D:/Pipa Verse/Pipa-Verse/tools"
D=agentes_12-11/t18_casas_distancia
r() { timeout ${2:-90} bash rs.sh "$1" $(( ${2:-90} - 10 )) 2>&1 | grep -o '"result":"[^"]*"' ; }
log() { echo "$(date +%T) $*" | tee -a $D/play_log.txt; }
foto() { echo "$1" > $D/foto_arg.txt; log "$(r t18cd_foto.cs 60)"; sleep 8; log "$(r t18cd_stats.cs 40)"; }
PONTOS=("A_rua_15a160m 620 0 -50 195 0.05" "B_rua_meio 620 0 0 195 0.05" "C_rua_longe 620 0 -55 180 0.02" "D_perto_14m 619 0 12 270 0.12")

s=$(r so_play.cs 50); log "$s"; [[ "$s" == *"play=False compilando=False"* ]] || { rm -f .trava_unity/dono.txt; rmdir .trava_unity; log "editor ocupado: trava solta, sem teste"; exit 1; }
SV="C:/Users/Usuário/AppData/LocalLow/Pipa Verse/Pipa Verse/save"; mkdir -p $D/save2; cp -p "$SV/jogador.json" "$SV/jogador.json.bak" $D/save2/
log "$(r sem_gravar.cs)"; log "$(r play_on.cs)"; sleep 15
log "$(r fundo_on.cs)"; log "$(r continuar_sem_gravar.cs)"; log "$(r fundo_on.cs)"
log "$(r db_entrar_cidade.cs 60)"
for i in $(seq 1 60); do x=$(r db_entrar_cidade.cs 60); [[ "$x" == *"jogo=True"* ]] && break; sleep 10; done; log "cidade: $x"
log "$(r db_modo_livre.cs)"; log "$(r t18cd_achar.cs 120 | cut -c1-120)"
sleep 10
for p in "${PONTOS[@]}"; do foto "antes_$p"; done
log "$(r t18cd_mat_apl.cs 60)"
sleep 3
for p in "${PONTOS[@]}"; do foto "depois_$p"; done
log "$(r parar_play.cs)"; sleep 10
log "$(r so_play.cs 50)"
cmp "$SV/jogador.json" $D/save2/jogador.json && log "save jogador.json igual" || { cp -p $D/save2/jogador.json "$SV/"; log "save devolvido"; }
cmp "$SV/jogador.json.bak" $D/save2/jogador.json.bak && log "save .bak igual" || { cp -p $D/save2/jogador.json.bak "$SV/"; log "bak devolvido"; }
log "$(r com_gravar.cs)"
git -C "D:/Pipa Verse/Pipa-Verse" status --short PipaVerse-Unity63/ProjectSettings | tee -a $D/play_log.txt
rm -f .trava_unity/dono.txt; rmdir .trava_unity && log "trava solta"
log FIM
