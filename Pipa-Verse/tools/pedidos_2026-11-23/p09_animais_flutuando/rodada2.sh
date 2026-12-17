#!/bin/bash
# P09 — 2ª rodada À PROVA DE QUEDA (ordem do coordenador 24/11 17:20). Uso (com tools/.trava_unity na mão e a linha P09 em 1º):
#   bash rodada2.sh            roda tudo o que falta (pula o que já tem marca em estado/)
#   bash rodada2.sh <passo>    só um passo: S0 | S1 | J0 | J0r | S0b | J1 | J1r | S3 | S4 | S5 | S6 | S7
# Regras embutidas:
#  - RETOMADA: cada passo/medida grava estado/<passo>.<item>.ok depois de gravar o resultado em disco; ao rodar de novo, pula.
#  - Ao COMEÇAR: devolve o save do Eduardo (md5 5e2f…) se estiver diferente e faz git checkout do QualitySettings (rodada anterior
#    pode ter morrido no meio).
#  - GUARDA: um vigia em segundo plano mede a memória LIVRE do PC a cada 5 s; abaixo de 6,5 GB tira do Play (parar_play.cs) e grava
#    estado/ABORTOU; o passo para e a rodada termina (rodar de novo retoma). Nada roda com tools/.PARAR_MEMORIA.
#  - Cada setor ≤ 10 min de Play; o editor é REINICIADO entre setores (fora do Play).
#  - Ao fim de cada setor: commit por caminho (só arquivos do P09), sem push.
#  - Modo leve (production/pedidos-2026-11-23/p10_memoria_play): streaming nível 0 sempre; trânsito desligado sempre; multidão
#    (MultidaoCidade/MultidaoGenies) desligada SÓ nos setores só de bicho (S1) — nos de pessoas ela é o que se mede.
set -u
T="D:/Pipa Verse/Pipa-Verse/tools"; RS="$T/ue/rs"; W="$T/pedidos_2026-11-23/p09_animais_flutuando"; REPO="D:/Pipa Verse/Pipa-Verse"
SAVE="$(cygpath -m "$USERPROFILE")/AppData/LocalLow/Pipa Verse/Pipa Verse/save/jogador.json"; SAVE_OK="$W/save/jogador_105859.json"; MD5_OK=5e2f9d401ff689a8586e90df1911060b
UNITY="C:/Program Files/Unity/Hub/Editor/6000.3.25f1/Editor/Unity.exe"
E="$W/estado"; mkdir -p "$E" "$W/medidas"; LOG="$W/medidas/rodada2.log"
log() { echo "$(date '+%d/%m %H:%M:%S') $*" | tee -a "$LOG"; }
rs() { (cd "$T"; timeout $(( ${2:-60} + 40 )) bash rs.sh "$1" "${2:-60}" 2>&1 | grep -o '"result":"[^"]*"\|"error":"[^"]*"\|error CS[^"]*' | head -3); }
arg() { sed "s#@ARG@#$2#g" "$RS/$1.cs" > "$RS/p09tmp_$1.cs"; rs "p09tmp_$1.cs" "${3:-60}"; }
livre() { powershell -NoProfile -Command "[math]::Round((Get-CimInstance Win32_OperatingSystem).FreePhysicalMemory/1MB,2)" | tr ',' '.'; }
feito() { [ -e "$E/$1.ok" ]; }
marca() { date '+%d/%m %H:%M:%S' > "$E/$1.ok"; }
abortou() { [ -e "$E/ABORTOU" ] || [ -e "$T/.PARAR_MEMORIA" ]; }

inicio() {
  # devolve save e QualitySettings se a rodada anterior morreu no meio
  if [ "$(md5sum < "$SAVE" | cut -c1-32)" != "$MD5_OK" ]; then cp "$SAVE_OK" "$SAVE"; log "save devolvido ($(md5sum < "$SAVE" | cut -c1-32))"; fi
  git -C "$REPO" checkout -- PipaVerse-Unity63/ProjectSettings/QualitySettings.asset 2>/dev/null
  rm -f "$E/ABORTOU"
  [ -e "$T/.PARAR_MEMORIA" ] && { log "PARAR_MEMORIA presente — nada feito"; exit 1; }
  [ -d "$T/.trava_unity" ] || { log "sem tools/.trava_unity — nada feito"; exit 1; }
}

