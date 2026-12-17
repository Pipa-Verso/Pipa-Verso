#!/bin/bash
# P09 — vaga de 25/11 (≤ 28 min de relógio: a rodada + o S7), SÓ o pedido 9 do Eduardo: bichos parados/flutuando, física única dos bichos.
# Aplica (cada correção fica ou se desfaz sozinha, com cópia antes):
#   A. NavMesh da Vila refeito no modo leve com as Pedras_lago NÃO andáveis (capivara × pedra)            [fora do Play]
#   B. ApoioNoChao novo: baixar o corpo nunca põe a barriga dentro do que está embaixo dele (pedra/degrau) [fora do Play]
# Prova num Play só (editor recém-aberto), dois lugares da Vila:
#   V. centro da Vila (36; 4; 5): regressão de cães, gatos e galinhas (patas ±8 mm, andando com animação) + cão na Escada_1462
#      (seguir andando e correndo: mínimo por passada de 0,5 s ≤ 8 mm) + fotos de perto
#   L. margem do lago junto às pedras (−195; 0,5; −248), 18h30: capivaras × pedra (DENTRO DE OBJETO = 0, contato ≤ 8 mm) + foto
# Pessoas, jogador, skate, bike e trânsito: FORA desta vaga (ordem de 25/11).
# Uso: bash vaga3.sh            (retoma do que já está em estado3/)
set -u
T="D:/Pipa Verse/Pipa-Verse/tools"; RS="$T/ue/rs"; W="$T/pedidos_2026-11-23/p09_animais_flutuando"; REPO="D:/Pipa Verse/Pipa-Verse"
A="PipaVerse-Unity63/Assets/PipaVerse"; SAVE="$(cygpath -m "$USERPROFILE")/AppData/LocalLow/Pipa Verse/Pipa Verse/save/jogador.json"
SAVE_OK="$W/save/jogador_105859.json"; MD5_OK=5e2f9d401ff689a8586e90df1911060b
UNITY="C:/Program Files/Unity/Hub/Editor/6000.3.25f1/Editor/Unity.exe"; ELOG="$LOCALAPPDATA/Unity/Editor/Editor.log"
E="$W/estado3"; mkdir -p "$E" "$W/medidas" "$W/vaga3_antes"; LOG="$W/medidas/vaga3.log"; FOTOS="$REPO/production/qa/evidence/pedidos_2026-11-23/p09_animais_flutuando"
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

# ------------------------------------------------------------------ correções (fora do Play), cada uma com cópia e desfazer
aplica_A() {   # NavMesh da Vila leve, Pedras_lago fora
  feito A && return 0
  cp "$REPO/$A/Resources/NavMeshBairros/Vila.asset" "$W/vaga3_antes/Vila.asset"
  arg p09_nav_vila "rodada Vila" 400 | tee -a "$LOG"
  grep -q "pedras do lago" "$LOG" && [ "$(md5f "$REPO/$A/Resources/NavMeshBairros/Vila.asset")" != "$(md5f "$W/vaga3_antes/Vila.asset")" ] && { marca A; log "A aplicada"; } || { log "A NÃO aplicada"; return 1; }
}
desfaz_A() { cp "$W/vaga3_antes/Vila.asset" "$REPO/$A/Resources/NavMeshBairros/Vila.asset"; rm -f "$E/A.ok"; log "A DESFEITA (NavMesh da Vila de volta)"; }
aplica_B() {
  feito B && return 0
  cp "$REPO/$A/Scripts/Mundo/ApoioNoChao.cs" "$W/vaga3_antes/ApoioNoChao.cs"
  (cd "$W"; python -I aplicar_volta2.py) | tee -a "$LOG"
  [ "$(md5f "$REPO/$A/Scripts/Mundo/ApoioNoChao.cs")" != "$(md5f "$W/vaga3_antes/ApoioNoChao.cs")" ] && { marca B; log "B aplicada"; } || { log "B NÃO aplicada"; return 1; }
}
desfaz_B() { cp "$W/vaga3_antes/ApoioNoChao.cs" "$REPO/$A/Scripts/Mundo/ApoioNoChao.cs"; rm -f "$E/B.ok"; log "B DESFEITA (ApoioNoChao de volta)"; }
aplica_C() {   # GatoMissao + CaoAtras na física única (aplicar_bichos_extra.py, com cópia e md5 da fonte)
  feito C && return 0
  (cd "$W"; python -I aplicar_bichos_extra.py) | tee -a "$LOG" | grep -q "gravado\|já aplicado" && { marca C; log "C aplicada"; } || { log "C NÃO aplicada (âncora/md5 não casou: item parado, avisar o coordenador)"; return 1; }
}
desfaz_C() { (cd "$W"; python -I aplicar_bichos_extra.py --desfazer) | tee -a "$LOG"; rm -f "$E/C.ok"; log "C DESFEITA"; }
ensaio_inicio() {   # ordem 25/11: no começo da vaga, compilação a seco contra o disco DESTE momento + âncoras; o que não casa fica parado
  local X; X="$(python -I -c 'import tempfile;print(tempfile.gettempdir().replace(chr(92),"/"))')/p09_vaga3_$(date +%H%M%S)"; mkdir -p "$X"
  cp -r "$REPO/$A/Scripts" "$X/"; OK_B=1; OK_C=1
  (cd "$W"; python -I aplicar_volta2.py --fonte "$X/Scripts" --copia "$X/b") | tee -a "$LOG" | grep -q "FALHA" && OK_B=0
  (cd "$W"; python -I aplicar_bichos_extra.py --fonte "$X/Scripts" --copia "$X/c") | tee -a "$LOG" | grep -q "FALHA" && OK_C=0
  [ -d "$X/b" ] && cp -r "$X/b/." "$X/Scripts/"; [ -d "$X/c" ] && cp -r "$X/c/." "$X/Scripts/"
  local r; r=$(cd "$W"; timeout 600 python -I compilar_seco.py --fonte "$X/Scripts" 2>&1 | grep -a "csc sa" | tr -cd "[:print:]"); log "ensaio a seco: $r (B=$OK_B C=$OK_C)"
  echo "$r" | grep -q "erros 0" || { log "ABORTA: compilação a seco com erro contra o disco de agora — nada aplicado"; return 1; }
}
compilar() { rs p09_refresh.cs 150 >/dev/null; sleep 50; for i in $(seq 1 20); do rs so_play.cs 20 | grep -q "compilando=False" && break; sleep 5; done
  local n; n=$(grep -c "error CS" "$ELOG"); log "compilado: error CS = $n"; [ "$n" = "0" ]; }

