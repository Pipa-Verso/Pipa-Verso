#!/bin/bash
# P04_V5f (25/11, ordem do coordenador; base: vaga_v5f.sh). Uso: bash vaga_v5f.sh   — quem chama pega .trava_unity + .trava_codigo ("P04 — V5f — hora"); editor aberto, fora do Play.
# Ordem: cadeira -> banco (patch 12 v2: passeio, 027, alameda) -> deslize (patch 15). Cada item fica ou desfaz SOZINHO; editor REINICIADO antes de cada Play;
# Play só com ≥ 10 GB livres com o editor recém-aberto e guarda aos 6,5 GB dentro do Play (rodada8.sh; corrigido pelo coordenador 25/11); conferência nos primeiros 60 s aborta com motivo; cada juiz imprime "MEDIU n" antes do veredito.
# Teto: 30 min de relógio — passou, o item em andamento é desfeito e a vaga fecha. O fechamento (QualitySettings, Unity, fila, travas, commit) é de quem chama.
set -u
W="D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-11-23/p04_npcs"; M="$W/medidas"; B="$W/bancos"; T="D:/Pipa Verse/Pipa-Verse/tools"
D="D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63"; S="$D/Assets/PipaVerse/Scripts"; cd "$W"; INICIO=$SECONDS; TETO=$((${TETO_MIN:-31}*60))
log() { echo "$(date +%H:%M:%S) [v5f] $*" | tee -a "$M/rodada2.log"; }
ping() { ( cd "$T" && timeout 50 bash rs.sh p04_ping.cs 20 2>&1 ) | grep -o 'play=[A-Za-z]*'; }
resta() { echo $(( (TETO - (SECONDS - INICIO)) / 60 )); }
compilar() { local ref="$1"
  ( cd "$T" && timeout 100 bash rs.sh compilar_agora.cs 60 >/dev/null 2>&1 )
  for i in $(seq 1 40); do [ "$D/Library/ScriptAssemblies/Assembly-CSharp.dll" -nt "$ref" ] && break; tail -300 "$LOCALAPPDATA/Unity/Editor/Editor.log" | grep -q "error CS" && break; sleep 5; done
  ! tail -300 "$LOCALAPPDATA/Unity/Editor/Editor.log" | grep -q "error CS" && [ "$D/Library/ScriptAssemblies/Assembly-CSharp.dll" -nt "$ref" ]; }