vigia_liga() {   # guarda de memória a cada 5 s durante o Play
  ( while [ ! -e "$E/VIGIA_FIM" ]; do
      l=$(livre); if awk "BEGIN{exit !($l < 6.5)}"; then
        echo "$(date '+%H:%M:%S') livre $l GB < 6,5 — saindo do Play" >> "$E/ABORTOU"; (cd "$T"; timeout 60 bash rs.sh parar_play.cs 30 >/dev/null 2>&1); break; fi
      sleep 5; done ) &
  VIGIA=$!; rm -f "$E/VIGIA_FIM"
}
vigia_desliga() { touch "$E/VIGIA_FIM"; wait "${VIGIA:-0}" 2>/dev/null; rm -f "$E/VIGIA_FIM"; }

reiniciar_editor() {
  log "reiniciando o editor (livre $(livre) GB)"
  powershell -NoProfile -Command "\$p=Get-Process Unity -ErrorAction SilentlyContinue | Where-Object MainWindowTitle -like 'PipaVerse-Unity63*' | Select-Object -First 1; if(\$p){\$id=\$p.Id; \$p.CloseMainWindow()|Out-Null; for(\$i=0;\$i -lt 60;\$i++){ if(-not (Get-Process -Id \$id -ErrorAction SilentlyContinue)){break}; Start-Sleep 2 }}; Start-Process -FilePath '$UNITY' -ArgumentList '-projectPath','\"$REPO/PipaVerse-Unity63\"','-force-d3d11'" >/dev/null
  for i in $(seq 1 40); do sleep 6; rs so_play.cs 20 | grep -q "play=False compilando=False" && { log "editor pronto"; return 0; }; done
  log "editor NÃO respondeu"; return 1
}

entrar() {   # entra no Play pela Vila, modo leve, e teleporta para o setor
  local desligar="$1" x="$2" y="$3" z="$4"
  rs sem_gravar.cs 30 >/dev/null; rs play_on.cs 30 >/dev/null; sleep 25
  for i in $(seq 1 20); do rs so_play.cs 20 | grep -q "play=True" && break; sleep 5; abortou && return 1; done
  rs fundo_on.cs 30 >/dev/null
  for i in $(seq 1 30); do rs db_entrar_cidade.cs 40 | grep -q "jogo=True" && break; sleep 8; abortou && return 1; done
  sleep 15; rs continuar_sem_gravar.cs 40 >/dev/null; sleep 20; rs db_modo_livre.cs 40 >/dev/null; rs fechar_dialogo.cs 40 >/dev/null
  arg p09_play_leve "$desligar" 30 | tee -a "$LOG"
  arg p09_censo "tp $x $y $z" 40 >/dev/null; sleep 30   # a Vila descarrega e o setor carrega (StreamingSetores sai 4 s depois)
  log "no setor ($x $y $z), livre $(livre) GB"
}

sair_play() { rs parar_play.cs 30 >/dev/null; sleep 10; [ "$(md5sum < "$SAVE" | cut -c1-32)" = "$MD5_OK" ] || { cp "$SAVE_OK" "$SAVE"; log "save devolvido"; }; git -C "$REPO" checkout -- PipaVerse-Unity63/ProjectSettings/QualitySettings.asset; }

censo() {   # censo <tag> <hora> <seg>: retomável
  local tag="$1"; feito "$tag" && { log "pula $tag (já medido)"; return 0; }
  abortou && return 1
  rs fechar_dialogo.cs 40 >/dev/null; arg p09_censo "hora $2" 30 >/dev/null; sleep 4
  arg p09_censo "medir $tag $3 90" 30 >/dev/null; sleep $(( $3 + 6 ))
  [ -s "$W/medidas/$tag.txt" ] && grep -q "FIM" "$W/medidas/$tag.txt" && { marca "$tag"; log "medido $tag"; sed -n 3,12p "$W/medidas/$tag.txt" >> "$LOG"; } || log "FALHOU $tag"
}

foto() {    # foto <nome> <tipo> <i> <dist> <camDist>
  local nome="$1"; feito "foto_$nome" && return 0; abortou && return 1
  rs fechar_dialogo.cs 40 >/dev/null; arg p09_censo "olhar $2 $3 $4 12 $5" 40 >/dev/null; sleep 5
  arg p09_censo "foto $nome" 30 >/dev/null; sleep 6
  [ -s "$REPO/production/qa/evidence/pedidos_2026-11-23/p09_animais_flutuando/$nome.png" ] && marca "foto_$nome" && log "foto $nome"
}

