#!/bin/bash
# P09 — vaga V5 (25/11, ≤ 20 min), SÓ o pedido 9 (bichos; pessoas fora do juiz). Ordem do coordenador de 25/11 14:5x:
#  (a) C (GatoMissao + CaoAtras na física única) com ANTES × DEPOIS de verdade: com play=False desfaz a C (cópia), mede gato da diária
#      fugindo/seguindo e cão que persegue SEM ela; reaplica (play=False) e mede de novo. Fica só se o depois estiver em ±8 mm e não for
#      pior que o antes. Gato em −8 mm ou pior → causa no log (quadro do mínimo).
#  (b) CACHORRO_MANDADO: "rastro" quadro a quadro (folga, clipe, raiz × NavMesh, raio do centro do ApoioNoChao, osso do contato)
#      solto na Vila, subindo/parado na Escada_1461 e descendo correndo — SEM correção (causa) e COM a D (aplicar_mandado.py: só ele,
#      raio do centro de 0,35 m a partir da raiz). Juiz próprio da D: ele em ±8 mm (pior passada e mín.) e os outros bichos da Vila
#      sem piorar em relação ao antes; senão a D se desfaz.
#  (c) CAPIVARA EM CIMA de uma Pedras_lago seca ("pedra_seca": raio sob os 4 cantos das patas), censo de dia (12 h, só em memória).
#  (d) FOTOS com câmera livre ao lado do bicho (foto2: sem o corpo/mochila do jogador, nada tapando por raio, fração pelos vértices),
#      1,2 / 1,6 / 2,0 m até ≥ 15 %.
#  (e) QualitySettings restaurado DEPOIS de fechar o editor; commit por caminho (git add + commit) com o hash certo no log.
set -u
T="D:/Pipa Verse/Pipa-Verse/tools"; RS="$T/ue/rs"; W="$T/pedidos_2026-11-23/p09_animais_flutuando"; REPO="D:/Pipa Verse/Pipa-Verse"
A="PipaVerse-Unity63/Assets/PipaVerse"; SAVE="$(cygpath -m "$USERPROFILE")/AppData/LocalLow/Pipa Verse/Pipa Verse/save/jogador.json"
SAVE_OK="$W/save/jogador_105859.json"; MD5_OK=5e2f9d401ff689a8586e90df1911060b
UNITY="C:/Program Files/Unity/Hub/Editor/6000.3.25f1/Editor/Unity.exe"; ELOG="$LOCALAPPDATA/Unity/Editor/Editor.log"
E="$W/estado5"; mkdir -p "$E" "$W/medidas"; LOG="$W/medidas/vaga5.log"; FOTOS="$REPO/production/qa/evidence/pedidos_2026-11-23/p09_animais_flutuando"
OUTROS='cao_rua|gato|galinha|cao_do_dono'
log() { echo "$(date '+%d/%m %H:%M:%S') $*" | tee -a "$LOG"; }
rs() { (cd "$T"; timeout $(( ${2:-60} + 40 )) bash rs.sh "$1" "${2:-60}" 2>&1 | grep -o '"result":"[^"]*"\|"error":"[^"]*"\|error CS[^"]*' | head -3); }
arg() { sed "s#@ARG@#$2#g" "$RS/$1.cs" > "$RS/p09tmp_$1.cs"; rs "p09tmp_$1.cs" "${3:-60}"; }
livre() { powershell -NoProfile -Command "[math]::Round((Get-CimInstance Win32_OperatingSystem).FreePhysicalMemory/1MB,2)" | tr ',' '.'; }
feito() { [ -e "$E/$1.ok" ]; }; marca() { date '+%d/%m %H:%M:%S' > "$E/$1.ok"; }
cortou() { [ -e "$E/CORTOU" ] || [ -e "$T/.PARAR_MEMORIA" ]; }
md5f() { md5sum < "$1" | cut -c1-32; }
qs() { git -C "$REPO" checkout -- PipaVerse-Unity63/ProjectSettings/QualitySettings.asset 2>/dev/null; }
save_ok() { [ "$(md5f "$SAVE")" = "$MD5_OK" ] || { cp "$SAVE_OK" "$SAVE"; log "save devolvido ($(md5f "$SAVE"))"; }; }
fechar_editor() { powershell -NoProfile -Command "\$p=Get-Process Unity -ErrorAction SilentlyContinue | Where-Object MainWindowTitle -like 'PipaVerse-Unity63*' | Select-Object -First 1; if(\$p){\$id=\$p.Id; \$p.CloseMainWindow()|Out-Null; for(\$i=0;\$i -lt 60;\$i++){ if(-not (Get-Process -Id \$id -ErrorAction SilentlyContinue)){break}; Start-Sleep 2 }}" >/dev/null; }
reiniciar() {
  log "editor: reiniciando (livre $(livre) GB)"; fechar_editor; qs
  powershell -NoProfile -Command "Start-Process -FilePath '$UNITY' -ArgumentList '-projectPath','\"$REPO/PipaVerse-Unity63\"','-force-d3d11'" >/dev/null
  for i in $(seq 1 40); do sleep 6; rs so_play.cs 20 | grep -q "play=False compilando=False" && { log "editor pronto"; return 0; }; done
  log "editor NÃO respondeu"; return 1
}
fora_do_play() { rs so_play.cs 20 | grep -q "play=False" || { log "ABORTA: editor não está fora do Play antes de gravar em Assets"; return 1; }; }
vigia_liga() { rm -f "$E/VIGIA_FIM"; ( while [ ! -e "$E/VIGIA_FIM" ]; do l=$(livre); if awk "BEGIN{exit !($l < 6.5)}"; then
      echo "$(date '+%H:%M:%S') livre $l GB < 6,5" >> "$E/CORTOU"; (cd "$T"; timeout 60 bash rs.sh parar_play.cs 30 >/dev/null 2>&1); break; fi; sleep 5; done ) & VIGIA=$!; }