pid_projeto() { [ -n "${P04_PID_FALSO:-}" ] && { [ -s "$P04_PID_FALSO" ] && cat "$P04_PID_FALSO" && return 0; return 1; }
  local p; p=$(tasklist //v //fo csv //nh //fi "IMAGENAME eq Unity.exe" 2>/dev/null | grep -i "PipaVerse-Unity63" | head -1 | cut -d, -f2 | tr -d '"'); [ -n "$p" ] && echo "$p"; }
reiniciar() {
  log "reiniciando o editor (livre $(powershell -c "[math]::Round((Get-CimInstance Win32_OperatingSystem).FreePhysicalMemory/1MB,1)" | tr -d '\r') GB)"
  ( cd "$T" && timeout 50 bash rs.sh p04_fechar.cs 20 >/dev/null 2>&1; sleep 10; timeout 50 bash rs.sh p04_fechar.cs 20 >/dev/null 2>&1 )
  # 25/11 (coordenador): "editor não fechou" não trava a rodada — 60 s; depois encerra SÓ o processo Unity DESTE projeto (janela
  # "PipaVerse-Unity63 - ..."), primeiro sem /F, e registra; os auxiliares (AssetImportWorker) saem com ele
  for i in $(seq 1 12); do pid_projeto >/dev/null || break; sleep 5; done
  local pid; pid=$(pid_projeto)
  if [ -n "$pid" ]; then log "editor não fechou em 60 s: encerro só o processo do projeto (PID $pid)"; taskkill //PID "$pid" >/dev/null 2>&1
    for i in $(seq 1 6); do pid_projeto >/dev/null || break; sleep 5; done
    pid_projeto >/dev/null && { log "PID $pid não saiu em 30 s: taskkill /F"; taskkill //F //PID "$pid" >/dev/null 2>&1; sleep 10; }
    pid_projeto >/dev/null && { log "editor do projeto ainda de pé: paro a rodada"; exit 6; }
    log "editor do projeto encerrado (PID $pid)"; fi
  for i in $(seq 1 12); do tasklist | grep -qi "^Unity.exe" || break; sleep 5; done   # auxiliares
  powershell -NoProfile -Command "Start-Process -FilePath 'C:\Program Files\Unity\Hub\Editor\6000.3.25f1\Editor\Unity.exe' -ArgumentList '-projectPath \"D:\Pipa Verse\Pipa-Verse\PipaVerse-Unity63\"'"
  for i in $(seq 1 60); do [ "$(ping)" = "play=False" ] && break; sleep 10; done
  [ "$(ping)" = "play=False" ] || { log "editor não respondeu"; exit 6; }
  tail -400 "$LOCALAPPDATA/Unity/Editor/Editor.log" | grep -q "error CS" && { log "error CS ao abrir"; exit 5; }
  log "editor de pé, 0 error CS"; }
# 25/11 (coordenador, LEI "Unity: não quebrar"): NENHUMA gravação/remoção de .cs em Assets sem conferir play=False antes; em Play o passo aborta
fora_do_play() { [ "${ENSAIO:-0}" = 1 ] && return 0; local p; p=$(ping); if [ "$p" = "play=True" ]; then log "ABORTA o passo ($1): o editor está em Play — nada é gravado em Assets"; return 1; fi; log "gravação em Assets ($1) com ${p:-editor fechado}"; return 0; }
desfazer() { local dir="$1" ref="$2"; fora_do_play "desfazer $dir" || return 1; ( cd "$dir/antes" && find . -name "*.cs" | while read -r f; do cp "$f" "$S/$f"; done ); compilar "$ref" && log "desfeito ($dir), compilou 0 erros" || log "ERRO ao desfazer $dir"; }
play() { bash "${RODADA:-rodada8.sh}" "$1"; local rc=$?
  if [ $rc -eq 3 ] || [ $rc -eq 8 ]; then log "$1: memória ($([ $rc -eq 3 ] && echo 'guarda cortou no Play' || echo 'menos de 9 GB na entrada')) — reinicio e repito uma vez (LEI)"; reiniciar; bash "${RODADA:-rodada8.sh}" "$1"; rc=$?; fi; return $rc; }
# ENSAIO=1 (fora do Unity): reiniciar/Play/compilar/desfazer viram dublês; cada Play copia despejos REAIS da V5c/V5d para os nomes da V5f
# (ENSAIO_CASO: feliz | cadeira_em_pe | banco_falha | play_aborta) — prova os desvios do roteiro sem tocar no Unity nem em Assets.
if [ "${ENSAIO:-0}" = 1 ]; then
  LOGE="$W/ensaio_v5f_tmp/vaga.log"; mkdir -p "$W/ensaio_v5f_tmp"; : > "$LOGE"; log() { echo "$(date +%H:%M:%S) [v5f-ENSAIO] $*" | tee -a "$LOGE"; }
  limpa() { rm -f "$M"/sentado_v5f_* "$M"/pe_quadro_v5f_* "$M"/censo_v5f_banco_3min.txt; }; limpa; trap limpa EXIT
  S="$W/ensaio_v5f_tmp/Scripts"; mkdir -p "$S/Mundo" "$S/Avatar"
  for f in Mundo/AssentoNpc.cs Mundo/AgendaNpc.cs Avatar/PesNoChaoNpc.cs; do cp "$D/Assets/PipaVerse/Scripts/$f" "$S/$f"; done; cp "$D/Assets/PipaVerse/Scripts/Personagem.cs" "$S/"
  rm -f "$W/ensaio_v5e_tmp/banco_n"; NREIN=0
  reiniciar() { NREIN=$((NREIN+1)); if [ "${ENSAIO_CASO:-}" = hoje ] && [ $NREIN = 3 ]; then log "editor não fechou em 60 s: encerro só o processo do projeto (PID 16340)"; log "editor do projeto encerrado (PID 16340)"; fi; log "ensaio: reiniciar"; }; compilar() { log "ensaio: compilar"; return 0; }; desfazer() { log "ensaio: DESFARIA $1"; }
  ping() { echo play=False; }
  play() { local R="$W/medidas" C="${ENSAIO_CASO:-feliz}"; log "ensaio: Play $1 (caso $C)"
    [ "$C" = play_aborta ] && { log "CONFERÊNCIA ABORTOU ($1, 41 s): Morador sentado da Vila não achado sentado na cadeira"; return 9; }
    # caso "hoje" (respostas reais da V5e de 25/11): cadeira = os 11 despejos reais; banco 1ª vez = conferência aborta "despejo SEM a malha"
    # (como às 12:49), 2ª vez = despejos com malha (V5c); deslize = pe_quadro sem humanScale (o ajuste do 15 aborta)
    if [ "$C" = hoje ]; then case "$1" in
      cadeira) for a in "$R"/sentado_v5e_cadeira_*_q*.json; do cp "$a" "$M/$(basename "$a" | sed 's/sentado_v5e_/sentado_v5f_/')"; done; return 0;;
      banco) n=$(cat "$W/ensaio_v5e_tmp/banco_n" 2>/dev/null || echo 0); n=$((n+1)); echo $n > "$W/ensaio_v5e_tmp/banco_n"
             if [ $n = 1 ]; then log "CONFERÊNCIA ABORTOU (banco, 68 s): v5f_banco_Banco_passeio_012_c1_q1: ABORTA este quadro: despejo SEM a malha do banco"; return 9; fi;;
    esac; fi
    case "$1" in
      cadeira) for a in "$R"/sentado_antes_cadeira_vila_q*.json; do python -I - "$a" "$M/$(basename "$a" | sed 's/sentado_antes_cadeira_vila/sentado_v5f_cadeira_vila/')" "$C" <<'PY'
import sys, json
d = json.load(open(sys.argv[1], encoding="utf-8")); d["clipe_real"] = ("idle_peso" if sys.argv[3] == "cadeira_em_pe" else "sentado") + "|genies=True|direto=True"
json.dump(d, open(sys.argv[2], "w", encoding="utf-8"))
PY
               done;;
      banco) i=0; for bn in 027r passeio alameda; do for a in "$R"/sentado_antes_Banco_${bn}_q*.json; do i=$((i+1)); alvo=$( [ $bn = 027r ] && echo Banco_027 || ([ $bn = passeio ] && echo Banco_passeio_012 || echo Banco_alameda_18)); cp "$a" "$M/sentado_v5f_banco_${alvo}_c1_q$i.json"; done; done
             echo "sentados medidos 9, DENTRO do assento $([ "$C" = banco_falha ] && echo 3 || echo 0)" > "$M/censo_v5f_banco_3min.txt";;
      deslize_antes) if [ "$C" = feliz ]; then python -I - "$R/pe_quadro_antes.csv" "$M/pe_quadro_v5f_deslize_antes.csv" <<'PY'