seguir() {  # seguir <tag> <tipo> <i> <seg> [x y z clipe vel]
  local tag="$1"; shift; feito "$tag" && return 0; abortou && return 1
  arg p09_censo "seguir $*" 40 >/dev/null; sleep $(( $3 + 8 ))
  local f="$W/medidas/seguir_$1_$2.txt"; [ -s "$f" ] && { cp "$f" "$W/medidas/$tag.txt"; marca "$tag"; log "seguido $tag: $(sed -n 2p "$f")"; }
}

commit_setor() {
  ( cd "$REPO"; A=$(git log -1 --format=%an); M=$(git log -1 --format=%ae)
    git add -- tools/pedidos_2026-11-23/p09_animais_flutuando/medidas tools/pedidos_2026-11-23/p09_animais_flutuando/estado production/qa/evidence/pedidos_2026-11-23/p09_animais_flutuando 2>/dev/null
    git -c user.name="$A" -c user.email="$M" commit -q -m "test(p09): rodada 2 — setor $1 medido (censo malha × chão, fotos)

Story: pedidos-2026-11-23 P09

Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>" -- tools/pedidos_2026-11-23/p09_animais_flutuando/medidas tools/pedidos_2026-11-23/p09_animais_flutuando/estado production/qa/evidence/pedidos_2026-11-23/p09_animais_flutuando 2>&1 | tail -1
    log "commit do setor $1: $(git log -1 --format=%h)" )
}

setor() {   # setor <id> <desligar> <x> <y> <z> <corpo…>
  local id="$1" desl="$2" x="$3" y="$4" z="$5"; shift 5
  feito "$id" && { log "pula setor $id (feito)"; return 0; }
  inicio; reiniciar_editor || return 1
  vigia_liga; local t0=$(date +%s)
  entrar "$desl" "$x" "$y" "$z" || { vigia_desliga; sair_play; return 1; }
  "$@"
  vigia_desliga; sair_play
  log "setor $id: $(( ($(date +%s) - t0) / 60 )) min de Play"
  abortou && { log "setor $id INCOMPLETO ($(cat "$E/ABORTOU"))"; return 1; }
  marca "$id"; commit_setor "$id"
}