vigia_desliga() { touch "$E/VIGIA_FIM"; wait "${VIGIA:-0}" 2>/dev/null; rm -f "$E/VIGIA_FIM"; }
sair() { vigia_desliga; rs parar_play.cs 30 >/dev/null; sleep 10; save_ok; }

# ------------------------------------------------------------------ correções (só fora do Play)
aplica_C() { (cd "$W"; python -I aplicar_bichos_extra.py) | tee -a "$LOG" | grep -q "gravado\|já aplicado" && log "C aplicada" || { log "C NÃO aplicada"; return 1; }; }
desfaz_C() { (cd "$W"; python -I aplicar_bichos_extra.py --desfazer) | tee -a "$LOG" | grep -q "devolvido" && log "C DESFEITA" || { log "C NÃO desfeita"; return 1; }; }
aplica_D() { (cd "$W"; python -I aplicar_mandado.py) | tee -a "$LOG" | grep -q "gravado" && { marca D; log "D aplicada"; } || { log "D NÃO aplicada"; return 1; }; }
desfaz_D() { (cd "$W"; python -I aplicar_mandado.py --desfazer) | tee -a "$LOG" | grep -q "devolvido" && { rm -f "$E/D.ok"; log "D DESFEITA"; } || { log "D NÃO desfeita"; return 1; }; }
compilar() { rs p09_refresh.cs 150 >/dev/null; sleep 50; for i in $(seq 1 20); do rs so_play.cs 20 | grep -q "compilando=False" && break; sleep 5; done
  local n; n=$(grep -c "error CS" "$ELOG"); log "compilado: error CS = $n"; [ "$n" = "0" ]; }
