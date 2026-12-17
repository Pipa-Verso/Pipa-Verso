#!/bin/bash
# P08 — REGRESSÃO FINAL do pedido 8 (grama "bugada"), regras do coordenador de 25/11. Rodar SÓ na vez do P08, COM .trava_unity ("P08").
# 2 setores, um Play por setor, editor RECÉM-ABERTO antes de cada Play:
#   S1 = c11, faixa sul da Laje Nova (ponto da foto do Eduardo; chão LN_piso/ChaoTerraGrama)
#   S2 = Campão da Praça do Vento (Campao_grama_terra/ChaoNatural; a pista nova do P02 fica ao lado)
# Em cada setor: perfil fraco (Horizonte.Nivel 0) e normal × 12:00 e 07:00 × perto e longe + 2º quadro 1 s depois (cintilação).
# Regras (25/11, Premiere aberto): ≥ 9 GB livres com o editor recém-aberto (senão aborta com motivo); guarda aos 6,5 GB a cada 5 s (sai do Play);
#   Editor.log tem de ter "derivados em dia … a cidade virá em pedaços" e NÃO "ReeloCity inteira"; espera o chão do setor sob o
#   jogador (comando chao, até 150 s); conferência aborta com motivo; ≤ 10 min de Play (5 por setor), teto 13 min de relógio;
#   retomada (pula foto já gravada); save e QualitySettings restaurados no início e no fim (cópia do QualitySettings guardada antes);
#   commit SÓ pelos caminhos do P08, sem push.
# Critério (pedido 8): por foto, R−B do chão ≥ 20 no perfil fraco; fraco × normal ≤ ±2 (R−B); sem faixa/bloco novo (fraco × normal);
#   cintilação (2 quadros, 1 s) ≤ 3 níveis; TODAS as fotos olhadas uma a uma em tamanho real antes do veredito final (humano/agente).
set -u
R="D:/Pipa Verse/Pipa-Verse"; T="$R/tools"; D="$T/pedidos_2026-11-23/p08_grama"; EV="$R/production/qa/evidence/pedidos_2026-11-23/p08_grama"
S="$(cygpath -m "$USERPROFILE")/AppData/LocalLow/Pipa Verse/Pipa Verse/save"; MD5="5e2f9d401ff689a8586e90df1911060b"; L="$D/regressao.log"
LOGU="$LOCALAPPDATA/Unity/Editor/Editor.log"; Q="$R/PipaVerse-Unity63/ProjectSettings/QualitySettings.asset"; INI=$(date +%s)
cd "$T"
log(){ echo "$(date '+%d/%m %H:%M:%S') [P08 regressão] $*" | tee -a "$L"; }
livre(){ powershell -NoProfile -Command "[math]::Round((Get-CimInstance Win32_OperatingSystem).FreePhysicalMemory/1MB,1)" | tr -d '\r' | tr ',' '.'; }
rs(){ timeout $(( ${2:-60} + 40 )) bash rs.sh "$1" "${2:-60}" 2>&1 | grep -o '"result":"[^"]*"\|"error":"[^"]*"' | head -3; }
ping(){ rs p04_ping.cs 20 | grep -o 'play=[A-Za-z]*'; }
c(){ [ -e "$D/.abortar" ] && return 1; bash "$D/play.sh" c "$1" ${2:-60} | tee -a "$L"; }
espera(){ timeout "$1" tail -f /dev/null 2>/dev/null; }
restaurar(){
  if [ "$(md5sum "$S/jogador.json" | cut -c1-32)" != "$MD5" ]; then
    if [ "$(md5sum "$D/save/jogador.json" 2>/dev/null | cut -c1-32)" = "$MD5" ]; then cp -p "$D/save/jogador.json" "$S/jogador.json"; cp -p "$D/save/jogador.json.bak" "$S/jogador.json.bak" 2>/dev/null; log "save devolvido da cópia (md5 $MD5)"
    else log "ABORTA: save fora do md5 e sem cópia boa"; exit 2; fi; fi
  if ! git -C "$R" diff --quiet -- "$Q"; then mkdir -p "$D/qualitysettings"; cp -p "$Q" "$D/qualitysettings/QualitySettings_$(date +%Y%m%d_%H%M%S).asset"; git -C "$R" checkout -- "$Q"; log "QualitySettings: cópia em qualitysettings/ e devolvido ao commit"; fi; }
