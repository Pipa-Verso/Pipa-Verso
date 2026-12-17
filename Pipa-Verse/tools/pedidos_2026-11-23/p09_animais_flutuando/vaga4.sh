#!/bin/bash
# P09 — vaga V4 (25/11, ≤ 20 min), SÓ o pedido 9 do Eduardo (bichos). Ordem do coordenador de 25/11 13:50:
#  1. LINHA DE BASE: Play na Vila SEM correção nenhuma (1 censo) — o que já era assim.
#  2. Aplica (cópia antes + desfazer próprios): A = NavMesh da Vila com Pedras_lago NÃO andáveis; B = ApoioNoChao novo (folga do CORPO
#     osso a osso no lugar de "parado só sobe" e da barriga em pé; raio na PONTA da pata; IK de 2 ossos nas patas apoiadas em degrau);
#     C = GatoMissao + CaoAtras na física única (o raio do passo do gato parte de 0,5 m, como antes).
#  3. Play de prova: Vila (regressão de cães/gatos/galinhas/cachorro da missão, cão na Escada_1462 andando e correndo, gato da diária
#     e cão que persegue) e margem do lago com a capivara LEVADA rente às Pedras_lago. Fotos de perto em 1ª pessoa a 1,2 m (até 3 tentativas
#     mais perto) com o bicho ≥ 15 % da altura/largura do quadro.
#  4. JUIZ por correção, só com os bichos dela (pessoas fora): A+B pelos bichos da Vila e pela capivara SOBRE PEDRA (±8 mm e DENTRO DE
#     OBJETO = 0); C só por gato_missao/cao_atras (±8 mm). Reprovado COM medida E pior que a linha de base → desfaz; sem medida (ex.: a
#     capivara nunca pisou em pedra) → SEM MEDIDA, não aprova nem desfaz.
set -u
T="D:/Pipa Verse/Pipa-Verse/tools"; RS="$T/ue/rs"; W="$T/pedidos_2026-11-23/p09_animais_flutuando"; REPO="D:/Pipa Verse/Pipa-Verse"
A="PipaVerse-Unity63/Assets/PipaVerse"; SAVE="$(cygpath -m "$USERPROFILE")/AppData/LocalLow/Pipa Verse/Pipa Verse/save/jogador.json"
SAVE_OK="$W/save/jogador_105859.json"; MD5_OK=5e2f9d401ff689a8586e90df1911060b
UNITY="C:/Program Files/Unity/Hub/Editor/6000.3.25f1/Editor/Unity.exe"; ELOG="$LOCALAPPDATA/Unity/Editor/Editor.log"
E="$W/estado4"; mkdir -p "$E" "$W/medidas" "$W/vaga4_antes"; LOG="$W/medidas/vaga4.log"; FOTOS="$REPO/production/qa/evidence/pedidos_2026-11-23/p09_animais_flutuando"
BICHOS='cao_rua|gato|galinha|cachorro_missao|cao_do_dono'
log() { echo "$(date '+%d/%m %H:%M:%S') $*" | tee -a "$LOG"; }
rs() { (cd "$T"; timeout $(( ${2:-60} + 40 )) bash rs.sh "$1" "${2:-60}" 2>&1 | grep -o '"result":"[^"]*"\|"error":"[^"]*"\|error CS[^"]*' | head -3); }
arg() { sed "s#@ARG@#$2#g" "$RS/$1.cs" > "$RS/p09tmp_$1.cs"; rs "p09tmp_$1.cs" "${3:-60}"; }
livre() { powershell -NoProfile -Command "[math]::Round((Get-CimInstance Win32_OperatingSystem).FreePhysicalMemory/1MB,2)" | tr ',' '.'; }
feito() { [ -e "$E/$1.ok" ]; }; marca() { date '+%d/%m %H:%M:%S' > "$E/$1.ok"; }
cortou() { [ -e "$E/CORTOU" ] || [ -e "$T/.PARAR_MEMORIA" ]; }
md5f() { md5sum < "$1" | cut -c1-32; }
qs() { git -C "$REPO" checkout -- PipaVerse-Unity63/ProjectSettings/QualitySettings.asset 2>/dev/null; }
save_ok() { [ "$(md5f "$SAVE")" = "$MD5_OK" ] || { cp "$SAVE_OK" "$SAVE"; log "save devolvido ($(md5f "$SAVE"))"; }; }