ensaio_inicio() {   # a seco contra o disco de agora: sem a C (antes) e com C + D (depois); os dois têm de dar 0 erros
  local X0 X1 r; X0="$(python -I -c 'import tempfile;print(tempfile.gettempdir().replace(chr(92),"/"))')/p09_vaga5_$(date +%H%M%S)"; X1="${X0}_d"; mkdir -p "$X0" "$X1"
  cp -r "$REPO/$A/Scripts" "$X0/"; cp "$W/antes/GatoMissao_2026-11-25_1301.cs" "$X0/Scripts/Diarias/GatoMissao.cs"; cp "$W/antes/CaoAtras_2026-11-25_1301.cs" "$X0/Scripts/Perseguicao/CaoAtras.cs"
  r=$(cd "$W"; timeout 600 python -I compilar_seco.py --fonte "$X0/Scripts" 2>&1 | grep -a "csc sa" | tr -cd "[:print:]"); log "ensaio a seco SEM a C: $r"
  echo "$r" | grep -q "erros 0" || { log "ABORTA: compilação a seco sem a C com erro"; return 1; }
  cp -r "$REPO/$A/Scripts" "$X1/"; (cd "$W"; python -I aplicar_mandado.py --fonte "$X1/Scripts" --copia "$X1/Scripts") | tee -a "$LOG" | grep -q "FALHA" && { log "ABORTA: D não confere"; return 1; }
  r=$(cd "$W"; timeout 600 python -I compilar_seco.py --fonte "$X1/Scripts" 2>&1 | grep -a "csc sa" | tr -cd "[:print:]"); log "ensaio a seco COM C+D: $r"
  echo "$r" | grep -q "erros 0" || { log "ABORTA: compilação a seco com C+D com erro"; return 1; }
}

# ------------------------------------------------------------------ Play
entrar() {
  local l; l=$(livre); awk "BEGIN{exit !($l >= 9)}" || { log "ABORTA: livre $l GB < 9 com o editor aberto"; return 1; }
  vigia_liga
  rs sem_gravar.cs 30 >/dev/null; rs play_on.cs 30 >/dev/null; sleep 25
  for i in $(seq 1 20); do rs so_play.cs 20 | grep -q "play=True" && break; sleep 5; cortou && return 1; done
  grep -a "\[Cidade\]" "$ELOG" | tail -1 | tee -a "$LOG" | grep -q "derivados em dia" || { log "ABORTA: Editor.log sem 'derivados em dia'"; return 1; }
  rs fundo_on.cs 30 >/dev/null
  for i in $(seq 1 30); do rs db_entrar_cidade.cs 40 | grep -q "jogo=True" && break; sleep 8; cortou && return 1; done
  sleep 10; rs continuar_sem_gravar.cs 40 >/dev/null; sleep 10
  rs fechar_dialogo.cs 40 >/dev/null; rs db_modo_livre.cs 40 >/dev/null; sleep 3; rs db_modo_livre.cs 40 >/dev/null
}
pronto() {
  local t0=$(date +%s) r=""
  while [ $(( $(date +%s) - t0 )) -lt 150 ]; do
    rs fechar_dialogo.cs 40 >/dev/null
    r=$(arg p09_censo "pronto" 40)
    local j; j=$(echo "$r" | grep -o "jogador=([^)]*)" | tr -d 'jogador=()' | tr ',' ' ')
    if [ -n "$j" ] && awk -v a="$j" -v x="$1" -v z="$3" 'BEGIN{split(a,p," "); d=(p[1]-x)^2+(p[3]-z)^2; exit !(d<=25)}'; then
      echo "$r" | grep -q "pronto=1" && { log "$4 pronto em $(( $(date +%s) - t0 )) s: $r"; return 0; }
    else arg p09_censo "tp $1 $2 $3" 40 >/dev/null; fi
    cortou && return 1; sleep 8
  done
  log "ABORTA $4: setor não ficou pronto em 150 s ($r)"; return 1
}
censo() {   # censo <tag> <hora> <seg> [raio] [sem_esperar]
  local tag="$1"; feito "$tag" && return 0; cortou && return 1
  rs fechar_dialogo.cs 40 >/dev/null; arg p09_censo "hora $2" 30 >/dev/null; sleep 3
  arg p09_censo "medir $tag $3 ${4:-90}" 30 >/dev/null; [ "${5:-}" = "sem_esperar" ] && return 0; sleep $(( $3 + 6 )); censo_ok "$tag"
}
censo_ok() { local f="$W/medidas/$1.txt"; grep -q "FIM" "$f" 2>/dev/null || { log "$1 SEM MEDIDA"; return 1; }
  local n; n=$(grep -o "TOTAL seres [0-9]*" "$f" | grep -o "[0-9]*$"); log "MEDIU $n seres em $1"; [ "${n:-0}" -gt 0 ] && marca "$1"; }
