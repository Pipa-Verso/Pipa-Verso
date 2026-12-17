#!/bin/bash
# t06: instala JanelasNoite.cs (+ bake novo) e testa no Play. Rodar SÓ com a trava do Unity (dono t06).
T="D:/Pipa Verse/Pipa-Verse/tools"; P="$T/agentes_12-11/t06_janelas_noite"; cd "$T"
R() { bash "$P/r.sh" "$@"; }
log() { echo "[$(date +%H:%M:%S)] $*"; }
LOGU="$LOCALAPPDATA/Unity/Editor/Editor.log"
SAVE="C:/Users/Usuário/AppData/LocalLow/Pipa Verse/Pipa Verse/save"
FOTOS="$T/historia/cap2/missao/fotos"
cap() { sed "s#@ARG@#t06_$1#g" ue/rs/cap_tela.cs > ue/rs/cap_t06.cs; R cap_t06.cs 60; sleep 2; cp "$FOTOS/t06_$1.png" "$P/fotos/" && log "foto $P/fotos/t06_$1.png"; }
ver() { sed "s#@ARG@#$1#g" ue/rs/t06_ver_modelo.cs > ue/rs/t06_ver.cs; R t06_ver.cs 60; }
medir() { local n0=$(wc -c < "$LOGU"); R medir_quadro.cs 60 >/dev/null; for i in $(seq 1 30); do sleep 1; tail -c +$n0 "$LOGU" | grep -a -m1 "MedirQuadroJ\] 120" && break; done; }

if [ "$1" != "soplay" ]; then
  r=$(R so_play.cs 50); log "$r"; [[ "$r" == *"play=False"* ]] || { log "editor em Play: parei"; exit 1; }
  # bake com o lado de fora das janelas da Vila pela maioria
  sed "s#@MODO@#gravar#" ue/rs/t06_janelas_bake.cs > ue/rs/t06_bake_g.cs; R t06_bake_g.cs 900 | head -2
  grep "lado de fora\|aberturas:" "$P/bake_gravar.txt"
  python "$P/spots.py" | tee "$P/spots.txt"
  n0=$(wc -c < "$LOGU")
  r=$(R so_play.cs 50); [[ "$r" == *"play=False"* ]] || exit 1; cp "$P/JanelasNoite.cs" "$T/../PipaVerse-Unity63/Assets/PipaVerse/Scripts/Mundo/JanelasNoite.cs"; log "JanelasNoite.cs copiado"
  R estado.cs 300 >/dev/null
  for i in $(seq 1 60); do r=$(R so_play.cs 50); [[ "$r" == *"compilando=False"* ]] && break; sleep 3; done; log "$r"
  if tail -c +$n0 "$LOGU" | grep -a "error CS"; then log "ERRO DE COMPILAÇÃO: desfazendo"; rm -f "$T/../PipaVerse-Unity63/Assets/PipaVerse/Scripts/Mundo/JanelasNoite.cs"; R estado.cs 300; exit 1; fi
  log "compilou sem erro CS"
fi

VILA=$(grep "SPOT vila" "$P/spots.txt" | awk '{print $4}'); CENTRO=$(grep "SPOT outros" "$P/spots.txt" | awk '{print $4}')
log "vila $VILA centro $CENTRO"
mkdir -p "$P/save_copia"; cp "$SAVE/jogador.json" "$SAVE/jogador.json.bak" "$P/save_copia/" 2>/dev/null; ls "$P/save_copia"
R sem_gravar.cs 30; R play_on.cs 30
for i in $(seq 1 60); do sleep 3; r=$(R so_play.cs 30); [[ "$r" == *"play=True"* ]] && break; done; log "$r"
sleep 5; R fundo_on.cs 30; R continuar_sem_gravar.cs 60; R fundo_on.cs 30
t0=$(date +%s)
for i in $(seq 1 200); do r=$(R db_entrar_cidade.cs 60); [[ "$r" == *"jogo=True"* ]] && break; sleep 6; done; log "cidade: $r em $(( $(date +%s) - t0 )) s"
sleep 8; R fundo_on.cs 30; R db_modo_livre.cs 60
ver info

# ---------- noite 21h: Vila
ver "hora 21"; ver "ir $VILA"; sleep 6; ver info; cap vila_21h_depois
medir; ver off; sleep 2; cap vila_21h_antes; medir; ver on
# ---------- noite 21h: Centro
ver "ir $CENTRO"; sleep 8; ver info; cap centro_21h_depois
medir; ver off; sleep 2; cap centro_21h_antes; medir; ver on
# ---------- madrugada e amanhecer (algumas apagam)
ver "hora 0.5"; sleep 2; ver info; cap centro_00h30
ver "hora 3"; sleep 2; ver info; cap centro_03h
ver "ir $VILA"; sleep 6; ver "hora 23"; sleep 2; ver info; cap vila_23h
# ---------- dia
ver "hora 12"; sleep 3; ver info; cap vila_12h_dia
ver "ir $CENTRO"; sleep 6; ver info; cap centro_12h_dia

R parar_play.cs 30
for i in $(seq 1 40); do sleep 3; r=$(R so_play.cs 30); [[ "$r" == *"play=False"* ]] && break; done; log "$r"
if cmp "$P/save_copia/jogador.json" "$SAVE/jogador.json"; then log "save intacto (cmp igual à cópia de antes do Play)"; else cp "$P/save_copia/jogador.json" "$SAVE/jogador.json"; [ -f "$P/save_copia/jogador.json.bak" ] && cp "$P/save_copia/jogador.json.bak" "$SAVE/jogador.json.bak"; cmp "$P/save_copia/jogador.json" "$SAVE/jogador.json" && log "save MUDOU no teste e foi devolvido (cmp igual)"; fi
ls -la "$SAVE/jogador.json"
R com_gravar.cs 30
git -C "$T/.." status --short PipaVerse-Unity63/ProjectSettings
log FIM