import sys, csv
fat = {"Empinador_Igor": 1.18, "Empinador_Caio": 1.20, "Moço com o cachorro (Praça do Vento)": 1.43, "Morador da cidade 96": 2.05}
rows = list(csv.DictReader(open(sys.argv[1], encoding="utf-8"), delimiter=";"))
with open(sys.argv[2], "w", encoding="utf-8", newline="") as fo:
    w = csv.DictWriter(fo, fieldnames=list(rows[0].keys()) + ["humanScale"], delimiter=";"); w.writeheader()
    for r in rows: r["humanScale"] = f"{1.0 / fat.get(r['nome'], 1.0):.4f}"; w.writerow(r)
PY
                     else cp "$R/pe_quadro_antes.csv" "$M/pe_quadro_v5f_deslize_antes.csv"; fi;;
      deslize_depois) cp "$R/pe_quadro_deslizar_depois.csv" "$M/pe_quadro_v5f_deslize_depois.csv";;
    esac; return 0; }
fi
[ "${ENSAIO:-0}" = 1 ] || [ -d "$T/.trava_unity" ] && [ -d "$T/.trava_codigo" ] || [ "${ENSAIO:-0}" = 1 ] || { log "sem as travas"; exit 2; }
# o editor pode estar fechado: o reiniciar() de cada item abre um editor novo
for f in Avatar/PesNoChaoNpc.cs Mundo/AssentoNpc.cs Mundo/AgendaNpc.cs Personagem.cs; do log "md5 antes $f: $(md5sum "$S/$f" | cut -c1-8)"; done

