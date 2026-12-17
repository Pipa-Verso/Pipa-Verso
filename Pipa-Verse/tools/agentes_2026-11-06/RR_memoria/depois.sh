#!/usr/bin/env bash
# Agente RR (06/11/2026): build só-scripts + medição "depois", sem intervenção.
# 1) espera a tools/.trava_unity_web ficar livre e pega (dono "RR medir");
# 2) espera nenhum PipaVerse.exe aberto; copia a Build/Windows atual da cópia para D:/Pipa Verse/RR_medir/Windows_rr;
# 3) leva para a cópia SÓ os arquivos do RR (merge de 3 vias se a cópia mudou desde a versão-base) e o RRSoScripts.cs;
# 4) build só-scripts para Windows_rr; tira o RRSoScripts.cs da cópia; solta a trava;
# 5) mede (PC livre: sem outro PipaVerse.exe) com Novo Jogo e save de teste (-save-pasta): Alta, PC fraco, PC do Eduardo
#    emulado (-vram 2048 -ram 14336) e perfil mínimo (-vram 512 -ram 4096).
set -u
REPO="/d/Pipa Verse/Pipa-Verse"; WEB="/d/Pipa Verse/PipaVerse-Web"; RR="$REPO/tools/agentes_2026-11-06/RR_memoria"
DEST="/d/Pipa Verse/RR_medir/Windows_rr"; TRAVA="$REPO/tools/.trava_unity_web"
log() { echo "$(date +%H:%M:%S) $*" | tee -a "$RR/depois_log.txt"; }

# 06/11 (coordenador): só depois que o QQ terminar a medição da build 3 dele (ele cria tools/.qq_medicao_fim)
FIMQQ="$REPO/tools/.qq_medicao_fim"
log "esperando $FIMQQ (fim da medição do QQ)"
until [ -e "$FIMQQ" ]; do sleep 30; done
log "esperando a trava web"
until mkdir "$TRAVA" 2>/dev/null; do sleep 20; done
echo "RR medir $(date '+%Y-%m-%d %H:%M:%S')" > "$TRAVA/dono.txt"; log "trava web pega"
soltar() { grep -q "RR medir" "$TRAVA/dono.txt" 2>/dev/null && rm -f "$TRAVA/dono.txt" && rmdir "$TRAVA" && log "trava web solta"; }

while tasklist //FI "IMAGENAME eq PipaVerse.exe" | grep -qi PipaVerse; do sleep 20; done
log "copiando Build/Windows → Windows_rr"
rm -rf "$DEST.novo"; cp -r "$WEB/Build/Windows" "$DEST.novo" && rm -rf "$DEST" && mv "$DEST.novo" "$DEST"
rm -f "$DEST"/*.txt

# arquivos do RR (caminho relativo a Assets/PipaVerse/Scripts)
ARQS="Avatar/StreamingTexturas.cs Avatar/TingirRoupas.cs Demo/CriacaoGenies.cs Demo/Inventario.cs Demo/MenuInicial.cs Demo/VitrinePrevia.cs Historia/Persistencia.cs Mundo/DiagnosticoDesempenho.cs Mundo/PerfilGrafico.cs PercursoTeste.cs Trafego/TrafegoCidade.cs Mundo/MemoriaVideo.cs Mundo/OrcamentoVideo.cs"
mkdir -p "$RR/copia_antes"
for a in $ARQS; do
  src="$REPO/PipaVerse-Unity63/Assets/PipaVerse/Scripts/$a"; dst="$WEB/Assets/PipaVerse/Scripts/$a"; b=$(basename "$a")
  [ -f "$dst" ] && cp "$dst" "$RR/copia_antes/$b"
  base=$(cd "$REPO" && git show "8c27dcfa3~1:PipaVerse-Unity63/Assets/PipaVerse/Scripts/$a" 2>/dev/null)
  if [ ! -f "$dst" ] || [ -z "$base" ]; then cp "$src" "$dst"; [ -f "$src.meta" ] && cp "$src.meta" "$dst.meta"; log "novo $a"; continue; fi
  t=$(mktemp -d); printf "%s" "$base" | sed 's/\r$//' > "$t/b"; sed 's/\r$//' "$src" > "$t/m"; sed 's/\r$//' "$dst" > "$t/c"
  if git merge-file -p "$t/m" "$t/b" "$t/c" > "$t/o"; then
    if grep -q $'\r$' "$dst"; then sed 's/$/\r/' "$t/o" > "$dst"; else cp "$t/o" "$dst"; fi; log "ok $a"
  else log "CONFLITO $a — usando a versão do repositório"; cp "$src" "$dst"; fi
done
mkdir -p "$WEB/Assets/WebOtimizar/Editor"; cp "$RR/RRSoScripts.cs" "$WEB/Assets/WebOtimizar/Editor/RRSoScripts.cs"

log "build só-scripts"
powershell -NoProfile -ExecutionPolicy Bypass -File "$(cygpath -w "$RR/lancar_rr_so_scripts.ps1")"
sleep 30
while powershell -NoProfile -c "if (Get-CimInstance Win32_Process -Filter \"Name='Unity.exe'\" | Where-Object { \$_.CommandLine -like '*RRSoScripts*' }) { exit 0 } else { exit 1 }"; do sleep 20; done
grep -a "\[RRSoScripts\]" "$RR/unity_rr_so_scripts.log" | tee -a "$RR/depois_log.txt"
rm -f "$WEB/Assets/WebOtimizar/Editor/RRSoScripts.cs" "$WEB/Assets/WebOtimizar/Editor/RRSoScripts.cs.meta"
soltar
grep -aq "\[RRSoScripts\] Succeeded" "$RR/unity_rr_so_scripts.log" || { log "BUILD FALHOU — sem medição"; exit 1; }

SAVE_T="$RR/save_teste"; mkdir -p "$SAVE_T"; cp -p "$RR/save_original/jogador.json" "$RR/save_original/jogador.json.bak" "$SAVE_T/"
SAVE_W="$(cygpath -w "$SAVE_T")"
REAL="/c/Users/Usuário/AppData/LocalLow/Pipa Verse/Pipa Verse/save"
medir() {
  while tasklist //FI "IMAGENAME eq PipaVerse.exe" | grep -qi PipaVerse; do sleep 20; done
  log "medindo $1"; bash "$RR/medir.sh" "$@" >> "$RR/depois_log.txt" 2>&1
  md5sum "$REAL"/* | tee -a "$RR/depois_log.txt"
}
medir depois_alta_novo "$DEST" 2400 -percurso-novo -save-pasta "$SAVE_W" -qualidade 2
medir depois_pcfraco_novo "$DEST" 2400 -percurso-novo -save-pasta "$SAVE_W" -pc-fraco -qualidade auto
medir depois_eduardo_novo "$DEST" 2400 -percurso-novo -save-pasta "$SAVE_W" -pc-fraco -qualidade auto -vram 2048 -ram 14336
medir depois_minimo_novo "$DEST" 2400 -percurso-novo -save-pasta "$SAVE_W" -qualidade auto -vram 512 -ram 4096
rm -f "$FIMQQ" && log "apagado $FIMQQ"
log "FIM depois"
