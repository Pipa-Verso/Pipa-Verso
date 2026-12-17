#!/bin/bash
# P04_V5e (25/11, ordem do coordenador). Uso: bash vaga_v5e.sh   — quem chama pega .trava_unity + .trava_codigo ("P04 — V5e — hora"); editor aberto, fora do Play.
# Ordem: cadeira -> banco (patch 12 v2: passeio, 027, alameda) -> deslize (patch 15). Cada item fica ou desfaz SOZINHO; editor REINICIADO antes de cada Play;
# Play só com ≥ 10 GB livres com o editor recém-aberto e guarda aos 6,5 GB dentro do Play (rodada7.sh; corrigido pelo coordenador 25/11); conferência nos primeiros 60 s aborta com motivo; cada juiz imprime "MEDIU n" antes do veredito.
# Teto: 30 min de relógio — passou, o item em andamento é desfeito e a vaga fecha. O fechamento (QualitySettings, Unity, fila, travas, commit) é de quem chama.
set -u
W="D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-11-23/p04_npcs"; M="$W/medidas"; B="$W/bancos"; T="D:/Pipa Verse/Pipa-Verse/tools"
D="D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63"; S="$D/Assets/PipaVerse/Scripts"; cd "$W"; INICIO=$SECONDS; TETO=$((${TETO_MIN:-31}*60))
log() { echo "$(date +%H:%M:%S) [v5e] $*" | tee -a "$M/rodada2.log"; }
ping() { ( cd "$T" && timeout 50 bash rs.sh p04_ping.cs 20 2>&1 ) | grep -o 'play=[A-Za-z]*'; }
resta() { echo $(( (TETO - (SECONDS - INICIO)) / 60 )); }
compilar() { local ref="$1"
  ( cd "$T" && timeout 100 bash rs.sh compilar_agora.cs 60 >/dev/null 2>&1 )
  for i in $(seq 1 40); do [ "$D/Library/ScriptAssemblies/Assembly-CSharp.dll" -nt "$ref" ] && break; tail -300 "$LOCALAPPDATA/Unity/Editor/Editor.log" | grep -q "error CS" && break; sleep 5; done
  ! tail -300 "$LOCALAPPDATA/Unity/Editor/Editor.log" | grep -q "error CS" && [ "$D/Library/ScriptAssemblies/Assembly-CSharp.dll" -nt "$ref" ]; }
reiniciar() {
  log "reiniciando o editor (livre $(powershell -c "[math]::Round((Get-CimInstance Win32_OperatingSystem).FreePhysicalMemory/1MB,1)" | tr -d '\r') GB)"
  ( cd "$T" && timeout 50 bash rs.sh p04_fechar.cs 20 >/dev/null 2>&1; sleep 10; timeout 50 bash rs.sh p04_fechar.cs 20 >/dev/null 2>&1 )
  for i in $(seq 1 24); do tasklist | grep -qi "^Unity.exe" || break; sleep 5; done
  tasklist | grep -qi "^Unity.exe" && { log "editor não fechou: não forço"; exit 6; }
  powershell -NoProfile -Command "Start-Process -FilePath 'C:\Program Files\Unity\Hub\Editor\6000.3.25f1\Editor\Unity.exe' -ArgumentList '-projectPath \"D:\Pipa Verse\Pipa-Verse\PipaVerse-Unity63\"'"
  for i in $(seq 1 60); do [ "$(ping)" = "play=False" ] && break; sleep 10; done
  [ "$(ping)" = "play=False" ] || { log "editor não respondeu"; exit 6; }
  tail -400 "$LOCALAPPDATA/Unity/Editor/Editor.log" | grep -q "error CS" && { log "error CS ao abrir"; exit 5; }
  log "editor de pé, 0 error CS"; }