aborta(){ log "ABORTA: $*"; if grep -q "guarda" "$D/.abortar" 2>/dev/null; then log "(o motivo de verdade é a guarda: $(cat "$D/.abortar"))"; else echo "$*" > "$D/.abortar"; fi; }   # 25/11: não apaga o motivo da guarda
[ -e .PARAR_MEMORIA ] && { log "ABORTA: .PARAR_MEMORIA existe"; exit 1; }
grep -q "P08" .trava_unity/dono.txt 2>/dev/null || { log "ABORTA: sem a trava do P08"; exit 1; }
rm -f "$D/.abortar"; restaurar
reabrir(){   # editor recém-aberto antes de cada Play
  log "reabrindo o editor (livre $(livre) GB)"
  rs p04_fechar.cs 20 >/dev/null; espera 10; rs p04_fechar.cs 20 >/dev/null
  for i in $(seq 1 24); do tasklist | grep -qi "^Unity.exe" || break; espera 5; done
  tasklist | grep -qi "^Unity.exe" && { aborta "editor não fechou (não forço)"; return 1; }
  powershell -NoProfile -Command "Start-Process -FilePath 'C:\Program Files\Unity\Hub\Editor\6000.3.25f1\Editor\Unity.exe' -ArgumentList '-projectPath \"D:\Pipa Verse\Pipa-Verse\PipaVerse-Unity63\"'"
  for i in $(seq 1 60); do [ "$(ping)" = "play=False" ] && break; espera 10; done
  [ "$(ping)" = "play=False" ] || { aborta "editor não respondeu após abrir"; return 1; }
  tail -400 "$LOGU" | grep -q "error CS" && { aborta "error CS ao abrir o editor"; return 1; }
  local l; l=$(livre); awk "BEGIN{exit !($l < 9)}" && { aborta "só $l GB livres com o editor recém-aberto (< 9)"; return 1; }
  log "editor de pé, 0 error CS, livre $l GB"; }
guarda_on(){ rm -f "$D/.guarda_fim"; local fim=$1
  ( while [ ! -e "$D/.guarda_fim" ]; do l=$(livre)
      if awk "BEGIN{exit !($l < 6.5)}"; then echo "guarda: livre $l GB < 6,5" > "$D/.abortar"; echo "$(date '+%d/%m %H:%M:%S') [P08 regressão] GUARDA: livre $l GB < 6,5 — saio do Play" >> "$L"; bash rs.sh parar_play.cs 60 >/dev/null 2>&1; break; fi
      if [ $(date +%s) -gt $fim ] || [ $(( $(date +%s) - INI )) -gt 600 ]; then echo "tempo: passou do teto (5 min de Play no setor ou 13 min de relógio)" > "$D/.abortar"; bash rs.sh parar_play.cs 60 >/dev/null 2>&1; break; fi
      espera 5; done ) & }
foto(){ [ -f "$EV/regressao_$1.png" ] && { log "já existe regressao_$1 (retomada)"; return 0; }; c "pronto" >/dev/null; c "foto regressao_$1" >/dev/null; espera 3
        [ -f "$EV/regressao_$1.png" ] && log "gravada regressao_$1" || aborta "foto regressao_$1 não apareceu no disco"; }
setor(){  # setor NOME X Z camPerto(6) camLonge(6) colisor_esperado
  local nome=$1 x=$2 z=$3 cp="$4" cl="$5" col=$6
  ls "$EV"/regressao_*_"$nome"_*.png >/dev/null 2>&1 && [ $(ls "$EV"/regressao_*_"$nome"_*.png | wc -l) -ge 10 ] && { log "$nome já completo (retomada)"; return 0; }
  reabrir || return 1
  local n0; n0=$(wc -l < "$LOGU"); guarda_on $(( $(date +%s) + 360 ))
  bash "$D/play.sh" entrar >> "$L" 2>&1
  tail -n +"$n0" "$LOGU" | grep -a -q "ReeloCity inteira" && aborta "Editor.log: ReeloCity inteira no Play"
  tail -n +"$n0" "$LOGU" | grep -a -q "virá em pedaços.*derivados em dia\|derivados em dia.*pedaços" || aborta "Editor.log sem 'derivados em dia … a cidade virá em pedaços'"
  [ -e "$D/.abortar" ] || log "Editor.log: $(tail -n +"$n0" "$LOGU" | grep -a -o 'cidade virá em pedaços[^\"]*' | head -1)"
  [ -e "$D/.abortar" ] || rs "$T/pedidos_2026-11-22/t26_pipa_parede/b20/t26_play_leve.cs" 30 | cut -c1-160 | tee -a "$L"
  c "ir $x $z"
  # carregado = o RAIO de cima acha um colisor de chão sob o jogador (qualquer nome, menos o próprio Jogador); "$col" só é anotado
  local ok=0 r=""; for i in $(seq 1 30); do [ -e "$D/.abortar" ] && break
    r=$(c "chao $x $z" | grep -o 'col=[^ ]*' | grep -v 'col=Jogador' | head -1); [ -n "$r" ] && { ok=1; break; }; espera 5; done
  [ $ok = 1 ] && log "$nome: chão sob o jogador pelo raio: $r (esperado: $col)" || aborta "$nome: nenhum chão sob o jogador pelo raio em 150 s"
  # 25/11 12:13 (ordem do coordenador): a detecção da tela "Carregando" não pôde ser ensaiada fora do Unity, então o critério é o
  # simples e robusto: chão sob o jogador pelo raio (acima) + 10 s de espera + diálogo/cartão fechados. "carregando=" só é anotado.
  espera 10
  local pr=""; for i in $(seq 1 12); do [ -e "$D/.abortar" ] && break; pr=$(c "pronto" | grep -o 'carregando=[A-Za-z]* dialogo=[A-Za-z]*'); echo "$pr" | grep -q "dialogo=False" && break; espera 5; done
  echo "$pr" | grep -q "dialogo=False" && log "$nome: 10 s depois do chão, diálogo fechado ($pr — 'carregando' só anotado)" || aborta "$nome: diálogo não fechou em 60 s ($pr)"
  for perfil in 0 1; do n=$([ $perfil = 0 ] && echo fraco || echo normal); c "perfil $perfil" >/dev/null || break
    for h in 12 7; do c "hora $h" >/dev/null || break; c "set $cp" >/dev/null; espera 5; c "nevoa" | cut -c1-120 >/dev/null
      foto "${n}_${nome}_${h}h_perto"; [ $h = 12 ] && { espera 1; foto "${n}_${nome}_${h}h_perto_1s"; }
      c "set $cl" >/dev/null; espera 4; foto "${n}_${nome}_${h}h_longe"
      # grama ao lado da pista nova do P02 (só no setor do Campão, 12h): continua igual depois do PistaPreenchimento/Concreto_skate
      [ "$nome" = campao ] && [ $h = 12 ] && { c "set 690 8 112 712 0 135" >/dev/null; espera 4; foto "${n}_pista_${h}h_longe"; }
    done; done
  c "perfil 1" >/dev/null; c "hora 8.5" >/dev/null; c "fim" >/dev/null
  touch "$D/.guarda_fim"; bash "$D/play.sh" sair >> "$L" 2>&1; restaurar
  [ -e "$D/.abortar" ] && return 1; log "$nome concluído ($(ls "$EV"/regressao_*_"$nome"_*.png | wc -l) fotos)"; }
