# P04 (25/11): ensaio a seco do reiniciar() da vaga_v5f.sh quando o editor não fecha — sem tocar no Unity de ninguém.
# rs.sh, taskkill, tasklist, powershell e sleep são dublês; o "processo do projeto" é um arquivo com o PID (P04_PID_FALSO).
# Casos: fecha sozinho; sai com taskkill sem /F; só sai com /F; não sai nem com /F (a rodada para). Termina com "ENSAIO n/4 ok".
W="D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-11-23/p04_npcs"; E="$W/ensaio_v5e_tmp/kill"; mkdir -p "$E"; printf 'exit 0\n' > "$E/rs.sh"
FUNCS=$(sed -n '/^pid_projeto() {/,/^  log "editor de pé/p' "$W/vaga_v5f.sh")
ok=0
for caso in "fecha_sozinho:0:editor de pé" "sai_sem_F:1:encerrado (PID 12345)" "precisa_F:2:taskkill /F" "nao_sai:9:paro a rodada"; do
  IFS=: read -r nome vezes espera <<< "$caso"; echo 12345 > "$E/pid"; echo 0 > "$E/n"; [ "$nome" = fecha_sozinho ] && : > "$E/pid"
  out=$(T="$E" P04_PID_FALSO="$E/pid" VEZES=$vezes E="$E" FUNCS="$FUNCS" bash -c '
    log() { echo "  $*"; }; ping() { echo play=False; }
    taskkill() { local n; n=$(cat "$E/n"); n=$((n+1)); echo $n > "$E/n"; echo "  [dublê] taskkill $*"; [ $n -ge $VEZES ] && : > "$E/pid"; return 0; }
    tasklist() { return 0; }; powershell() { case "$*" in *FreePhysical*) echo 15;; esac; }; sleep() { :; }; tail() { :; }
    eval "$FUNCS"
    reiniciar; echo "  [saída $?]"' 2>&1)
  if echo "$out" | grep -q -- "$espera"; then ok=$((ok+1)); r=ok; else r=FALHA; fi
  echo "== $nome ($r, esperava: $espera)"; echo "$out" | grep -v "reiniciando" | head -7
done
echo "ENSAIO $ok/4 ok"