reiniciar() {
  log "editor: reiniciando (livre $(livre) GB)"
  powershell -NoProfile -Command "\$p=Get-Process Unity -ErrorAction SilentlyContinue | Where-Object MainWindowTitle -like 'PipaVerse-Unity63*' | Select-Object -First 1; if(\$p){\$id=\$p.Id; \$p.CloseMainWindow()|Out-Null; for(\$i=0;\$i -lt 60;\$i++){ if(-not (Get-Process -Id \$id -ErrorAction SilentlyContinue)){break}; Start-Sleep 2 }}; Start-Process -FilePath '$UNITY' -ArgumentList '-projectPath','\"$REPO/PipaVerse-Unity63\"','-force-d3d11'" >/dev/null
  for i in $(seq 1 40); do sleep 6; rs so_play.cs 20 | grep -q "play=False compilando=False" && { log "editor pronto"; return 0; }; done
  log "editor NÃO respondeu"; return 1
}
vigia_liga() { rm -f "$E/VIGIA_FIM"; ( while [ ! -e "$E/VIGIA_FIM" ]; do l=$(livre); if awk "BEGIN{exit !($l < 6.5)}"; then
      echo "$(date '+%H:%M:%S') livre $l GB < 6,5" >> "$E/CORTOU"; (cd "$T"; timeout 60 bash rs.sh parar_play.cs 30 >/dev/null 2>&1); break; fi; sleep 5; done ) & VIGIA=$!; }
vigia_desliga() { touch "$E/VIGIA_FIM"; wait "${VIGIA:-0}" 2>/dev/null; rm -f "$E/VIGIA_FIM"; }
sair() { vigia_desliga; rs parar_play.cs 30 >/dev/null; sleep 10; save_ok; qs; }

# ------------------------------------------------------------------ correções (fora do Play)
aplica_A() { feito A && return 0; cp "$REPO/$A/Resources/NavMeshBairros/Vila.asset" "$W/vaga4_antes/Vila.asset"
  arg p09_nav_vila "rodada Vila" 400 | tee -a "$LOG" | grep -q "pedras do lago" && [ "$(md5f "$REPO/$A/Resources/NavMeshBairros/Vila.asset")" != "$(md5f "$W/vaga4_antes/Vila.asset")" ] && { marca A; log "A aplicada"; } || { log "A NÃO aplicada"; return 1; }; }
desfaz_A() { cp "$W/vaga4_antes/Vila.asset" "$REPO/$A/Resources/NavMeshBairros/Vila.asset"; rm -f "$E/A.ok"; log "A DESFEITA"; }
aplica_B() { feito B && return 0; cp "$REPO/$A/Scripts/Mundo/ApoioNoChao.cs" "$W/vaga4_antes/ApoioNoChao.cs"
  (cd "$W"; python -I aplicar_volta2.py) | tee -a "$LOG" | grep -q "gravado" && { marca B; log "B aplicada"; } || { log "B NÃO aplicada (âncora/md5): parada, avisar"; return 1; }; }
desfaz_B() { cp "$W/vaga4_antes/ApoioNoChao.cs" "$REPO/$A/Scripts/Mundo/ApoioNoChao.cs"; rm -f "$E/B.ok"; log "B DESFEITA"; }
aplica_C() { feito C && return 0
  (cd "$W"; python -I aplicar_bichos_extra.py) | tee -a "$LOG" | grep -q "gravado" && { marca C; log "C aplicada"; } || { log "C NÃO aplicada (âncora/md5): parada, avisar"; return 1; }; }
desfaz_C() { (cd "$W"; python -I aplicar_bichos_extra.py --desfazer) | tee -a "$LOG"; rm -f "$E/C.ok"; log "C DESFEITA"; }
compilar() { rs p09_refresh.cs 150 >/dev/null; sleep 50; for i in $(seq 1 20); do rs so_play.cs 20 | grep -q "compilando=False" && break; sleep 5; done
  local n; n=$(grep -c "error CS" "$ELOG"); log "compilado: error CS = $n"; [ "$n" = "0" ]; }