# ---------------------------------------------------------------- passos
S0() {   # fora do Play: NavMesh leve da Vila (Pedras_lago fora) + "antes" de LajeNova/Arena; aplicar a 2ª volta; compilar
  feito S0 && { log "pula S0"; return 0; }
  inicio; reiniciar_editor || return 1
  feito S0.nav || { arg p09_nav_vila "rodada Vila LajeNova Arena" 400 | tee -a "$LOG"; [ -s "$W/medidas/nav_Arena_recursos.txt" ] && marca S0.nav; }
  feito S0.patch || { (cd "$W"; python -I aplicar_volta2.py) | tee -a "$LOG" && marca S0.patch; }
  rs p09_refresh.cs 150 >/dev/null; sleep 60
  n=$(grep -c "error CS" "$LOCALAPPDATA/Unity/Editor/Editor.log"); log "compilado: error CS = $n"; [ "$n" = "0" ] || return 1
  marca S0
  ( cd "$REPO"; A=$(git log -1 --format=%an); M=$(git log -1 --format=%ae)
    git -c user.name="$A" -c user.email="$M" commit -q -m "fix(p09): 2ª volta aplicada — sola das pessoas na malha, barriga × pedra, NavMesh da Vila sem Pedras_lago

Story: pedidos-2026-11-23 P09

Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>" -- PipaVerse-Unity63/Assets/PipaVerse/Scripts/Mundo/ChaoMundo.cs PipaVerse-Unity63/Assets/PipaVerse/Scripts/Mundo/ApoioNoChao.cs PipaVerse-Unity63/Assets/PipaVerse/Resources/NavMeshBairros/Vila.asset tools/pedidos_2026-11-23/p09_animais_flutuando/medidas tools/pedidos_2026-11-23/p09_animais_flutuando/estado 2>&1 | tail -1
    log "commit S0: $(git log -1 --format=%h) (PesNoChaoNpc fica para o commit conjunto com o P04)" )
}
jog() {    # jog <tag> <arg do p09_censo: jogador … | jogadorobj …> <seg>: retomável
  local tag="$1"; feito "$tag" && return 0; abortou && return 1
  rs fechar_dialogo.cs 40 >/dev/null; arg p09_censo "$2" 40 | tee -a "$LOG"; sleep $(( $3 + 6 ))
  local f="$W/medidas/jogador_$tag.txt"; [ -s "$f" ] && { marca "$tag"; log "jogador $tag: $(sed -n 2,3p "$f" | tr '
' ' ')"; }
}
# JOGADOR (física única, aplicar_fisica_unica.py): o mesmo percurso ANTES (J0, código de hoje) e DEPOIS (dentro de S3/S6)
corpo_J() {  # corpo_J <prefixo>: chão plano (andar/correr/parado), escada Escada_1462, meio-fio R2_SUL_04_L0_Rua_Calcada_colisor
  local p="$1"
  arg p09_censo "tp 36 4 5" 40 >/dev/null; sleep 8
  jog ${p}_plano_andar "jogador ${p}_plano_andar 1 0 andar 6" 6; jog ${p}_plano_correr "jogador ${p}_plano_correr -1 0 correr 5" 5
  jog ${p}_plano_parado "jogador ${p}_plano_parado 0 1 parado 4" 4
  jog ${p}_escada_andar "jogadorobj ${p}_escada_andar Escada_1462 andar 7 2" 7; jog ${p}_escada_correr "jogadorobj ${p}_escada_correr Escada_1462 correr 6 3" 6
  jog ${p}_meiofio_andar "jogadorobj ${p}_meiofio_andar R2_SUL_04_L0_Rua_Calcada_colisor andar 6 2" 6
  jog ${p}_meiofio_correr "jogadorobj ${p}_meiofio_correr R2_SUL_04_L0_Rua_Calcada_colisor correr 5 3" 5
}
corpo_Jrampa() {  # rampa: a funbox da pista da Praça (Perto_13_1/Pista_skate/Skate_funbox)
  local p="$1"; arg p09_censo "tp 672 1 70" 40 >/dev/null; sleep 20
  jog ${p}_rampa_andar "jogadorobj ${p}_rampa_andar Skate_funbox andar 7 2" 7; jog ${p}_rampa_correr "jogadorobj ${p}_rampa_correr Skate_funbox correr 6 3" 6
}
J0() { setor J0 "TrafegoCidade" 36 4 5 corpo_J j0; }            # ANTES da troca (código de hoje), Vila
J0r() { setor J0r "TrafegoCidade" 672 1 70 corpo_Jrampa j0; }   # ANTES, rampa da Praça
J1() { setor J1 "TrafegoCidade" 36 4 5 corpo_J j1; }            # DEPOIS da troca, mesmo percurso
J1r() { setor J1r "TrafegoCidade" 672 1 70 corpo_Jrampa j1; }
S0b() {  # fora do Play: aplica a física única do jogador e das pessoas; compila
  feito S0b && return 0; inicio; reiniciar_editor || return 1
  (cd "$W"; python -I aplicar_fisica_unica.py) | tee -a "$LOG" || return 1
  rs p09_refresh.cs 150 >/dev/null; sleep 60
  n=$(grep -c "error CS" "$LOCALAPPDATA/Unity/Editor/Editor.log"); log "compilado: error CS = $n"
  [ "$n" = "0" ] || { (cd "$W"; python -I aplicar_fisica_unica.py --desfazer) | tee -a "$LOG"; return 1; }
  marca S0b
}
corpo_S1() { censo r2_S1_lago_a 18.5 40; censo r2_S1_lago_b 18.5 40; arg p09_censo "tp -195 0.5 -248" 40 >/dev/null; sleep 20; censo r2_S1_pedras 18.5 40
             foto r2_capivara_pedras mata_Capivara 0 5 2.5; arg p09_censo "tp 80 12 -210" 40 >/dev/null; sleep 25; censo r2_S1_mata 10 30; censo r2_S1_mata_noite 21 30; }
corpo_S3() { censo r2_S3_vila_a 15 40; censo r2_S3_vila_b 15 40
             seguir r2_cao_escada_corre cao_rua 0 12 -2.7 5.5 9.1 Corrida 4; seguir r2_cao_escada_anda cao_rua 0 12 -2.7 5.5 9.1 Passeio 1.2
             foto r2_pessoas_vila morador 0 3 2; foto r2_cao_vila cao_rua 0 3 1.6; foto r2_galinha_vila galinha 0 2.5 1.6; }
corpo_S4() { censo r2_S4_lajenova 15 40; foto r2_pessoas_lajenova empinador 0 3 2; foto r2_gato_lajenova gato 0 2.5 1.6; }
corpo_S5() { censo r2_S5_arena 15 30; foto r2_pessoas_arena morador 0 3 2; foto r2_cao_dono_arena cao_do_dono 0 3 1.6; }
corpo_S6() { censo r2_S6_pracavento 15 30; foto r2_pessoas_pracavento morador 0 3 2; }
# S7 — os dois bichos que faltavam na física única (aplicar_bichos_extra.py): gato da diária (GatoMissao) e cão que persegue (CaoAtras)
S7pre() {  # fora do Play: aplica; compila; erro de compilação = desfaz sozinho
  feito S7pre && return 0; inicio; reiniciar_editor || return 1
  (cd "$W"; python -I aplicar_bichos_extra.py) | tee -a "$LOG" | grep -q "gravado\|já aplicado" || return 1
  rs p09_refresh.cs 150 >/dev/null; sleep 60
  n=$(grep -c "error CS" "$LOCALAPPDATA/Unity/Editor/Editor.log"); log "compilado: error CS = $n"
  [ "$n" = "0" ] || { (cd "$W"; python -I aplicar_bichos_extra.py --desfazer) | tee -a "$LOG"; return 1; }
  marca S7pre
}
corpo_S7() {
  arg p09_censo "teste_gato" 40 | tee -a "$LOG"; sleep 3
  censo r2_S7_gato_foge 15 20                                   # perto do jogador: ele foge (Fugindo)
  arg p09_censo "teste_gato pegar" 40 | tee -a "$LOG"
  arg p09_censo "jogador r2_S7_jog_gato 1 0 andar 10" 40 >/dev/null; censo r2_S7_gato_segue 15 12   # segue o jogador andando
  arg p09_censo "teste_cao" 40 | tee -a "$LOG"; sleep 2
  arg p09_censo "jogador r2_S7_jog_cao -1 0 correr 12" 40 >/dev/null; censo r2_S7_cao_atras 15 14  # o cão corre atrás
  foto r2_S7_gato_missao gato_missao 0 2.5 1.4; foto r2_S7_cao_atras cao_atras 0 3 1.6
}
julgar_S7() {  # ±8 mm nos dois tipos; reprovado COM medida = desfaz; sem medida = não aprova nem desfaz
  local r=sem_medida
  for f in r2_S7_gato_foge r2_S7_gato_segue r2_S7_cao_atras; do [ -s "$W/medidas/$f.txt" ] || continue; r=${r/sem_medida/sim}
    awk -F'|' '/^(gato_missao|cao_atras) \|/{gsub(/,/,".");mx=$4+0;mn=$5+0; if(mx>0.008||mn<-0.008) x=1} END{exit x}' "$W/medidas/$f.txt" || r=nao; done
  log "S7 (GatoMissao/CaoAtras ±8 mm): $r"
  if [ "$r" = "nao" ]; then reiniciar_editor && (cd "$W"; python -I aplicar_bichos_extra.py --desfazer) | tee -a "$LOG"; rs p09_refresh.cs 150 >/dev/null; fi
}
S7() { S7pre || return 1; setor S7 "TrafegoCidade" 36 4 5 corpo_S7; julgar_S7; }
S1() { setor S1 "MultidaoCidade,MultidaoGenies,TrafegoCidade" -189 0.5 -241 corpo_S1; }   # só bichos: multidão pode sair
S3() { setor S3 "TrafegoCidade" 36 4 5 corpo_S3; }       # pessoas: só o trânsito sai
S4() { setor S4 "TrafegoCidade" -20 1 300 corpo_S4; }
S5() { setor S5 "TrafegoCidade" 371 1 49 corpo_S5; }
S6() { setor S6 "TrafegoCidade" 736 1 151 corpo_S6; }

if [ $# -ge 1 ]; then "$1"; else for p in S0 S1 J0 J0r S0b J1 J1r S3 S4 S5 S6 S7; do "$p" || { log "parou em $p"; break; }; done; fi
log "estado: $(ls "$E" | tr '\n' ' ')"
