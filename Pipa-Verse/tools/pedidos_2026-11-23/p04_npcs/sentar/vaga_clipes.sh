#!/bin/bash
# 25/11/2026 (P04 SENTAR). Uso: bash vaga_sentar.sh <tag do Play> [aplicar]
# Pega tools/.trava_unity (espera conferindo a cada 20 s, até 40 min), com "aplicar" copia os .cs da cópia (sentar/) para Assets com o editor
# FORA do Play, reabre o editor (compila na abertura; 0 "error CS" e dll mais nova que o arquivo), roda UM Play (rodada9.sh <tag>), fecha o editor,
# devolve o QualitySettings, confere o save e solta a trava NA HORA. Qualquer saída solta a trava.
set -u
TAG="${1:?tag}"; APLICAR="${2:-}"
W="D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-11-23/p04_npcs"; M="$W/medidas"; T="D:/Pipa Verse/Pipa-Verse/tools"
D="D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63"; S="$D/Assets/PipaVerse/Scripts"; cd "$W"
SAVE="$(cygpath -m "$USERPROFILE")/AppData/LocalLow/Pipa Verse/Pipa Verse/save/jogador.json"
LOGF="$M/sentar.log"; log() { echo "$(date +%H:%M:%S) [sentar $TAG] $*" | tee -a "$LOGF"; }
ping() { ( cd "$T" && timeout 50 bash rs.sh p04_ping.cs 20 2>&1 ) | grep -o 'play=[A-Za-z]*' | head -1; }
compilando() { ( cd "$T" && timeout 50 bash rs.sh p04_ping.cs 20 2>&1 ) | grep -o 'compilando=[A-Za-z]*' | head -1; }
pid_projeto() { local p; p=$(tasklist //v //fo csv //nh //fi "IMAGENAME eq Unity.exe" 2>/dev/null | grep -i "PipaVerse-Unity63" | head -1 | cut -d, -f2 | tr -d '"'); [ -n "$p" ] && echo "$p"; }
livre() { tail -n 1 "$T/vigia_maquina/vigia_maquina.log" | grep -o 'livre=[0-9,]*' | cut -d= -f2 | tr ',' '.'; }
fechar() {
  pid_projeto >/dev/null || return 0
  [ "$(ping)" = "play=True" ] && { ( cd "$T" && timeout 70 bash rs.sh parar_play.cs 30 >/dev/null 2>&1 ); sleep 8; }
  ( cd "$T" && timeout 50 bash rs.sh p04_fechar.cs 20 >/dev/null 2>&1 )
  for i in $(seq 1 12); do pid_projeto >/dev/null || break; sleep 5; done
  local pid; pid=$(pid_projeto)
  if [ -n "$pid" ]; then log "editor não fechou em 60 s: encerro só o processo do projeto (PID $pid)"; taskkill //PID "$pid" >/dev/null 2>&1
    for i in $(seq 1 6); do pid_projeto >/dev/null || break; sleep 5; done
    pid_projeto >/dev/null && { taskkill //F //PID "$pid" >/dev/null 2>&1; sleep 10; }; fi
  pid_projeto >/dev/null && { log "editor do projeto ainda de pé"; return 6; }; tasklist 2>/dev/null | grep -qi "Unity.exe" || rm -f "$D/Temp/UnityLockfile"; return 0; }
abrir() {
  powershell -NoProfile -Command "Start-Process -FilePath 'C:\Program Files\Unity\Hub\Editor\6000.3.25f1\Editor\Unity.exe' -ArgumentList '-projectPath \"D:\Pipa Verse\Pipa-Verse\PipaVerse-Unity63\"'"
  for i in $(seq 1 60); do [ "$(ping)" = "play=False" ] && break
    if tasklist //v //fo csv //nh //fi "IMAGENAME eq Unity.exe" 2>/dev/null | grep -qi '"Error!"\|Safe Mode\|Enter Safe' || grep -aqi "safe mode" "$LOCALAPPDATA/Unity/Editor/Editor.log" 2>/dev/null; then
      log "editor abriu em Error!/Safe Mode — fecho o editor que abri e devolvo Assets"; local pe; pe=$(pid_projeto); [ -n "$pe" ] || pe=$(tasklist //v //fo csv //nh //fi "IMAGENAME eq Unity.exe" 2>/dev/null | grep -i '"Error!"\|Safe Mode' | head -1 | cut -d, -f2 | tr -d '"'); [ -n "$pe" ] && taskkill //F //PID "$pe" >/dev/null 2>&1; sleep 5
      tasklist 2>/dev/null | grep -qi "Unity.exe" || rm -f "$D/Temp/UnityLockfile"; return 6; fi
    sleep 10; done
  [ "$(ping)" = "play=False" ] || { log "editor não respondeu"; return 6; }
  for i in $(seq 1 24); do [ "$(compilando)" = "compilando=False" ] && break; sleep 5; done
  log "editor de pé ($(compilando))"; }
soltar() { fechar
  # 26/11 (00:42: a vaga saiu por erro de compilação e deixou 5 arquivos alterados em Assets para o agente seguinte): se aplicou e o Play NÃO
  # chegou ao fim, os arquivos aplicados voltam ao HEAD ANTES de soltar a trava (editor já fechado). 26/11 06:30: SEMPRE devolve, com ou sem Play;
  # o que passar é reaplicado e commitado depois, pela trava (nunca mais soltar com patch reprovado aplicado)
  if [ "${APLICOU:-0}" = 1 ]; then ( cd "D:/Pipa Verse/Pipa-Verse" && P=PipaVerse-Unity63/Assets/PipaVerse/Scripts && git checkout -- $P/Morador.cs $P/Mundo/CadeiraConferida.cs $P/Mundo/AssentoNpc.cs $P/Personagem.cs $P/Avatar/PesNoChaoNpc.cs $P/Mundo/AgendaNpc.cs $P/GTA4/Populacao/OcupanteCenario.cs $P/Mundo/RecolherNoite.cs $P/Mundo/NavegacaoNpc.cs ) && log "arquivos aplicados devolvidos ao HEAD antes de soltar a trava (git status: $(cd "D:/Pipa Verse/Pipa-Verse" && git status --short -- PipaVerse-Unity63/Assets/PipaVerse/Scripts | grep -c "Morador.cs|CadeiraConferida.cs|AssentoNpc.cs|AgendaNpc.cs|OcupanteCenario.cs|RecolherNoite.cs|NavegacaoNpc.cs|PesNoChaoNpc.cs") dos meus ainda modificados)"; fi
  ( cd "D:/Pipa Verse/Pipa-Verse" && git checkout -- PipaVerse-Unity63/ProjectSettings/QualitySettings.asset )
  log "save md5 $(md5sum "$SAVE" | cut -c1-8) | editor $(pid_projeto >/dev/null && echo ABERTO || echo fechado)"
  rm -f "$T/.trava_unity/dono.txt"; rmdir "$T/.trava_unity" 2>/dev/null && log "trava solta" || log "TRAVA NÃO SOLTA"; }

if [ "$APLICAR" = aplicar ]; then bash sentar/seco.sh >> "$LOGF" 2>&1 || { log "compilação a seco FALHOU — não peço a trava"; exit 1; }; log "compilação a seco: 0 erro"; fi
[ -e "$T/.PARAR_MEMORIA" ] && { log "existe .PARAR_MEMORIA — paro"; exit 4; }
ok=0; for i in $(seq 1 120); do mkdir "$T/.trava_unity" 2>/dev/null && { ok=1; break; }; sleep 20; done
[ $ok = 1 ] || { log "trava ocupada por 40 min ($(cat "$T/.trava_unity/dono.txt" 2>/dev/null)) — desisto sem tocar em nada"; exit 5; }
echo "SENTAR — $(date '+%d/%m %H:%M')" > "$T/.trava_unity/dono.txt"; log "trava minha (esperei $((i*20-20)) s)"
trap soltar EXIT

fechar || exit 6
if [ "$APLICAR" = aplicar ]; then
  APLICOU=1
  pid_projeto >/dev/null && { log "editor de pé: não gravo em Assets"; exit 6; }
  python -I sentar/montar_v3.py | tee -a "$LOGF"; bash sentar/juntar_outros.sh Morador.cs sentar/v3/Morador.cs sentar/Morador_aplicar.cs 70cdfeaad | tee -a "$LOGF" && bash sentar/juntar_outros.sh Mundo/CadeiraConferida.cs sentar/v3/CadeiraConferida.cs sentar/CadeiraConferida_aplicar.cs 70cdfeaad | tee -a "$LOGF" || exit 1; [ -f sentar/Morador_aplicar.cs ] && [ -f sentar/CadeiraConferida_aplicar.cs ] || exit 1; cp "$S/Morador.cs" "antes/Morador_antes_clipes_$(date +%Y-%m-%d_%H%M).cs"; cp sentar/Morador_aplicar.cs "$S/Morador.cs"; cp sentar/CadeiraConferida_aplicar.cs "$S/Mundo/CadeiraConferida.cs"; cp "$S/Mundo/AssentoNpc.cs" "antes/AssentoNpc_antes_banco_$(date +%Y-%m-%d_%H%M).cs"; python -I sentar/aplicar_banco.py "$S/Mundo/AssentoNpc.cs" || { log "AssentoNpc: altura pela malha NÃO aplicada"; exit 1; }; python -I sentar/aplicar_banco2.py "$S/Mundo/AssentoNpc.cs" || { log "AssentoNpc: encosto/mãos NÃO aplicado"; exit 1; }; python -I sentar/v3_banco.py "$S/Mundo/AssentoNpc.cs" || { log "AssentoNpc: medida única NÃO aplicada"; exit 1; }; for x in Mundo/AgendaNpc.cs GTA4/Populacao/OcupanteCenario.cs Mundo/RecolherNoite.cs Mundo/NavegacaoNpc.cs; do cp "$S/$x" "antes/$(basename "$x" .cs)_antes_levantar_$(date +%Y-%m-%d_%H%M).cs"; done; python -I sentar/v3_banco_levantar.py "$S/Mundo/AssentoNpc.cs" "$S/Mundo/AgendaNpc.cs" "$S/GTA4/Populacao/OcupanteCenario.cs" "$S/Mundo/RecolherNoite.cs" "$S/Mundo/NavegacaoNpc.cs" || { log "levantar com passo NÃO aplicado"; exit 1; }; cp "$S/Avatar/PesNoChaoNpc.cs" "antes/PesNoChaoNpc_antes_punho_$(date +%Y-%m-%d_%H%M).cs"; python -I sentar/aplicar_clipes_mixer.py - "$S/Personagem.cs" "$S/Avatar/PesNoChaoNpc.cs" || { log "Personagem/PesNoChaoNpc: leitura do mixer e punho NÃO aplicados"; exit 1; }; cp "$S/Personagem.cs" "antes/Personagem_antes_clipes_$(date +%Y-%m-%d_%H%M).cs"; (cd "D:/Pipa Verse/Pipa-Verse" && git diff --stat -- PipaVerse-Unity63/Assets/PipaVerse/Scripts/Personagem.cs | tail -n 1 | tee -a "$LOGF"); grep -q "graph.IsPlaying()) graph.Play()" "$S/Personagem.cs" || python -I sentar/aplicar_personagem.py "$S/Personagem.cs" || { log "ramo do ModoManual NÃO aplicado (o Personagem.cs mudou: conferir o git diff)"; exit 1; }; python -I sentar/montar_v3.py --personagem "$S/Personagem.cs" && log "copiados Morador.cs, CadeiraConferida.cs e o ramo de NPC do Classificar em Personagem.cs (editor fechado)" || exit 1
fi
[ "$(awk -v l="$(livre)" 'BEGIN{print (l >= 20) ? 1 : 0}')" = 1 ] || { log "livre $(livre) GB < 20 — não abro o editor"; exit 8; }
L0=$(grep -c "" "$LOCALAPPDATA/Unity/Editor/Editor.log" 2>/dev/null || echo 0)
taskkill //F //IM VBCSCompiler.exe >/dev/null 2>&1; log "VBCSCompiler encerrado (se havia)"
abrir || exit 6
# o Editor.log é recriado na abertura: os erros de compilação são procurados no arquivo inteiro
erros=$(grep -a "error CS" "$LOCALAPPDATA/Unity/Editor/Editor.log" | sort -u | head -4)
[ -n "$erros" ] && { log "ERRO CS: ${erros:0:700}"; exit 1; }
[ "$D/Library/ScriptAssemblies/Assembly-CSharp.dll" -nt "$S/Mundo/CadeiraConferida.cs" ] || { log "a dll não é mais nova que CadeiraConferida.cs"; exit 1; }
log "compilou 0 error CS (dll $(date -r "$D/Library/ScriptAssemblies/Assembly-CSharp.dll" +%H:%M:%S))"
[ "$(ping)" = "play=False" ] || { log "editor não está parado"; exit 6; }
powershell -NoProfile -Command "Get-CimInstance Win32_Process -Filter \"Name='Unity.exe'\" | Where-Object { \$_.CommandLine -match 'AssetImportWorker' } | ForEach-Object { Stop-Process -Id \$_.ProcessId -Force }" >/dev/null 2>&1; sleep 3
LV=$(powershell -c "[math]::Round((Get-CimInstance Win32_OperatingSystem).FreePhysicalMemory/1MB,1)" | tr -d '\r' | tr ',' '.'); log "AssetImportWorker encerrados; livre $LV GB antes do Play"
[ "$(awk -v l="$LV" 'BEGIN{print (l >= 12) ? 1 : 0}')" = 1 ] || { log "livre $LV GB < 12 — NÃO entro em Play"; exit 8; }
T0=$SECONDS; bash rodada9.sh "$TAG"; rc=$?; PLAY_OK=1; log "Play terminou (rodada9 saiu $rc) em $((SECONDS-T0)) s"
python -I sentar/juiz.py "$M" "${TAG}_" 2>&1 | tee -a "$LOGF" | cut -c1-320
exit 0