ensaio_inicio() {
  local X; X="$(python -I -c 'import tempfile;print(tempfile.gettempdir().replace(chr(92),"/"))')/p09_vaga4_$(date +%H%M%S)"; mkdir -p "$X"
  cp -r "$REPO/$A/Scripts" "$X/"; OK_B=1; OK_C=1
  (cd "$W"; python -I aplicar_volta2.py --fonte "$X/Scripts" --copia "$X/b") | tee -a "$LOG" | grep -q "FALHA" && OK_B=0
  (cd "$W"; python -I aplicar_bichos_extra.py --fonte "$X/Scripts" --copia "$X/c") | tee -a "$LOG" | grep -q "FALHA" && OK_C=0
  git -C "$REPO" checkout -- tools/pedidos_2026-11-23/p09_animais_flutuando/novo/Scripts/Diarias tools/pedidos_2026-11-23/p09_animais_flutuando/novo/Scripts/Perseguicao 2>/dev/null
  [ -d "$X/b" ] && cp -r "$X/b/." "$X/Scripts/"; [ -d "$X/c" ] && cp -r "$X/c/." "$X/Scripts/"
  local r; r=$(cd "$W"; timeout 600 python -I compilar_seco.py --fonte "$X/Scripts" 2>&1 | grep -a "csc sa" | tr -cd "[:print:]"); log "ensaio a seco: $r (B=$OK_B C=$OK_C)"
  echo "$r" | grep -q "erros 0" || { log "ABORTA: compilação a seco com erro contra o disco de agora — nada aplicado"; return 1; }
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
  rs fechar_dialogo.cs 40 >/dev/null; rs db_modo_livre.cs 40 >/dev/null; sleep 3; rs db_modo_livre.cs 40 >/dev/null   # ANTES do teleporte (o IniciarLivre reposiciona)
}
pronto() {   # pronto <x y z> <nome>: teleporta (de novo, se o jogador não estiver a ≤ 5 m do alvo) e espera o setor (≤ 150 s)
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
censo() {   # censo <tag> <hora> <seg> [raio]
  local tag="$1"; feito "$tag" && return 0; cortou && return 1
  rs fechar_dialogo.cs 40 >/dev/null; arg p09_censo "hora $2" 30 >/dev/null; sleep 4
  arg p09_censo "medir $tag $3 ${4:-90}" 30 >/dev/null; sleep $(( $3 + 6 ))
  local f="$W/medidas/$tag.txt"; grep -q "FIM" "$f" 2>/dev/null || { log "$tag SEM MEDIDA"; return 1; }
  local n; n=$(grep -o "TOTAL seres [0-9]*" "$f" | grep -o "[0-9]*$"); log "MEDIU $n seres em $tag"; [ "${n:-0}" -gt 0 ] && marca "$tag"
}
seguir() { local tag="$1"; shift; feito "$tag" && return 0; cortou && return 1
  arg p09_censo "seguir $*" 40 >/dev/null; sleep $(( $3 + 8 ))
  local f="$W/medidas/seguir_$1_$2.txt"; [ -s "$f" ] || { log "$tag SEM MEDIDA"; return 1; }
  cp "$f" "$W/medidas/$tag.txt"; log "MEDIU $(head -1 "$f" | grep -o '[0-9]* quadros') em $tag: $(sed -n 2p "$f")"; marca "$tag"; }
foto() {    # foto <nome> <tipo> <i>: 1ª pessoa, jogador a 1,2 / 0,9 / 0,7 m do bicho até ele ocupar ≥ 15 % da altura/largura do quadro
  local nome="$1"; feito "foto_$nome" && return 0; cortou && return 1
  for d in 1.2 0.9 0.7; do
    rs fechar_dialogo.cs 40 >/dev/null; arg p09_censo "olhar $2 $3 $d 10 0" 40 >/dev/null; sleep 4
    local r; r=$(arg p09_censo "foto $nome $2 $3" 30); sleep 5; log "foto $nome ($d m): $r"
    local fr; fr=$(echo "$r" | grep -o "fracao=[0-9]*" | cut -d= -f2)
    [ -s "$FOTOS/$nome.png" ] && [ "${fr:-0}" -ge 15 ] && { marca "foto_$nome"; return 0; }
  done
  log "foto $nome FORA da regra depois de 3 tentativas"
}

base() {   # 1. linha de base, sem correção
  feito base && return 0
  pronto 36 4 5 "Vila (base)" || return 1
  censo v4_base_vila 15 40 && marca base
}
prova() {  # 3. prova com A+B+C
  pronto 36 4 5 "Vila" || return 1
  censo v4_vila 15 40
  seguir v4_cao_escada_anda cao_rua 0 12 -2.7 5.5 9.1 Passeio 1.2; seguir v4_cao_escada_corre cao_rua 0 12 -2.7 5.5 9.1 Corrida 4
  # Cachorro_Mandado na Escada_1461 (degraus de z≈47,2/y 0,3 até z≈43,6/y 2,8): sobe andando e PARA no meio (parado/cansado); depois desce correndo
  arg p09_censo "mandado 5.5 1.5 45.5 1.2 levar" 40 | tee -a "$LOG"; sleep 9; censo v4_mandado_parado 15 15
  arg p09_censo "mandado 5.5 0.3 49.5 5" 40 | tee -a "$LOG"; seguir v4_mandado_corre cachorro_missao 0 6
  if feito C; then
    arg p09_censo "teste_gato" 40 | tee -a "$LOG"; sleep 3; censo v4_gato_foge 15 20 25
    arg p09_censo "teste_gato pegar" 40 >/dev/null; arg p09_censo "jogador v4_jog_gato 1 0 andar 10" 40 >/dev/null; censo v4_gato_segue 15 12 25
    arg p09_censo "teste_cao" 40 | tee -a "$LOG"; sleep 2; arg p09_censo "jogador v4_jog_cao -1 0 correr 12" 40 >/dev/null; censo v4_cao_atras 15 14 30
  fi
  foto v4_cao_perto cao_rua 0; foto v4_gato_perto gato 0; foto v4_galinha_perto galinha 0
  pronto -195 0.5 -248 "margem do lago" || return 1
  arg p09_censo "pedra 0 -199 0 -250 -190 -246" 40 | tee -a "$LOG"; sleep 2
  censo v4_lago_pedra 18.5 40 25
  foto v4_capivara_pedra mata_Capivara 0
}

# ------------------------------------------------------------------ juiz (só os bichos de cada correção; pessoas fora)
fora() {   # fora <arquivo> <regex de tipos>: 0 se todos os tipos ficaram em ±8 mm; imprime o pior
  awk -F'|' -v re="^($2) \\\\|" '$0 ~ re {gsub(/,/,"."); mx=$4+0; mn=$5+0; t=$1; if(mx>0.008||mn<-0.008){ printf "%s máx %.3f mín %.3f; ", t, mx, mn; r=1 } } END{exit r}' "$1"
}
julgar() {
  local vb="?" va="?" esc="?" ped="?" cc="?" w
  [ -s "$W/medidas/v4_base_vila.txt" ] && { w=$(fora "$W/medidas/v4_base_vila.txt" "$BICHOS") && vb=sim || vb="nao ($w)"; }
  [ -s "$W/medidas/v4_vila.txt" ] && { w=$(fora "$W/medidas/v4_vila.txt" "$BICHOS") && va=sim || va="nao ($w)"; }
  for f in v4_cao_escada_anda v4_cao_escada_corre; do [ -s "$W/medidas/$f.txt" ] || continue
    p=$(grep -o "o pior: -\?[0-9.,]*" "$W/medidas/$f.txt" | grep -o "\-\?[0-9.,]*$" | tr ',' '.'); m=$(grep -o "mín -\?[0-9.,]*" "$W/medidas/$f.txt" | head -1 | grep -o "\-\?[0-9.,]*$" | tr ',' '.')
    awk "BEGIN{exit !(${p:-1} <= 0.008 && ${m:--1} >= -0.008)}" && esc=${esc/\?/sim} || esc="nao (passada $p, mín $m)"; done
  if [ -s "$W/medidas/v4_lago_pedra.txt" ]; then
    np=$(grep -o "SOBRE PEDRA[^:]*: .*" "$W/medidas/v4_lago_pedra.txt" | grep -o "mata_Capivara [^,]* [0-9]*" | grep -o "[0-9]*$" | head -1)
    d=$(grep -o "DENTRO DE OBJETO (colisor fechado): [0-9]*" "$W/medidas/v4_lago_pedra.txt" | grep -o "[0-9]*$")
    if [ "${np:-0}" -gt 0 ]; then w=$(fora "$W/medidas/v4_lago_pedra.txt" "mata_Capivara") && [ "${d:-1}" = "0" ] && ped=sim || ped="nao ($w dentro=$d)"
    else ped="SEM MEDIDA (a capivara não pisou em pedra)"; fi
  fi
  for f in v4_gato_foge v4_gato_segue v4_cao_atras; do [ -s "$W/medidas/$f.txt" ] || continue
    w=$(fora "$W/medidas/$f.txt" "gato_missao|cao_atras") && cc=${cc/\?/sim} || cc="nao ($w)"; done
  # JUNTAS (biomecânica do IK da B): soma das amostras do censo e dos quadros do ApoioNoChao fora da faixa, em todos os censos com a B
  local nj=0 x
  for f in v4_vila v4_gato_foge v4_gato_segue v4_cao_atras v4_lago_pedra; do [ -s "$W/medidas/$f.txt" ] || continue
    x=$(grep -o "JUNTAS fora da faixa: [0-9]*" "$W/medidas/$f.txt" | grep -o "[0-9]*$"); nj=$(( nj + ${x:-0} ))
    x=$(grep -o "quadros com junta fora (ApoioNoChao): [0-9]*" "$W/medidas/$f.txt" | grep -o "[0-9]*$"); nj=$(( nj + ${x:-0} )); done
  log "JUNTAS fora da faixa: $nj"
  # GALINHAS (juiz próprio: só galinhas, ±8 mm, nenhuma enterrada além de 8 mm) e CACHORRO_MANDADO na escada (só ele: ±8 mm, 0 dentro)
  local gal="?" man="?"
  for f in v4_vila v4_gato_foge v4_gato_segue v4_cao_atras; do [ -s "$W/medidas/$f.txt" ] || continue
    grep -q "^galinha |" "$W/medidas/$f.txt" || continue
    w=$(fora "$W/medidas/$f.txt" "galinha") && gal=${gal/\?/sim} || gal="nao ($w)"; done
  if [ -s "$W/medidas/v4_mandado_parado.txt" ] && grep -q "^cachorro_missao |" "$W/medidas/v4_mandado_parado.txt"; then
    w=$(fora "$W/medidas/v4_mandado_parado.txt" "cachorro_missao") && man=sim || man="nao parado ($w)"
    sed -n "/DENTRO DE OBJETO/,/MAIS ENTERRADOS/p" "$W/medidas/v4_mandado_parado.txt" | grep -v "MAIS ENTERRADOS" | grep -q "cachorro_missao" && man="nao (vértice DENTRO do degrau)"
  fi
  if [ -s "$W/medidas/v4_mandado_corre.txt" ]; then
    p=$(grep -o "o pior: -\?[0-9.,]*" "$W/medidas/v4_mandado_corre.txt" | grep -o "\-\?[0-9.,]*$" | tr ',' '.'); m=$(grep -o "mín -\?[0-9.,]*" "$W/medidas/v4_mandado_corre.txt" | head -1 | grep -o "\-\?[0-9.,]*$" | tr ',' '.')
    awk "BEGIN{exit !(${p:-1} <= 0.008 && ${m:--1} >= -0.008)}" || man="nao correndo (passada $p, mín $m)"
  fi
  log "JUIZ galinhas=$gal | Cachorro_Mandado na escada=$man"
  # POR BICHO: linha de base (sem correção) × depois (com A+B+C), máx/mín de cada tipo — vai para o relatório
  if [ -s "$W/medidas/v4_base_vila.txt" ] || [ -s "$W/medidas/v4_vila.txt" ]; then
    log "POR BICHO (folga máx / mín em m) — antes (linha de base) | depois:"
    for t in cao_rua gato galinha cachorro_missao cao_do_dono gato_missao cao_atras mata_Capivara; do
      an=$(grep -h "^$t |" "$W/medidas/v4_base_vila.txt" 2>/dev/null | awk -F'|' '{print $4"/"$5}' | head -1)
      de=$(cat "$W/medidas/v4_vila.txt" "$W/medidas/v4_gato_foge.txt" "$W/medidas/v4_cao_atras.txt" "$W/medidas/v4_lago_pedra.txt" "$W/medidas/v4_mandado_parado.txt" 2>/dev/null | grep "^$t |" | awk -F'|' '{print $4"/"$5}' | tr '
' ' ')
      [ -n "$an$de" ] && log "  $t: antes ${an:-sem medida} | depois ${de:-sem medida}"
    done
  fi
  log "JUIZ: base Vila=$vb | Vila com A+B=$va | cão na escada=$esc | capivara sobre pedra=$ped | C (gato diária/cão que persegue)=$cc"
  DES_AB=0; DES_C=0
  case "$va" in nao*) case "$vb" in sim) DES_AB=1 ;; esac ;; esac     # pior que a base → desfaz
  case "$ped" in nao*) DES_AB=1 ;; esac
  case "$esc" in nao*) case "$vb" in sim) DES_AB=1 ;; esac ;; esac
  [ "$nj" -gt 0 ] && DES_AB=1   # junta fora da faixa = B reprovada COM medida (desfaz)
  case "$gal" in nao*) DES_AB=1 ;; esac   # galinhas e cachorro: a correção é a MESMA B (física única de todos os bichos): reprovou com medida → desfaz
  case "$man" in nao*) DES_AB=1 ;; esac
  case "$cc" in nao*) DES_C=1 ;; esac
  log "decisão: desfazer A+B=$DES_AB, desfazer C=$DES_C (sem medida = fica e não aprova)"
}
commit_meu() {
  ( cd "$REPO"; Au=$(git log -1 --format=%an); Me=$(git log -1 --format=%ae)
    git -c user.name="$Au" -c user.email="$Me" commit -q -m "test(p09): vaga V4 25/11 — linha de base, A/B/C medidas e julgadas por bicho ($(grep 'JUIZ' "$LOG" | tail -1 | cut -c21-200))

Story: pedidos-2026-11-23 P09

Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>" -- "$A/Resources/NavMeshBairros/Vila.asset" "$A/Scripts/Mundo/ApoioNoChao.cs" "$A/Scripts/Diarias/GatoMissao.cs" "$A/Scripts/Perseguicao/CaoAtras.cs" tools/pedidos_2026-11-23/p09_animais_flutuando/medidas tools/pedidos_2026-11-23/p09_animais_flutuando/estado4 tools/pedidos_2026-11-23/p09_animais_flutuando/vaga4_antes production/qa/evidence/pedidos_2026-11-23/p09_animais_flutuando 2>&1 | tail -2
    log "commit (do P09): $(git log -1 --format='%h %s' | cut -c1-80)" )
}

