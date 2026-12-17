#!/bin/bash
# P04_DEVOLVER (25/11, ordem do coordenador; ≤ 6 min, SEM Play). Quem chama pega .trava_unity + .trava_codigo ("P04 — devolver — hora").
# 1) Unity fechado conferido (nenhum processo do projeto) — senão para; 2) cópia DATADA de cada arquivo; 3) devolver_head.py --assets (só os trechos
# do P04: PesNoChaoNpc, AgendaNpc, OcupanteCenario, NavegacaoNpc, EmpinarComoJogador -> HEAD; AssentoNpc.cs + .meta apagados; Morador só ritmo/
# plantarSentado; LugaresCidade só a linha do patch 7); 4) abre o editor e confere a compilação REAL: compilando=False, dll mais nova que os arquivos
# devolvidos, 0 "error CS" no Editor.log desta abertura; 5) fecha o editor (encerra só o processo do projeto se não fechar em 60 s).
set -u
W="D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-11-23/p04_npcs"; M="$W/medidas"; T="D:/Pipa Verse/Pipa-Verse/tools"
D="D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63"; S="$D/Assets/PipaVerse/Scripts"; cd "$W"
log() { echo "$(date +%H:%M:%S) [devolver] $*" | tee -a "$M/rodada2.log"; }
ping() { ( cd "$T" && timeout 50 bash rs.sh p04_ping.cs 20 2>&1 ) | grep -o 'play=[A-Za-z]* compilando=[A-Za-z]*' | head -1; }
pid_projeto() { local p; p=$(tasklist //v //fo csv //nh //fi "IMAGENAME eq Unity.exe" 2>/dev/null | grep -i "PipaVerse-Unity63" | head -1 | cut -d, -f2 | tr -d '"'); [ -n "$p" ] && echo "$p"; }
[ -d "$T/.trava_unity" ] && [ -d "$T/.trava_codigo" ] || { log "sem as travas"; exit 2; }
tasklist | grep -qi "^Unity.exe" && { log "há Unity aberto ($(pid_projeto)) — não devolvo com o editor aberto"; exit 3; }
log "Unity fechado conferido (nenhum Unity.exe)"
F="Avatar/PesNoChaoNpc.cs Mundo/AssentoNpc.cs Mundo/AssentoNpc.cs.meta Mundo/AgendaNpc.cs GTA4/Populacao/OcupanteCenario.cs Mundo/NavegacaoNpc.cs EmpinarComoJogador.cs Morador.cs Mundo/LugaresCidade.cs"
C="$W/antes_devolver_$(date +%Y%m%d_%H%M%S)"; for f in $F; do [ -f "$S/$f" ] && { mkdir -p "$C/$(dirname "$f")"; cp "$S/$f" "$C/$f"; }; done
for f in $F; do log "md5 antes $f: $(md5sum "$S/$f" 2>/dev/null | cut -c1-8)"; done; log "cópia datada: $C"
python -I devolver_head.py --assets >> "$M/rodada2.log" 2>&1 || { log "devolver_head FALHOU — devolvo a cópia"; for f in $F; do [ -f "$C/$f" ] && cp "$C/$f" "$S/$f"; done; exit 4; }
for f in $F; do log "md5 depois $f: $(md5sum "$S/$f" 2>/dev/null | cut -c1-8)"; done
L0=$(grep -c "" "$LOCALAPPDATA/Unity/Editor/Editor.log" 2>/dev/null || echo 0)
powershell -NoProfile -Command "Start-Process -FilePath 'C:\Program Files\Unity\Hub\Editor\6000.3.25f1\Editor\Unity.exe' -ArgumentList '-projectPath \"D:\Pipa Verse\Pipa-Verse\PipaVerse-Unity63\"'"
for i in $(seq 1 60); do ping | grep -q "play=False" && break; sleep 10; done
for i in $(seq 1 36); do ping | grep -q "compilando=False" && [ "$D/Library/ScriptAssemblies/Assembly-CSharp.dll" -nt "$S/Morador.cs" ] && break; sleep 5; done
erros=$(grep -a "error CS" "$LOCALAPPDATA/Unity/Editor/Editor.log" | head -3)
DLL=$(date -r "$D/Library/ScriptAssemblies/Assembly-CSharp.dll" +%H:%M:%S); NOVA=$([ "$D/Library/ScriptAssemblies/Assembly-CSharp.dll" -nt "$S/Morador.cs" ] && echo sim || echo NÃO)
log "compilação real: estado $(ping) | dll $DLL (mais nova que os devolvidos: $NOVA) | error CS: ${erros:-0}"
( cd "$T" && timeout 50 bash rs.sh p04_fechar.cs 20 >/dev/null 2>&1 ); for i in $(seq 1 12); do pid_projeto >/dev/null || break; sleep 5; done
p=$(pid_projeto); [ -n "$p" ] && { log "editor não fechou em 60 s: encerro só o processo do projeto (PID $p)"; taskkill //PID "$p" >/dev/null 2>&1; sleep 20; pid_projeto >/dev/null && taskkill //F //PID "$p" >/dev/null 2>&1; }
log "Unity fechado: $(tasklist | grep -ci '^Unity.exe') processos"
[ -z "$erros" ] && [ "$NOVA" = sim ] && { log "DEVOLVIDO e compila 0 erros"; exit 0; }
log "COMPILAÇÃO NÃO PROVADA ($NOVA / ${erros:0:120}) — devolvo a cópia datada"; for f in $F; do [ -f "$C/$f" ] && cp "$C/$f" "$S/$f"; done; exit 5