# ------------------------------------------------------------------ Play
entrar() {
  local l; l=$(livre); awk "BEGIN{exit !($l >= 9)}" || { log "ABORTA: livre $l GB < 9 com o editor aberto (regra de 25/11)"; return 1; }
  vigia_liga
  rs sem_gravar.cs 30 >/dev/null; rs play_on.cs 30 >/dev/null; sleep 25
  for i in $(seq 1 20); do rs so_play.cs 20 | grep -q "play=True" && break; sleep 5; cortou && return 1; done
  grep -a "\[Cidade\]" "$ELOG" | tail -1 | tee -a "$LOG" | grep -q "derivados em dia" || { log "ABORTA: o Editor.log não diz 'derivados em dia' (a cidade não vem em pedaços)"; return 1; }
  rs fundo_on.cs 30 >/dev/null
  for i in $(seq 1 30); do rs db_entrar_cidade.cs 40 | grep -q "jogo=True" && break; sleep 8; cortou && return 1; done
  sleep 10; rs continuar_sem_gravar.cs 40 >/dev/null; sleep 15
}
pronto() {   # pronto <x y z> <nome>: teleporta e espera o setor (chão por raio até 150 s, tela de carga fora); diálogo fechado, modo livre
  arg p09_censo "tp $1 $2 $3" 40 >/dev/null; local t0=$(date +%s) r=""
  while [ $(( $(date +%s) - t0 )) -lt 150 ]; do
    rs fechar_dialogo.cs 40 >/dev/null; rs db_modo_livre.cs 40 >/dev/null
    r=$(arg p09_censo "pronto" 40); echo "$r" | grep -q "pronto=1" && { log "$4 pronto em $(( $(date +%s) - t0 )) s: $r"; return 0; }
    cortou && return 1; sleep 8
  done
  log "ABORTA $4: setor não ficou pronto em 150 s ($r)"; return 1
}
conferencia60() {   # nos primeiros 60 s do lugar: tem bicho medido? senão aborta com motivo
  local r; r=$(arg p09_censo "pronto" 40); local n; n=$(echo "$r" | grep -o "bichos90m=[0-9]*" | cut -d= -f2)
  [ "${n:-0}" -gt 0 ] || { log "ABORTA conferência 60 s em $1: nenhum bicho a 90 m ($r)"; return 1; }
}
censo() {   # censo <tag> <hora> <seg>: grava e diz MEDIU n
  local tag="$1"; feito "$tag" && return 0; cortou && return 1
  rs fechar_dialogo.cs 40 >/dev/null; arg p09_censo "hora $2" 30 >/dev/null; sleep 4
  arg p09_censo "medir $tag $3 90" 30 >/dev/null; sleep $(( $3 + 6 ))
  local f="$W/medidas/$tag.txt"; grep -q "FIM" "$f" 2>/dev/null || { log "$tag SEM MEDIDA"; return 1; }
  local n; n=$(grep -o "TOTAL seres [0-9]*" "$f" | grep -o "[0-9]*$"); log "MEDIU $n seres em $tag"; [ "${n:-0}" -gt 0 ] && marca "$tag"
}
seguir() {  # seguir <tag> <tipo> <i> <seg> <x y z clipe vel>
  local tag="$1"; shift; feito "$tag" && return 0; cortou && return 1
  arg p09_censo "seguir $*" 40 >/dev/null; sleep $(( $3 + 8 ))
  local f="$W/medidas/seguir_$1_$2.txt"; [ -s "$f" ] || { log "$tag SEM MEDIDA"; return 1; }
  cp "$f" "$W/medidas/$tag.txt"; log "MEDIU $(head -1 "$f" | grep -o '[0-9]* quadros') em $tag: $(sed -n 2p "$f")"; marca "$tag"
}
foto() {    # foto <nome> <tipo> <i> <dist 2-4 m>: bicho ≥ 15% do quadro
  local nome="$1"; feito "foto_$nome" && return 0; cortou && return 1
  rs fechar_dialogo.cs 40 >/dev/null; arg p09_censo "olhar $2 $3 $4 12 1.4" 40 >/dev/null; sleep 5
  local r; r=$(arg p09_censo "foto $nome $2 $3" 30); sleep 6; log "foto $nome: $r"
  local fr; fr=$(echo "$r" | grep -o "fracao=[0-9]*" | cut -d= -f2)
  [ -s "$FOTOS/$nome.png" ] && [ "${fr:-0}" -ge 15 ] && marca "foto_$nome" || log "foto $nome FORA da regra (fração ${fr:-?}%): refazer mais perto"
}
corpo() {
  pronto 36 4 5 "Vila" || return 1; conferencia60 Vila || return 1
  censo v3_vila_a 15 40; censo v3_vila_b 15 40
  seguir v3_cao_escada_anda cao_rua 0 12 -2.7 5.5 9.1 Passeio 1.2; seguir v3_cao_escada_corre cao_rua 0 12 -2.7 5.5 9.1 Corrida 4
  foto v3_cao_perto cao_rua 0 2.5; foto v3_gato_perto gato 0 2.2; foto v3_galinha_perto galinha 0 2.0
  if feito C; then   # S7: gato da diária e cão que persegue (±8 mm), no mesmo Play
    arg p09_censo "tp 36 4 5" 40 >/dev/null; sleep 6
    arg p09_censo "teste_gato" 40 | tee -a "$LOG"; sleep 3; censo v3_gato_foge 15 20
    arg p09_censo "teste_gato pegar" 40 | tee -a "$LOG"; arg p09_censo "jogador v3_jog_gato 1 0 andar 10" 40 >/dev/null; censo v3_gato_segue 15 12
    arg p09_censo "teste_cao" 40 | tee -a "$LOG"; sleep 2; arg p09_censo "jogador v3_jog_cao -1 0 correr 12" 40 >/dev/null; censo v3_cao_atras 15 14
    foto v3_gato_missao gato_missao 0 2.5; foto v3_cao_atras cao_atras 0 3
  fi
  pronto -195 0.5 -248 "margem do lago" || return 1; conferencia60 lago || return 1
  censo v3_lago_pedras_a 18.5 40; censo v3_lago_pedras_b 18.5 40
  foto v3_capivara_pedras mata_Capivara 0 3
}