rastro() {  # rastro <tag> <tipo> <i> <seg>
  local tag="$1"; feito "$tag" && return 0; cortou && return 1
  arg p09_censo "rastro $2 $3 $4" 40 | tee -a "$LOG"; sleep $(( $4 + 6 ))
  local f="$W/medidas/rastro_$2_$3.txt"; [ -s "$f" ] && [ "$(stat -c %Y "$f")" -gt "$(( $(date +%s) - $4 - 60 ))" ] || { log "$tag SEM MEDIDA"; return 1; }
  cp "$f" "$W/medidas/$tag.txt"; log "MEDIU $(head -1 "$f" | grep -o '[0-9]* quadros') em $tag: $(sed -n 2p "$f")"; log "  $(sed -n 3p "$f" | cut -c1-330)"; marca "$tag"; }
foto2() {   # foto2 <nome> <tipo> <i>: câmera livre a 1,2 / 1,6 / 2,0 m, de dia, até o bicho ocupar ≥ 15 % do maior lado do quadro
  local nome="$1"; feito "foto_$nome" && return 0; cortou && return 1
  for d in 1.2 1.6 2.0; do
    rs fechar_dialogo.cs 40 >/dev/null
    local r; r=$(arg p09_censo "foto2 $nome $2 $3 $d" 30); sleep 5; log "foto $nome ($d m): $r"
    local fr; fr=$(echo "$r" | grep -o "fracao=[0-9]*" | cut -d= -f2)
    [ -s "$FOTOS/$nome.png" ] && [ "${fr:-0}" -ge 15 ] && { marca "foto_$nome"; return 0; }
  done
  log "foto $nome FORA da regra depois de 3 tentativas"
}
mandado() { # mandado <prefixo>: solto na Vila (junto com o censo), subindo/parado na Escada_1461 e descendo correndo
  rastro "$1_mandado_livre" cachorro_missao 0 40
  arg p09_censo "mandado 5.5 1.5 45.5 1.2 levar" 40 | tee -a "$LOG"; rastro "$1_mandado_escada" cachorro_missao 0 14
  arg p09_censo "mandado 5.5 0.3 49.5 5" 40 | tee -a "$LOG"; rastro "$1_mandado_desce" cachorro_missao 0 6
}
gato_cao() { # gato_cao <prefixo>: gato da diária fugindo e seguindo, cão que persegue
  arg p09_censo "teste_gato" 40 | tee -a "$LOG"; sleep 3; censo "$1_gato_foge" 15 20 25
  arg p09_censo "teste_gato pegar" 40 >/dev/null; arg p09_censo "jogador $1_jog_gato 1 0 andar 10" 40 >/dev/null; censo "$1_gato_segue" 15 12 25
  arg p09_censo "teste_cao" 40 | tee -a "$LOG"; sleep 2; arg p09_censo "jogador $1_jog_cao -1 0 correr 12" 40 >/dev/null; censo "$1_cao_atras" 15 14 30
}
antes() {   # sessão 1: SEM a C e SEM a D
  pronto 36 4 5 "Vila (antes)" || return 1
  censo v5_antes_vila 15 40 90 sem_esperar; mandado v5_antes; sleep 2; censo_ok v5_antes_vila
  gato_cao v5_antes
  arg p09_censo "hora 12" 30 >/dev/null; foto2 v5_gato gato 0; foto2 v5_cao cao_rua 0; foto2 v5_galinha galinha 0
  pronto -195 0.5 -248 "margem do lago" || return 1
  arg p09_censo "hora 12" 30 >/dev/null; local r; r=$(arg p09_censo "pedra_seca 0" 60); log "pedra: $r"
  echo "$r" | grep -q "4/4 cantos" || { log "capivara NÃO ficou com as 4 patas sobre a pedra — SEM MEDIDA"; return 0; }
  sleep 3; censo v5_lago_pedra 12 20 25; foto2 v5_capivara_pedra mata_Capivara 0
}
depois() {  # sessão 2: COM a C e COM a D
  pronto 36 4 5 "Vila (depois)" || return 1
  censo v5_depois_vila 15 40 90 sem_esperar; mandado v5_depois; sleep 2; censo_ok v5_depois_vila
  gato_cao v5_depois
}