desfazer() { local dir="$1" ref="$2"; ( cd "$dir/antes" && find . -name "*.cs" | while read -r f; do cp "$f" "$S/$f"; done ); compilar "$ref" && log "desfeito ($dir), compilou 0 erros" || log "ERRO ao desfazer $dir"; }
play() { bash "${RODADA:-rodada7.sh}" "$1"; local rc=$?
  if [ $rc -eq 3 ] || [ $rc -eq 8 ]; then log "$1: memória ($([ $rc -eq 3 ] && echo 'guarda cortou no Play' || echo 'menos de 9 GB na entrada')) — reinicio e repito uma vez (LEI)"; reiniciar; bash "${RODADA:-rodada7.sh}" "$1"; rc=$?; fi; return $rc; }
# ENSAIO=1 (fora do Unity): reiniciar/Play/compilar/desfazer viram dublês; cada Play copia despejos REAIS da V5c/V5d para os nomes da V5e
# (ENSAIO_CASO: feliz | cadeira_em_pe | banco_falha | play_aborta) — prova os desvios do roteiro sem tocar no Unity nem em Assets.
if [ "${ENSAIO:-0}" = 1 ]; then
  LOGE="$W/ensaio_v5e_tmp/vaga.log"; mkdir -p "$W/ensaio_v5e_tmp"; : > "$LOGE"; log() { echo "$(date +%H:%M:%S) [v5e-ENSAIO] $*" | tee -a "$LOGE"; }
  limpa() { rm -f "$M"/sentado_v5e_* "$M"/pe_quadro_v5e_* "$M"/censo_v5e_banco_3min.txt; }; limpa; trap limpa EXIT
  S="$W/ensaio_v5e_tmp/Scripts"; mkdir -p "$S/Mundo" "$S/Avatar"
  for f in Mundo/AssentoNpc.cs Mundo/AgendaNpc.cs Avatar/PesNoChaoNpc.cs; do cp "$D/Assets/PipaVerse/Scripts/$f" "$S/$f"; done; cp "$D/Assets/PipaVerse/Scripts/Personagem.cs" "$S/"
  reiniciar() { log "ensaio: reiniciar"; }; compilar() { log "ensaio: compilar"; return 0; }; desfazer() { log "ensaio: DESFARIA $1"; }
  ping() { echo play=False; }
  play() { local R="$W/medidas" C="${ENSAIO_CASO:-feliz}"; log "ensaio: Play $1 (caso $C)"
    [ "$C" = play_aborta ] && { log "CONFERÊNCIA ABORTOU ($1, 41 s): Morador sentado da Vila não achado sentado na cadeira"; return 9; }
    case "$1" in
      cadeira) for a in "$R"/sentado_antes_cadeira_vila_q*.json; do python -I - "$a" "$M/$(basename "$a" | sed 's/sentado_antes_cadeira_vila/sentado_v5e_cadeira_vila/')" "$C" <<'PY'
import sys, json
d = json.load(open(sys.argv[1], encoding="utf-8")); d["clipe_real"] = ("idle_peso" if sys.argv[3] == "cadeira_em_pe" else "sentado") + "|genies=True|direto=True"
json.dump(d, open(sys.argv[2], "w", encoding="utf-8"))
PY
               done;;
      banco) i=0; for bn in 027r passeio alameda; do for a in "$R"/sentado_antes_Banco_${bn}_q*.json; do i=$((i+1)); alvo=$( [ $bn = 027r ] && echo Banco_027 || ([ $bn = passeio ] && echo Banco_passeio_012 || echo Banco_alameda_18)); cp "$a" "$M/sentado_v5e_banco_${alvo}_c1_q$i.json"; done; done
             echo "sentados medidos 9, DENTRO do assento $([ "$C" = banco_falha ] && echo 3 || echo 0)" > "$M/censo_v5e_banco_3min.txt";;
      deslize_antes) if [ "$C" = feliz ]; then python -I - "$R/pe_quadro_antes.csv" "$M/pe_quadro_v5e_deslize_antes.csv" <<'PY'