# ------------------------------------------------------------------ veredito por item (sem medida: não aprova nem desfaz)
julgar() {
  local ok_bichos="?" ok_pedra="?" ok_escada="?"
  for f in v3_vila_a v3_vila_b; do [ -s "$W/medidas/$f.txt" ] || continue
    awk -F'|' '/^(cao_rua|gato|galinha|cachorro_missao|cao_do_dono) \|/{gsub(/,/,".");mx=$4+0;mn=$5+0; if(mx>0.008||mn<-0.008) r=1} END{exit r}' "$W/medidas/$f.txt" && ok_bichos=${ok_bichos/\?/sim} || ok_bichos=nao; done
  for f in v3_lago_pedras_a v3_lago_pedras_b; do [ -s "$W/medidas/$f.txt" ] || continue
    d=$(grep -o "DENTRO DE OBJETO (colisor fechado): [0-9]*" "$W/medidas/$f.txt" | grep -o "[0-9]*$")
    awk -F'|' '/^mata_/{gsub(/,/,".");mx=$4+0;mn=$5+0; if(mx>0.008||mn<-0.001) r=1} END{exit r}' "$W/medidas/$f.txt" && [ "${d:-1}" = "0" ] && ok_pedra=${ok_pedra/\?/sim} || ok_pedra=nao; done
  for f in v3_cao_escada_anda v3_cao_escada_corre; do [ -s "$W/medidas/$f.txt" ] || continue
    p=$(grep -o "o pior: -\?[0-9.,]*" "$W/medidas/$f.txt" | grep -o "\-\?[0-9.,]*$" | tr ',' '.')
    awk "BEGIN{exit !(${p:-1} <= 0.008)}" && ok_escada=${ok_escada/\?/sim} || ok_escada=nao; done
  local ok_extra="?"
  for f in v3_gato_foge v3_gato_segue v3_cao_atras; do [ -s "$W/medidas/$f.txt" ] || continue
    awk -F'|' '/^(gato_missao|cao_atras) \|/{gsub(/,/,".");mx=$4+0;mn=$5+0; if(mx>0.008||mn<-0.008) r=1} END{exit r}' "$W/medidas/$f.txt" && ok_extra=${ok_extra/\?/sim} || ok_extra=nao; done
  [ "$ok_extra" = "nao" ] && DESFAZER_C=1
  log "VEREDITO: gato da diária/cão que persegue=$ok_extra"
  log "VEREDITO: regressão cães/gatos/galinhas=$ok_bichos | capivara×pedra=$ok_pedra | cão na escada=$ok_escada (? = sem medida: não aprova nem desfaz)"
  # A (NavMesh) e B (barriga) só ficam se a pedra passou; reprovado COM medida → desfaz; sem medida → fica como está e avisa
  if [ "$ok_pedra" = "nao" ]; then log "pedra reprovada COM medida: desfazendo A e B"; DESFAZER=1; fi
}