# ---------- 1) CADEIRA (patch 13b: NPC no assento, elevação conferida pela pelve no corpo real, ajuste dos pés não desce quem senta)
# alvo provado fora do Unity: bancos/sim_13b.py 11/11 despejos de hoje (pelve +1 mm, 0 dentro); fica só se TODOS os quadros passam
desfazer13b() { desfazer patch13b "$S/Morador.cs" || return 1; fora_do_play "apagar CadeiraConferida.cs" || return 1; rm -f "$S/Mundo/CadeiraConferida.cs" "$S/Mundo/CadeiraConferida.cs.meta"; log "13b: CadeiraConferida.cs apagado"; compilar "$S/Morador.cs" || true; }
julgar_cadeira() { local r; r=$(python -I "$B/julga_cadeira.py" v5f 2>&1); log "cadeira: $(echo "$r" | tr '\n' ' ' | cut -c1-900)"
  echo "$r" | grep -q "MEDIU [1-9]" && ! echo "$r" | grep -q "FALHA\|ABORTA"; }
fora_do_play "aplicar 13b" || exit 4; python -I patch13b/aplicar13b.py $([ "${ENSAIO:-0}" = 1 ] && echo "--copia $S") > "${LOGE:-$M/rodada2.log}.aplicar13b" 2>&1 || { log "FALHA no patch 13b"; exit 4; }
reiniciar   # o editor recém-aberto compila o 13b na abertura (com ele fechado o compilar_agora não roda: 25/11 14:03)
if compilar "$S/Morador.cs"; then log "patch 13b: compilou 0 erros"
  play cadeira; rc=$?
  if ! python -I "$B/julga_cadeira.py" v5f 2>&1 | grep -q "MEDIU [1-9]" && [ "$(resta)" -ge 14 ]; then log "cadeira: SEM medida — repito uma vez"; reiniciar; play cadeira; rc=$?; fi
  if [ $rc -eq 0 ] && julgar_cadeira; then log "cadeira: FICA (todos os quadros: 0 dentro, pelve 0–8 mm, quadril no assento)"
  else log "cadeira: não provou — DESFAÇO"; desfazer13b; fi
  grep -a "\[Cadeira\] .*conferida" "$M/editor_v5f_cadeira.log" 2>/dev/null | tail -6 | while read -r l; do log "conferência: ${l:0:200}"; done
else log "patch 13b: ERRO de compilação — DESFAÇO"; desfazer13b; fi
python -I - "$M" <<'PY' | while read -r l; do log "cadeira clipe_real: $l"; done
import sys, glob, json, os
for a in sorted(glob.glob(os.path.join(sys.argv[1], "sentado_v5f_cadeira_*_q*.json"))):
    d = json.load(open(a, encoding="utf-8")); print(os.path.basename(a)[20:70], "| pedido", d.get("clipe"), "| real", d.get("clipe_real"))
PY

# ---------- 2) BANCO (patch 12 v2)
if [ "$(resta)" -ge 12 ]; then
  fora_do_play "aplicar 12 v2" || exit 4; python -I patch12/aplicar12.py $([ "${ENSAIO:-0}" = 1 ] && echo "--copia $S") > "${LOGE:-$M/rodada2.log}.aplicar12" 2>&1 || { log "FALHA no patch 12"; exit 4; }
  if compilar "$S/Mundo/AssentoNpc.cs"; then log "patch 12 v2: compilou 0 erros"
    reiniciar; play banco; rc=$?
    if ! python -I "$B/julga_banco.py" v5f_banco 2>&1 | grep -q "VEREDITO" && [ "$(resta)" -ge 9 ]; then log "banco: SEM medida — repito uma vez (sem aprovar nem desfazer)"; reiniciar; play banco; rc=$?; fi
    j=""; for bn in Banco_passeio_012 Banco_027 Banco_alameda_18; do r=$(python -I "$B/julga_banco.py" v5f_banco "$bn" 2>&1); log "banco $bn: $(echo "$r" | tr '\n' ' ' | cut -c1-500)"; j="$j$(echo "$r" | grep -o 'VEREDITO: [0-9]*/[0-9]*') "; done
    c3=$(grep -o 'sentados medidos [0-9]*, DENTRO do assento [0-9]*' "$M/censo_v5f_banco_3min.txt" 2>/dev/null | head -1)
    log "banco: $j | 3 min: $c3"
    if [ $rc -eq 0 ] && ! echo "$j" | grep -qE 'VEREDITO: ([0-9]+)/([0-9]+)' ; then log "banco: sem medida — DESFAÇO"; desfazer patch12 "$S/Mundo/AssentoNpc.cs"
    elif [ $rc -eq 0 ] && python -I -c "import re,sys; v=re.findall(r'(\d+)/(\d+)', sys.argv[1]); sys.exit(0 if v and all(a==b and int(b)>0 for a,b in v) else 1)" "$j" && echo "$c3" | grep -q "DENTRO do assento 0$"; then log "banco: FICA (todos os quadros passam e 0 dentro em 3 min)"
    else log "banco: não provou — DESFAÇO"; desfazer patch12 "$S/Mundo/AssentoNpc.cs"; fi
  else log "patch 12 v2: ERRO de compilação — DESFAÇO"; desfazer patch12 "$S/Mundo/AssentoNpc.cs"; fi
