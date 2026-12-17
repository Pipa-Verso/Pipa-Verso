set -u
T="D:/Pipa Verse/Pipa-Verse/tools"; RS="$T/ue/rs"; W="$T/pedidos_2026-11-23/p04_npcs"; M="$W/medidas"
SAVE="$(cygpath -m "$USERPROFILE")/AppData/LocalLow/Pipa Verse/Pipa Verse/save/jogador.json"; SAVE_OK="$W/save/jogador_ORIGINAL_2126.json"
cd "$T"
log() { echo "$(date +%H:%M:%S) [v5] $*" | tee -a "$M/rodada2.log"; }
rs() { timeout $(( ${2:-60} + 40 )) bash rs.sh "$1" "${2:-60}" 2>&1 | grep -o '"result":"[^"]*"\|"error":"[^"]*"\|error CS[^"]*' | head -3; }
censo() { sed "s#@ARG@#$1#g" "$RS/p04_censo.cs" > "$RS/p04tmp.cs"; rs p04tmp.cs "${2:-60}"; }
arg() { sed "s#@ARG@#$2#g" "$RS/$1.cs" > "$RS/p04tmp_$1.cs"; rs "p04tmp_$1.cs" "${3:-60}"; }
livre() { powershell -c "[math]::Round((Get-CimInstance Win32_OperatingSystem).FreePhysicalMemory/1MB,2)" | tr -d '\r' | tr ',' '.'; }
esperar() { local s=$1; while [ $s -gt 0 ]; do awk -v l="$(livre)" 'BEGIN{exit !(l >= 6.5)}' || { log "GUARDA: livre $(livre) GB"; rs parar_play.cs 30; exit 3; }; sleep 5; s=$((s-5)); done; }
L0=$(grep -c "" "$LOCALAPPDATA/Unity/Editor/Editor.log")
log "entrar no Play (livre $(livre) GB)"
rs sem_gravar.cs 30; rs play_on.cs 30; esperar 25
for i in $(seq 1 20); do rs so_play.cs 20 | grep -q "play=True" && break; esperar 5; done
rs fundo_on.cs 30; esperar 3
for i in $(seq 1 30); do rs db_entrar_cidade.cs 40 | grep -q "jogo=True" && break; esperar 8; done
esperar 15; rs continuar_sem_gravar.cs 40; esperar 20; rs fundo_on.cs 30; rs db_modo_livre.cs 40; esperar 8; rs db_modo_livre.cs 40
rs p04_dlg.cs 30; rs p04_leve.cs 30
# 25/11 V5c: tipo Banco (Banco_027) — sentar e fotos de perto em vários ângulos até 2 no quadro
censo "tp 680 0.6 76" 30; esperar 10; TAG="Banco_c"
log "$TAG: $(arg p04_sentar_um "ir Banco" 30)"; esperar 10
r=$(arg p04_sentar_um "mandar Malandro da praça" 30); log "$TAG: $r"; NOME=$(echo "$r" | sed 's/"result":"//; s/ mandado sentar.*//')
ok=0; for i in $(seq 1 10); do esperar 5; r=$(arg p04_sentar_um conferir 30); echo "$r" | grep -q "SENTADO=True" && { ok=1; break; }; done; log "$TAG: $r"
if [ $ok = 1 ]; then
  esperar 5; censo "trava" 30; n=0
  for gr in 0 90 -90 45 -45 135 -135 180; do
    arg p04_foto_sentado "giro$gr $NOME" 30 > /dev/null; esperar 3; v=$(arg p04_foto_sentado "ver $NOME" 30)
    if echo "$v" | grep -q "NO_QUADRO=True"; then censo "foto v5_${TAG}_giro$gr" 30; log "$TAG: foto giro $gr salva ($v)"; n=$((n+1)); [ $n -ge 2 ] && break; else log "$TAG: giro $gr fora do quadro ($v)"; fi
  done
  arg p04_foto_sentado solta 30 > /dev/null
fi
# cadeira de plástico (Vila): espera o "Morador sentado" estar SENTADO (ele alterna sentar/levantar pela rotina) antes de gravar e fotografar
censo "tp -8 6.5 -20" 30; esperar 15; TAG="cadeira_c"; NOME="Morador sentado"; d=""
for i in $(seq 1 16); do d=$(rs p04_dump_sentado.cs 60); echo "$d" | grep -q "Morador sentado" && break; esperar 5; done
log "$TAG: despejo $d"
if echo "$d" | grep -q "Morador sentado"; then
  censo "trava" 30; n=0
  for gr in 0 90 -90 45 -45 135 -135 180; do
    arg p04_foto_sentado "giro$gr $NOME" 30 > /dev/null; esperar 3; v=$(arg p04_foto_sentado "ver $NOME" 30)
    if echo "$v" | grep -q "NO_QUADRO=True"; then censo "foto v5_${TAG}_giro$gr" 30; log "$TAG: foto giro $gr salva ($v)"; n=$((n+1)); [ $n -ge 2 ] && break; else log "$TAG: giro $gr fora do quadro ($v)"; fi
  done
  arg p04_foto_sentado solta 30 > /dev/null
else log "$TAG: o Morador sentado não ficou sentado em 80 s — cadeira sem medida"; fi
rs parar_play.cs 30; esperar 10
cmp -s "$SAVE" "$SAVE_OK" && log "save idêntico" || { cp "$SAVE_OK" "$SAVE"; log "save DEVOLVIDO"; }
(cd "D:/Pipa Verse/Pipa-Verse" && git checkout -- PipaVerse-Unity63/ProjectSettings/QualitySettings.asset)
log "V5c terminada"
