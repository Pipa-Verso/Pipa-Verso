#!/bin/bash
# t06 FASE A (com a trava, SEM Play): bake dos vidros → Resources/Noite/janelas_noite.bytes, instala JanelasNoite.cs, compila, solta a trava.
T="D:/Pipa Verse/Pipa-Verse/tools"; P="$T/agentes_12-11/t06_janelas_noite"; cd "$T"
R() { bash "$P/r.sh" "$@"; }
log() { echo "[$(date +%H:%M:%S)] $*"; }
soltar() { rm -f "$T/.trava_unity/dono.txt"; rmdir "$T/.trava_unity" && log "trava solta"; }
LOGU="$LOCALAPPDATA/Unity/Editor/Editor.log"; DEST="$T/../PipaVerse-Unity63/Assets/PipaVerse/Scripts/Mundo/JanelasNoite.cs"
r=$(R so_play.cs 50); log "$r"
[[ "$r" == *"play=False"* && "$r" == *"compilando=False"* ]] || { log "editor em Play/compilando: não apliquei"; soltar; exit 1; }
sed "s#@MODO@#gravar#" ue/rs/t06_janelas_bake.cs > ue/rs/t06_bake_g.cs; R t06_bake_g.cs 240 | head -2
grep "lado de fora\|aberturas:" "$P/bake_gravar.txt"
python "$P/spots.py" | tee "$P/spots.txt"
n0=$(wc -c < "$LOGU")
r=$(R so_play.cs 50); [[ "$r" == *"play=False"* ]] || { soltar; exit 1; }
[ -f "$DEST" ] && { log "JanelasNoite.cs já existia: cópia em antes/"; cp "$DEST" "$P/antes/"; }
cp "$P/JanelasNoite.cs" "$DEST"; log "JanelasNoite.cs copiado"
R estado.cs 240 >/dev/null
for i in $(seq 1 60); do r=$(R so_play.cs 50); [[ "$r" == *"compilando=False"* ]] && break; sleep 3; done; log "$r"
if tail -c +$n0 "$LOGU" | grep -a "error CS"; then
  log "ERRO DE COMPILAÇÃO: desfazendo"; rm -f "$DEST" "$DEST.meta"; R estado.cs 240 >/dev/null
  for i in $(seq 1 60); do r=$(R so_play.cs 50); [[ "$r" == *"compilando=False"* ]] && break; sleep 3; done; soltar; exit 1
fi
log "compilou: 0 error CS"
echo "APLICADO $(date +%H:%M) — JanelasNoite.cs em Assets/PipaVerse/Scripts/Mundo, Resources/Noite/janelas_noite.bytes gravado, 0 error CS" >> "$P/relatorio.md"
git -C "$T/.." status --short PipaVerse-Unity63/ProjectSettings
soltar