else log "banco: teto ($(resta) min) — não começo"; fi

# ---------- 3) DESLIZE (patch 15: velocidade do clipe pelo humanScale)
if [ "$(resta)" -ge 10 ]; then
  reiniciar; play deslize_antes; rc=$?
  k=$(python -I patch15/ajusta15.py v5f_deslize_antes 2>&1 | tee -a "${LOGE:-$M/rodada2.log}" | grep -o "NAT_POR_HUMANSCALE = [0-9.]*" | cut -d' ' -f3)
  log "deslize antes: $(python -I "$B/julga_deslizar.py" v5f_deslize_antes 2>&1 | grep MEDIU) | k = ${k:-ABORTOU}"
  if [ $rc -eq 0 ] && [ -n "$k" ] && [ "$(resta)" -ge 6 ]; then
    [ "${ENSAIO:-0}" = 1 ] || { mkdir -p patch15/antes; cp "$S/Personagem.cs" patch15/antes/Personagem.cs; }
    fora_do_play "aplicar 15" || exit 4; P04_ALVO="$S/Personagem.cs" python -I patch15/aplicar15.py "$k" >> "${LOGE:-$M/rodada2.log}" 2>&1 && compilar "$S/Personagem.cs" || { log "patch 15: falha ao aplicar/compilar — DESFAÇO"; desfazer patch15 "$S/Personagem.cs"; exit 5; }
    reiniciar; play deslize_depois; rc=$?
    if python -I "$B/julga_deslizar.py" v5f_deslize_depois 2>&1 | grep -q "ABORTA" && [ "$(resta)" -ge 6 ]; then log "deslize: SEM medida — repito uma vez"; reiniciar; play deslize_depois; rc=$?; fi
    a=$(python -I "$B/julga_deslizar.py" v5f_deslize_antes 2>&1 | grep MEDIU); d=$(python -I "$B/julga_deslizar.py" v5f_deslize_depois 2>&1 | grep -E "MEDIU|ABORTA")
    bio=$(grep -o 'tornozelo [-0-9]*…[-0-9]*°' "$M/censo_v5f_deslize_depois_campao.txt" 2>/dev/null | head -1); fora=$(grep -o 'com junta fora da LEI [0-9]*' "$M/censo_v5f_deslize_depois_campao.txt" 2>/dev/null | head -1)
    log "deslize: antes [$a] depois [$d] | $bio | $fora"
    if [ $rc -eq 0 ] && echo "$d" | grep -q "> 2 cm: 0 " && echo "$fora" | grep -q "LEI 0$"; then log "deslize: FICA (≤ 2 cm em todas as pisadas, 0 junta fora)"
    else log "deslize: não provou — DESFAÇO"; desfazer patch15 "$S/Personagem.cs"; fi
  else log "deslize: sem constante (ajuste abortou) ou sem tempo — patch 15 NÃO entra"; fi
else log "deslize: teto ($(resta) min) — não começo"; fi
for f in Avatar/PesNoChaoNpc.cs Mundo/AssentoNpc.cs Mundo/AgendaNpc.cs Personagem.cs; do log "md5 fim $f: $(md5sum "$S/$f" | cut -c1-8)"; done
log "V5f terminada em $(( (SECONDS-INICIO)/60 )) min"