# ------------------------------------------------------------------ juiz
pior() {   # pior <arquivos...> <tipos>: "máx mín" (m) do tipo nas tabelas dos censos
  local re="${@: -1}"; local fs=("${@:1:$#-1}")
  cat "${fs[@]}" 2>/dev/null | awk -F'|' -v re="^($re) \\\\|" '$0 ~ re {gsub(/,/,"."); if(!s||$4+0>mx)mx=$4+0; if(!s||$5+0<mn)mn=$5+0; s=1} END{if(s) printf "%.3f %.3f", mx, mn}'
}
dentro() { [ -n "$1" ] && awk -v a="$1" 'BEGIN{split(a,p," "); exit !(p[1] <= 0.008 && p[2] >= -0.008)}'; }
naopior() { awk -v d="$1" -v a="$2" 'BEGIN{split(d,x," "); split(a,y," "); md=(x[1]>-x[2]?x[1]:-x[2]); ma=(y[1]>-y[2]?y[1]:-y[2]); exit !(md <= ma + 0.001)}'; }
rastro_ok() { local f="$W/medidas/$1.txt"; [ -s "$f" ] || return 2
  local p m; p=$(grep -o "o pior: -\?[0-9.,]*" "$f" | grep -o "\-\?[0-9.,]*$" | tr ',' '.'); m=$(grep -o "mín -\?[0-9.,]*" "$f" | head -1 | grep -o "\-\?[0-9.,]*$" | tr ',' '.')
  awk "BEGIN{exit !(${p:-1} <= 0.008 && ${m:--1} >= -0.008)}"; }