# ------------------------------------------------------------------ roteiro
[ -e "$T/.PARAR_MEMORIA" ] && { log "PARAR_MEMORIA presente — nada feito"; exit 1; }
[ -d "$T/.trava_unity" ] || { log "sem tools/.trava_unity — nada feito"; exit 1; }
save_ok; qs; rm -f "$E/CORTOU"; T0=$(date +%s)
ensaio_inicio || exit 1
if ! feito base; then reiniciar || exit 1; entrar && base; sair; fi
reiniciar || exit 1
rs so_play.cs 20 | grep -q "play=False" || { log "ABORTA: o editor não está fora do Play antes de gravar em Assets"; exit 1; }
aplica_A || exit 1
[ "$OK_B" = 1 ] && { aplica_B || { desfaz_A; exit 1; }; } || log "B parada"
[ "$OK_C" = 1 ] && aplica_C || log "C parada"
compilar || { feito C && desfaz_C; feito B && desfaz_B; desfaz_A; compilar; exit 1; }
for tentativa in 1 2; do
  rm -f "$E/CORTOU"; reiniciar || break; entrar && prova; sair
  cortou || break; log "guarda cortou ($(cat "$E/CORTOU")) — tentativa $tentativa"
done
julgar
if [ "$DES_AB" = 1 ] || [ "$DES_C" = 1 ]; then reiniciar && rs so_play.cs 20 | grep -q "play=False" && { [ "$DES_AB" = 1 ] && { desfaz_B; desfaz_A; }; [ "$DES_C" = 1 ] && desfaz_C; compilar; }; fi
save_ok; qs; commit_meu
log "vaga V4: $(( ($(date +%s) - T0) / 60 )) min; estado: $(ls "$E" | tr '\n' ' ')"