import sys, csv
fat = {"Empinador_Igor": 1.18, "Empinador_Caio": 1.20, "Moço com o cachorro (Praça do Vento)": 1.43, "Morador da cidade 96": 2.05}
rows = list(csv.DictReader(open(sys.argv[1], encoding="utf-8"), delimiter=";"))
with open(sys.argv[2], "w", encoding="utf-8", newline="") as fo:
    w = csv.DictWriter(fo, fieldnames=list(rows[0].keys()) + ["humanScale"], delimiter=";"); w.writeheader()
    for r in rows: r["humanScale"] = f"{1.0 / fat.get(r['nome'], 1.0):.4f}"; w.writerow(r)
PY
                     else cp "$R/pe_quadro_antes.csv" "$M/pe_quadro_v5e_deslize_antes.csv"; fi;;
      deslize_depois) cp "$R/pe_quadro_deslizar_depois.csv" "$M/pe_quadro_v5e_deslize_depois.csv";;
    esac; return 0; }
fi
[ "${ENSAIO:-0}" = 1 ] || [ -d "$T/.trava_unity" ] && [ -d "$T/.trava_codigo" ] || [ "${ENSAIO:-0}" = 1 ] || { log "sem as travas"; exit 2; }
# o editor pode estar fechado: o reiniciar() de cada item abre um editor novo
for f in Avatar/PesNoChaoNpc.cs Mundo/AssentoNpc.cs Mundo/AgendaNpc.cs Personagem.cs; do log "md5 antes $f: $(md5sum "$S/$f" | cut -c1-8)"; done

# ---------- 1) CADEIRA (diagnóstico com clipe_real; sem patch nesta vaga — o 13b depende deste número)
if [ "${PULAR_CADEIRA:-0}" = 1 ]; then log "cadeira: já medida nesta vaga (retomada depois do editor que não fechou)"; rc=1; else reiniciar; play cadeira; rc=$?; fi
[ "${PULAR_CADEIRA:-0}" = 1 ] || { [ $rc -eq 0 ] && log "cadeira: $(python -I "$B/julga_cadeira.py" v5e 2>&1 | tr '\n' ' ' | cut -c1-600)" || log "cadeira: Play parou ($rc) — sem medida, nada a desfazer"; }
python -I - "$M" <<'PY' | while read -r l; do log "cadeira clipe_real: $l"; done
import sys, glob, json, os
for a in sorted(glob.glob(os.path.join(sys.argv[1], "sentado_v5e_cadeira_*_q*.json"))):
    d = json.load(open(a, encoding="utf-8")); print(os.path.basename(a)[20:70], "| pedido", d.get("clipe"), "| real", d.get("clipe_real"))
PY

# ---------- 2) BANCO (patch 12 v2)
if [ "$(resta)" -ge 12 ]; then
  python -I patch12/aplicar12.py $([ "${ENSAIO:-0}" = 1 ] && echo "--copia $S") > "${LOGE:-$M/rodada2.log}.aplicar12" 2>&1 || { log "FALHA no patch 12"; exit 4; }
  if compilar "$S/Mundo/AssentoNpc.cs"; then log "patch 12 v2: compilou 0 erros"
    reiniciar; play banco; rc=$?
    if ! python -I "$B/julga_banco.py" v5e_banco 2>&1 | grep -q "VEREDITO" && [ "$(resta)" -ge 9 ]; then log "banco: SEM medida — repito uma vez (sem aprovar nem desfazer)"; reiniciar; play banco; rc=$?; fi
    j=""; for bn in Banco_passeio_012 Banco_027 Banco_alameda_18; do r=$(python -I "$B/julga_banco.py" v5e_banco "$bn" 2>&1); log "banco $bn: $(echo "$r" | tr '\n' ' ' | cut -c1-500)"; j="$j$(echo "$r" | grep -o 'VEREDITO: [0-9]*/[0-9]*') "; done
    c3=$(grep -o 'sentados medidos [0-9]*, DENTRO do assento [0-9]*' "$M/censo_v5e_banco_3min.txt" 2>/dev/null | head -1)
    log "banco: $j | 3 min: $c3"
    if [ $rc -eq 0 ] && ! echo "$j" | grep -qE 'VEREDITO: ([0-9]+)/([0-9]+)' ; then log "banco: sem medida — DESFAÇO"; desfazer patch12 "$S/Mundo/AssentoNpc.cs"
    elif [ $rc -eq 0 ] && python -I -c "import re,sys; v=re.findall(r'(\d+)/(\d+)', sys.argv[1]); sys.exit(0 if v and all(a==b and int(b)>0 for a,b in v) else 1)" "$j" && echo "$c3" | grep -q "DENTRO do assento 0$"; then log "banco: FICA (todos os quadros passam e 0 dentro em 3 min)"
    else log "banco: não provou — DESFAÇO"; desfazer patch12 "$S/Mundo/AssentoNpc.cs"; fi
  else log "patch 12 v2: ERRO de compilação — DESFAÇO"; desfazer patch12 "$S/Mundo/AssentoNpc.cs"; fi