# Um ponto por Play, o mais leve primeiro (Campão = praça, a célula mais leve medida pelo P10: ~6,5 GB × 10 GB na Vila).
# Se a guarda cortar: fecha o Unity, reabre e tenta UMA vez de novo; cortou de novo -> solta a trava, deixa a linha na fila e avisa.
desistir(){ log "GUARDA CORTOU DUAS VEZES ($1): solto a trava, a linha P08 fica na fila — AVISAR O COORDENADOR"
  echo "$(date '+%d/%m %H:%M') P08: guarda de memória cortou 2× no setor $1 ($(cat "$D/.abortar" 2>/dev/null)); trava solta, linha na fila" > "$D/AVISO_COORDENADOR.txt"
  rm -f "$T/.trava_unity/dono.txt"; rmdir "$T/.trava_unity" 2>/dev/null; exit 7; }
rodar(){ local nome=$1; shift
  setor "$nome" "$@" && return 0
  grep -q "guarda" "$D/.abortar" 2>/dev/null || return 1        # aborto por outro motivo: não repete, só relata
  log "$nome: guarda cortou — reabro o editor e tento UMA vez de novo"; rm -f "$D/.abortar"
  setor "$nome" "$@" && return 0
  grep -q "guarda" "$D/.abortar" 2>/dev/null && desistir "$nome"; return 1; }
log "início (livre $(livre) GB)"
rodar campao 775 40 "765 8 20 780 0 50" "740 18 -10 790 0 60" "Campao_grama_terra" && { setor c11 -10 230 "-17.47 5.32 233.64 -3 0 226" "-40 14 255 20 0 222" "Chao_Nivel_Baixo" || { grep -q "guarda" "$D/.abortar" 2>/dev/null && log "c11 (Laje Nova): CORTADO PELA MEMÓRIA — não insisto (ordem 25/11 10:27)"; true; }; }
[ -e "$D/.abortar" ] && log "INTERROMPIDA: $(cat "$D/.abortar") — rodar de novo retoma das fotos que faltam"
# Medidas (cor, faixas/blocos, cintilação) e veredito automático; as fotos ainda são olhadas uma a uma depois
python -I -X utf8 "$D/regressao_medir.py" "$EV" | tee "$D/regressao_medida.txt" | tee -a "$L"
cd "$R" && P08ARQ="$(ls "$EV"/regressao_*.png 2>/dev/null | sed "s#$R/##") tools/pedidos_2026-11-23/p08_grama/regressao_medida.txt tools/pedidos_2026-11-23/p08_grama/regressao.log" && \
  git add -- $P08ARQ && git -c user.name="iMagik367" -c user.email="imagikstudiosproducoes@gmail.com" commit -q -m "test(chao): regressão final P08 — c11 e Campão, perfil fraco x normal, 12h e 07h

Story: pedidos-2026-11-23 P08

Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>" -- $P08ARQ 2>&1 | tail -1
log "fim ($(( ($(date +%s) - INI) / 60 )) min; livre $(livre) GB)"