julgar() {
  local M="$W/medidas"
  log "POR BICHO (folga máx / mín em m) — ANTES (sem C e sem D) | DEPOIS (com C e D):"
  for t in cao_rua gato galinha cachorro_missao cao_do_dono gato_missao cao_atras; do
    log "  $t: antes $(pior "$M/v5_antes_vila.txt" "$M/v5_antes_gato_foge.txt" "$M/v5_antes_gato_segue.txt" "$M/v5_antes_cao_atras.txt" "$t") | depois $(pior "$M/v5_depois_vila.txt" "$M/v5_depois_gato_foge.txt" "$M/v5_depois_gato_segue.txt" "$M/v5_depois_cao_atras.txt" "$t")"; done
  for f in v5_antes_mandado_livre v5_antes_mandado_escada v5_antes_mandado_desce v5_depois_mandado_livre v5_depois_mandado_escada v5_depois_mandado_desce; do
    [ -s "$M/$f.txt" ] && log "  Cachorro_Mandado $f: $(sed -n 2p "$M/$f.txt")"; done
  # (a) C
  local ca cd; ca=$(pior "$M/v5_antes_gato_foge.txt" "$M/v5_antes_gato_segue.txt" "$M/v5_antes_cao_atras.txt" "gato_missao|cao_atras"); cd=$(pior "$M/v5_depois_gato_foge.txt" "$M/v5_depois_gato_segue.txt" "$M/v5_depois_cao_atras.txt" "gato_missao|cao_atras")
  JC="SEM MEDIDA"; [ -n "$ca" ] && [ -n "$cd" ] && { dentro "$cd" && naopior "$cd" "$ca" && JC=sim || JC="nao (antes $ca, depois $cd)"; }
  local gm; gm=$(pior "$M/v5_depois_gato_foge.txt" "$M/v5_depois_gato_segue.txt" "$M/v5_depois_cao_atras.txt" "gato_missao")
  awk -v a="${gm:-0 0}" 'BEGIN{split(a,p," "); exit !(p[2] <= -0.008)}' && log "  GATO DA DIÁRIA no limite/fora: $(grep -ah "no mín" "$M"/v5_depois_gato_*.txt "$M"/v5_depois_cao_atras.txt | grep -a gato_missao | head -2 | cut -c1-300)"
  # (b) D: o Cachorro_Mandado em ±8 mm nos três rastros e no censo; os outros bichos da Vila sem piorar
  JD="SEM MEDIDA"
  if [ -s "$M/v5_depois_mandado_livre.txt" ] || [ -s "$M/v5_depois_mandado_escada.txt" ]; then JD=sim
    for f in v5_depois_mandado_livre v5_depois_mandado_escada v5_depois_mandado_desce; do rastro_ok "$f"; [ $? = 1 ] && JD="nao ($f: $(sed -n 2p "$M/$f.txt" | cut -c1-120))"; done
    local mv; mv=$(pior "$M/v5_depois_vila.txt" "cachorro_missao"); [ -n "$mv" ] && ! dentro "$mv" && JD="nao (censo Vila $mv)"
    for t in cao_rua gato galinha; do local a d; a=$(pior "$M/v5_antes_vila.txt" "$t"); d=$(pior "$M/v5_depois_vila.txt" "$t")
      if [ -n "$a" ] && [ -n "$d" ] && ! naopior "$d" "$a" && ! dentro "$d"; then JD="nao ($t piorou: antes $a, depois $d)"; fi; done
  fi
  # (c) capivara sobre pedra
  JP="SEM MEDIDA"
  if [ -s "$M/v5_lago_pedra.txt" ]; then
    np=$(grep -o "SOBRE PEDRA[^:]*: .*" "$M/v5_lago_pedra.txt" | grep -o "mata_Capivara [^,]* [0-9]*" | grep -o "[0-9]*$" | head -1)
    d=$(grep -o "DENTRO DE OBJETO (colisor fechado): [0-9]*" "$M/v5_lago_pedra.txt" | grep -o "[0-9]*$")
    [ "${np:-0}" -gt 0 ] && { local cp; cp=$(pior "$M/v5_lago_pedra.txt" "mata_Capivara"); dentro "$cp" && [ "${d:-1}" = "0" ] && JP="sim ($cp, $np amostras sobre pedra)" || JP="nao ($cp dentro=$d)"; }
  fi
  local nj=0 x; for f in "$M"/v5_*.txt; do x=$(grep -o "JUNTAS fora da faixa: [0-9]*" "$f" | grep -o "[0-9]*$"); nj=$(( nj + ${x:-0} )); done
  log "JUNTAS fora da faixa (todos os censos V5): $nj"
  log "FOTOS: $(for n in v5_gato v5_cao v5_galinha v5_capivara_pedra; do feito "foto_$n" && echo -n "$n=ok " || echo -n "$n=FORA "; done)"
  log "JUIZ V5: C=$JC | D (Cachorro_Mandado)=$JD | capivara sobre pedra=$JP"
}
commit_meu() {
  ( cd "$REPO"; local P="tools/pedidos_2026-11-23/p09_animais_flutuando"
    local CAM=("$A/Scripts/Diarias/GatoMissao.cs" "$A/Scripts/Perseguicao/CaoAtras.cs" "$A/Scripts/Mundo/ApoioNoChao.cs" "$A/Scripts/Demo/Cachorro.cs" "$P/medidas" "$P/estado5" "$P/bichos_extra_aplicado.json" "$P/mandado_aplicado.json" "production/qa/evidence/pedidos_2026-11-23/p09_animais_flutuando")
    local EX=(); for c in "${CAM[@]}"; do [ -e "$c" ] || git ls-files --error-unmatch "$c" >/dev/null 2>&1 && EX+=("$c"); done
    git add -A -- "${EX[@]}" 2>/dev/null
    local Au Me; Au=$(git log -1 --format=%an); Me=$(git log -1 --format=%ae)
    if git diff --cached --quiet -- "${EX[@]}"; then log "commit: nada meu a commitar"; return 0; fi
    git -c user.name="$Au" -c user.email="$Me" commit -q -m "test(p09): vaga V5 25/11 — C antes×depois, rastro do Cachorro_Mandado (D só nele), capivara sobre pedra, fotos de câmera livre

$(grep 'JUIZ V5' "$LOG" | tail -1 | cut -c21-400)

Story: pedidos-2026-11-23 P09

Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>" -- "${EX[@]}" && log "commit (do P09): $(git log -1 --format='%h %an %s' -- "$P/medidas" | cut -c1-90)" || log "commit FALHOU" )
}

# ------------------------------------------------------------------ roteiro
[ -e "$T/.PARAR_MEMORIA" ] && { log "PARAR_MEMORIA presente — nada feito"; exit 1; }
[ -d "$T/.trava_unity" ] && [ -d "$T/.trava_codigo" ] || { log "sem as travas — nada feito"; exit 1; }
save_ok; qs; rm -f "$E/CORTOU"; T0=$(date +%s)
ensaio_inicio || exit 1
# sessão 1: ANTES — tira a C (play=False), sem a D
reiniciar || exit 1; fora_do_play || exit 1
desfaz_C || exit 1; compilar || { aplica_C; compilar; exit 1; }
for tentativa in 1 2; do rm -f "$E/CORTOU"; reiniciar || break; entrar && antes; sair; cortou || break; log "guarda cortou — tentativa $tentativa"; done
# sessão 2: DEPOIS — C de volta e D (play=False)
reiniciar || exit 1; fora_do_play || exit 1
aplica_C || exit 1; aplica_D || log "D parada"
compilar || { feito D && desfaz_D; compilar; exit 1; }
for tentativa in 1 2; do rm -f "$E/CORTOU"; reiniciar || break; entrar && depois; sair; cortou || break; log "guarda cortou — tentativa $tentativa"; done
julgar
DES_C=0; DES_D=0; case "$JC" in nao*) DES_C=1 ;; esac; case "$JD" in nao*) DES_D=1 ;; esac
case "$JC" in "SEM MEDIDA") DES_C=1 ;; esac   # código sem aprovação não fica no jogo
case "$JD" in "SEM MEDIDA") DES_D=1 ;; esac
log "decisão: desfazer C=$DES_C, desfazer D=$DES_D"
if [ "$DES_C" = 1 ] || [ "$DES_D" = 1 ]; then reiniciar && fora_do_play && { [ "$DES_C" = 1 ] && desfaz_C; [ "$DES_D" = 1 ] && feito D && desfaz_D; compilar; }; fi
save_ok; fechar_editor; qs; log "editor fechado; QualitySettings restaurado DEPOIS de fechar ($(git -C "$REPO" status --short PipaVerse-Unity63/ProjectSettings/QualitySettings.asset | wc -l) modificado)"
commit_meu
log "vaga V5: $(( ($(date +%s) - T0) / 60 )) min; estado: $(ls "$E" | tr '\n' ' ')"