else log "banco: teto ($(resta) min) — não começo"; fi

# ---------- 3) DESLIZE (patch 15: velocidade do clipe pelo humanScale)
if [ "$(resta)" -ge 10 ]; then
  reiniciar; play deslize_antes; rc=$?
  k=$(python -I patch15/ajusta15.py v5e_deslize_antes 2>&1 | tee -a "${LOGE:-$M/rodada2.log}" | grep -o "NAT_POR_HUMANSCALE = [0-9.]*" | cut -d' ' -f3)
  log "deslize antes: $(python -I "$B/julga_deslizar.py" v5e_deslize_antes 2>&1 | grep MEDIU) | k = ${k:-ABORTOU}"
  if [ $rc -eq 0 ] && [ -n "$k" ] && [ "$(resta)" -ge 6 ]; then
    [ "${ENSAIO:-0}" = 1 ] || { mkdir -p patch15/antes; cp "$S/Personagem.cs" patch15/antes/Personagem.cs; }
    P04_ALVO="$S/Personagem.cs" python -I patch15/aplicar15.py "$k" >> "${LOGE:-$M/rodada2.log}" 2>&1 && compilar "$S/Personagem.cs" || { log "patch 15: falha ao aplicar/compilar — DESFAÇO"; desfazer patch15 "$S/Personagem.cs"; exit 5; }
    reiniciar; play deslize_depois; rc=$?
    if python -I "$B/julga_deslizar.py" v5e_deslize_depois 2>&1 | grep -q "ABORTA" && [ "$(resta)" -ge 6 ]; then log "deslize: SEM medida — repito uma vez"; reiniciar; play deslize_depois; rc=$?; fi
    a=$(python -I "$B/julga_deslizar.py" v5e_deslize_antes 2>&1 | grep MEDIU); d=$(python -I "$B/julga_deslizar.py" v5e_deslize_depois 2>&1 | grep -E "MEDIU|ABORTA")
    bio=$(grep -o 'tornozelo [-0-9]*…[-0-9]*°' "$M/censo_v5e_deslize_depois_campao.txt" 2>/dev/null | head -1); fora=$(grep -o 'com junta fora da LEI [0-9]*' "$M/censo_v5e_deslize_depois_campao.txt" 2>/dev/null | head -1)
    log "deslize: antes [$a] depois [$d] | $bio | $fora"
    if [ $rc -eq 0 ] && echo "$d" | grep -q "> 2 cm: 0 " && echo "$fora" | grep -q "LEI 0$"; then log "deslize: FICA (≤ 2 cm em todas as pisadas, 0 junta fora)"
    else log "deslize: não provou — DESFAÇO"; desfazer patch15 "$S/Personagem.cs"; fi
  else log "deslize: sem constante (ajuste abortou) ou sem tempo — patch 15 NÃO entra"; fi
else log "deslize: teto ($(resta) min) — não começo"; fi
for f in Avatar/PesNoChaoNpc.cs Mundo/AssentoNpc.cs Mundo/AgendaNpc.cs Personagem.cs; do log "md5 fim $f: $(md5sum "$S/$f" | cut -c1-8)"; done
log "V5e terminada em $(( (SECONDS-INICIO)/60 )) min"