commit_meu() {
  ( cd "$REPO"; Au=$(git log -1 --format=%an); Me=$(git log -1 --format=%ae)
    git -c user.name="$Au" -c user.email="$Me" commit -q -F - -- "$A/Resources/NavMeshBairros/Vila.asset" "$A/Scripts/Mundo/ApoioNoChao.cs" "$A/Scripts/Diarias/GatoMissao.cs" "$A/Scripts/Perseguicao/CaoAtras.cs" tools/pedidos_2026-11-23/p09_animais_flutuando/bichos_extra_aplicado.json tools/pedidos_2026-11-23/p09_animais_flutuando/medidas tools/pedidos_2026-11-23/p09_animais_flutuando/estado3 production/qa/evidence/pedidos_2026-11-23/p09_animais_flutuando 2>&1 <<EOF | tail -1
test(p09): vaga 25/11 — bichos: regressão, capivara × pedra, cão na escada ($(tail -1 "$LOG" | cut -c1-120))

Story: pedidos-2026-11-23 P09

Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>
EOF
    log "commit $(git log -1 --format=%h)" )
}

# ------------------------------------------------------------------ roteiro
[ -e "$T/.PARAR_MEMORIA" ] && { log "PARAR_MEMORIA presente — nada feito"; exit 1; }
[ -d "$T/.trava_unity" ] || { log "sem tools/.trava_unity — nada feito"; exit 1; }
save_ok; qs; rm -f "$E/CORTOU"; DESFAZER=0; T0=$(date +%s)
DESFAZER_C=0
ensaio_inicio || exit 1
reiniciar || exit 1
aplica_A || exit 1
[ "$OK_B" = 1 ] && { aplica_B || { desfaz_A; exit 1; }; } || log "B parada (âncora não casou) — avisar o coordenador"
[ "$OK_C" = 1 ] && aplica_C || log "C parada — avisar o coordenador"
compilar || { feito C && desfaz_C; feito B && desfaz_B; desfaz_A; compilar; exit 1; }
reiniciar || exit 1                              # editor recém-aberto para o Play
for tentativa in 1 2; do                          # 1 nova tentativa se a guarda cortar
  rm -f "$E/CORTOU"; entrar && corpo; vigia_desliga; rs parar_play.cs 30 >/dev/null; sleep 10; save_ok; qs
  cortou || break; log "guarda cortou ($(cat "$E/CORTOU")) — tentativa $tentativa"; [ $tentativa = 1 ] && reiniciar
done
julgar
if [ "$DESFAZER" = 1 ] || [ "$DESFAZER_C" = 1 ]; then reiniciar && { [ "$DESFAZER" = 1 ] && { desfaz_B; desfaz_A; }; [ "$DESFAZER_C" = 1 ] && desfaz_C; compilar; }; fi
save_ok; qs; commit_meu
log "vaga: $(( ($(date +%s) - T0) / 60 )) min; estado: $(ls "$E" | tr '\n' ' ')"
