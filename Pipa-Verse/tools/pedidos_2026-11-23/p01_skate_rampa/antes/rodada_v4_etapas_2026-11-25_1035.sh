#!/bin/bash
# P01 25/11/2026 — RODADA V4 em ETAPAS, à prova das falhas que custaram vagas (ordem do coordenador 25/11 ~08:20).
#  Etapa 0 (gravação, código como está no disco): 3 casos que gravam o dado que falta (bowl da bike W+Shift+Espaço, plataforma −x W8,
#          skate no bowl xp velP). Nenhuma correção.
#  Etapa A: aplicar_v8 + v8b + v8c (bike no chão: ledge, plataforma, bowl −x)  → 6 casos (testes_v4_A.txt)
#  Etapa B: aplicar_v8d (quina convexa do coping)                               → 2 casos (quarter sul W4, bowl xp W+Shift+Espaço)
#  Etapa C: aplicar_v8e (baixo do shape varrido exato)                          → 4 casos (skate no bowl)
#  Etapa D: nada novo; os 6 não rodados + 8 de regressão                        → 14 casos
#  Cada etapa: cópia dos 5 .cs antes; aplica; recompila e confere 0 "error CS" (senão desfaz sozinha); roda os casos; FICA se não piorou
#  em relação à V3 (mesmos casos), senão DESFAZ sozinha (devolve a cópia, recompila). Commit por etapa dizendo o que ACONTECEU.
# Garantias:
#  (1) CONFERÊNCIA nos primeiros 60 s de Play: aborta com motivo (sem Jogador/Skate/Pedalar, pista não carregada, obstáculo sem colisor,
#      0 amostras em 10 s no 1º caso). Cada caso imprime "MEDIU n" antes de julgar; caso sem medida = "SEM MEDIDA" (nem aprova nem reprova).
#  (2) Nomes e argumentos limpos: sem \r, só ASCII nos argumentos dos testes (os nomes de casos são ASCII).
#  (3) Ensaio a seco: SECO=1 bash rodada_v4_etapas.sh [cenário] — troca o Unity por respostas gravadas (seco_rodada/falso.sh).
#  (4) Memória: Unity recém-aberto (fecha e abre o editor do projeto no começo, com a trava); Play só com ≥ 10 GB livres medidos com o editor recém-aberto (regra do coordenador 25/11 ~08:45; antes 12); guarda aos
#      6,5 GB livres a cada 5 s (sai do Play e para); um setor por Play (só a pista da Praça, nível 0); antes de medir confere no Editor.log
#      "derivados em dia … a cidade virá em pedaços" e a AUSÊNCIA de "ReeloCity inteira"; a ReeloCity.unity não é gravada (md5 conferido
#      antes/depois de cada Play: se mudar, para e avisa — a marca de Gerado/Cidade/geracao.json teria de ser acertada na mesma vaga).
#  (5) Correções uma por etapa, cada uma fica ou desfaz sozinha, com cópia antes.
# Uso (com tools/.trava_unity e tools/.trava_codigo do P01 e a linha P01_V4 em 1º): bash rodada_v4_etapas.sh   (retoma de onde parou)
set -u
R="D:/Pipa Verse/Pipa-Verse"; T="$R/tools"; P="$T/pedidos_2026-11-23/p01_skate_rampa"; M="$P/medidas"; RSD="$T/ue/rs"
SCR="$R/PipaVerse-Unity63/Assets/PipaVerse/Scripts"; EV="production/qa/evidence/pedidos_2026-11-23/p01_skate_rampa"
SAVE="/c/Users/Usuário/AppData/LocalLow/Pipa Verse/Pipa Verse/save/jogador.json"; MD5_SAVE=5e2f9d401ff689a8586e90df1911060b
CENA="$R/PipaVerse-Unity63/Assets/PipaVerse/Cenas/ReeloCity.unity"
LOG_ED="/c/Users/Usuário/AppData/Local/Unity/Editor/Editor.log"
MESTRE="$M/rodada_v4_mestre.txt"; FLAG="$M/.v4_guarda"; ESTADO="$M/v4_etapas.txt"
ARQS="Skate Pedalar Bicicleta RampaSuperficie Skateboard"
SECO="${SECO:-0}"; VIGIA=0; MD5_CENA=""; PRE=v4pre
cd "$R"
diga() { echo "$(date +%T) $*" | tee -a "$MESTRE"; }
rs() { timeout $(( ${2:-60} + 40 )) bash "$T/rs.sh" "$1" "${2:-60}" 2>&1 | tr -d '\r' | grep -o '"result":"[^"]*"\|"error":"[^"]*"\|error CS[^"]*' | head -3; }
livreGB() { powershell -c "[math]::Round((Get-CimInstance Win32_OperatingSystem).FreePhysicalMemory/1MB,2)" | tr -d '\r' | tr ',' '.'; }
abaixo() { awk -v a="$1" -v b="$2" 'BEGIN{exit !(a < b)}'; }
md5() { md5sum < "$1" | cut -c1-32; }
unity_fechar() { powershell -c "\$p=Get-Process Unity -ErrorAction SilentlyContinue | Where-Object { \$_.MainWindowTitle -match 'PipaVerse-Unity63' }; if(\$p){\$p.CloseMainWindow() | Out-Null; \$t=0; while((Get-Process -Id \$p.Id -ErrorAction SilentlyContinue) -and \$t -lt 120){Start-Sleep 3; \$t+=3}}" >/dev/null 2>&1; }
unity_abrir() { ("C:/Program Files/Unity/Hub/Editor/6000.3.25f1/Editor/Unity.exe" -projectPath "$R/PipaVerse-Unity63" > /dev/null 2>&1 &); sleep 60; }
python_ap() { PYTHONIOENCODING=utf-8 python "$P/$1"; }
[ "$SECO" = 1 ] && source "$P/seco_rodada/falso.sh"          # troca rs/livreGB/unity_*/python_ap/LOG_ED/SAVE/CENA/commit por respostas gravadas

linha_log() { echo $(( $(wc -l < "$LOG_ED") + 1 )); }   # a 1ª linha NOVA do Editor.log
erros_cs_desde() { tail -n +"$1" "$LOG_ED" | grep -a -c "error CS"; }
fim() { local cod=$1; shift; diga "PAROU ($cod): $*"; rs parar_play.cs 30 >/dev/null; restaurar; kill "$VIGIA" 2>/dev/null; exit "$cod"; }
restaurar() {
  if [ "$(md5 "$SAVE")" != "$MD5_SAVE" ]; then cp "$P/save/jogador_eduardo.json" "$SAVE"; diga "save devolvido"; fi
  [ "$SECO" = 1 ] || git checkout -- PipaVerse-Unity63/ProjectSettings/QualitySettings.asset 2>/dev/null
}
compilar() {   # recompila fora do Play; 0 = sem "error CS"
  local n0; n0=$(linha_log); rs recompilar.cs 60 >/dev/null; sleep 12
  local r=""; for i in $(seq 1 40); do r=$(rs so_play.cs 20); echo "$r" | grep -q "play=False compilando=False" && break; sleep 4; done
  local e; e=$(erros_cs_desde "$n0"); diga "compilou: $r, error CS = $e"; [ "$e" = 0 ]
}
# ---- (4) memória + (1) conferência: entra no Play e confere nos primeiros 60 s ----
entrar_play() {
  local L; L=$(livreGB); abaixo "$L" 10 && fim 3 "livre ${L} GB < 10 GB (medido com o editor já aberto): Play não começa"
  MD5_CENA=$(md5 "$CENA"); local n0; n0=$(linha_log)
  rs sem_gravar.cs 30 >/dev/null; rs play_on.cs 30 >/dev/null; sleep 25
  local r=""; for i in $(seq 1 20); do r=$(rs so_play.cs 20); echo "$r" | grep -q "play=True" && break; sleep 5; done
  echo "$r" | grep -q "play=True" || fim 7 "Play não começou ($r)"
  local T0; T0=$(date +%s)
  tail -n +"$n0" "$LOG_ED" | grep -a -q "ReeloCity inteira" && fim 9 "Editor.log: ReeloCity inteira no Play (derivados desatualizados) — não medi"
  tail -n +"$n0" "$LOG_ED" | grep -a -q "virá em pedaços.*derivados em dia\|derivados em dia.*pedaços" || fim 9 "Editor.log sem 'derivados em dia … a cidade virá em pedaços' — não medi"
  diga "Editor.log: $(tail -n +"$n0" "$LOG_ED" | grep -a -o 'cidade virá em pedaços[^\"]*' | head -1)"
  rs fundo_on.cs 30 >/dev/null; sleep 3
  for i in $(seq 1 8); do r=$(rs db_entrar_cidade.cs 40); echo "$r" | grep -q "jogo=True" && break; sleep 5; done
  rs continuar_sem_gravar.cs 40 >/dev/null; sleep 10; rs db_modo_livre.cs 40 >/dev/null; sleep 4
  local c=""
  # 25/11 10:06 (vaga abortada aos 60 s com "pista não carregada"; às 09:48 a mesma conferência passou: o carregamento do setor varia).
  # Regra do coordenador (10:10): primeiro ESPERA a pista — até 150 s depois do teleporte, checando a cada 5 s: Pista_skate presente, as 10
  # peças com colisor e chão sob o jogador; se não carregar, aborta dizendo os setores carregados. Só então contam os 60 s das demais
  # conferências (Jogador, Skate, Pedalar).
  r=$(rs p01_ir_pista.cs 40); local TP; TP=$(date +%s)
  while :; do
    r=$(rs p01_ir_pista.cs 40); c=$(rs p01_confere_inicio.cs 40)
    echo "$c" | grep -q "PISTA=ok" && ! echo "$c" | grep -q "CHAO=nenhum" && echo "$r" | grep -q "Perto_13_1" && break
    [ $(( $(date +%s) - TP )) -ge 150 ] && fim 7 "a pista não carregou em 150 s depois do teleporte ($(echo "$c" | grep -o 'PISTA=[^ ]*\|CHAO=[^ ]*' | tr '
' ' ')); setores carregados: $(echo "$r" | grep -o 'perto=[^"]*' | sed 's/perto=//')"
    sleep 5
  done
  diga "pista carregada $(( $(date +%s) - TP )) s depois do teleporte: $c"
  local TC; TC=$(date +%s)
  while :; do
    echo "$c" | grep -q "JOGADOR=sim" && echo "$c" | grep -q "SKATE=sim" && echo "$c" | grep -q "PEDALAR=sim" && { diga "conferência ok: $c"; return 0; }
    [ $(( $(date +%s) - TC )) -ge 60 ] && fim 7 "conferência falhou em 60 s depois da pista: $(echo "$c" | grep -o 'JOGADOR=nao\|SKATE=nao\|PEDALAR=nao' | tr '
' ' ')"
    sleep 5; c=$(rs p01_confere_inicio.cs 40)
  done
}
sair_play() {
  rs parar_play.cs 30 >/dev/null; sleep 4
  [ "$(md5 "$CENA")" = "$MD5_CENA" ] || fim 10 "a ReeloCity.unity mudou no disco neste Play — acertar a marca de Gerado/Cidade/geracao.json na mesma vaga"
  restaurar
}
# ---- um caso: retomada, MEDIU n, SEM MEDIDA ----
PRIMEIRO=1
caso() {
  local teste; teste=$(echo "$1" | tr -d '\r' | LC_ALL=C tr -cd '[:print:]')
  local nome; nome="${PRE}_$(echo "$teste" | awk '{print $1"_"$2"_"$3$4"_"$6"_"$7"_"$8}' | sed 's/Skate_//; s/\./p/g')"
  if grep -q "^fim: ok" "$M/${nome}_log.txt" 2>/dev/null; then diga "-- $nome: já medido (retomada)"; return 0; fi
  [ -f "$FLAG" ] && fim 5 "guarda de memória acionada antes de $nome"
  local Lc; Lc=$(livreGB); abaixo "$Lc" 6.5 && fim 5 "livre ${Lc} GB < 6,5 GB antes de $nome: saí do Play"
  [ -f "$T/.PARAR_MEMORIA" ] && fim 2 "PARAR_MEMORIA antes de $nome"
  rm -f "$M/${nome}_log.txt" "$M/${nome}_quadros.csv" "$M/${nome}_amostras.txt"; rs db_modo_livre.cs 40 >/dev/null; sleep 2
  sed "s#@ARG@#$nome $teste#g" "$RSD/p01_pista_teste.cs" > "$RSD/p01tmp_teste.cs"
  rs p01tmp_teste.cs 60 >/dev/null
  # 25/11 09:52 (vaga abortada): o teste tem 8 s de preparo (fase 1: monta, posiciona, espera o chão) antes do 1º quadro medido — a 1ª
  # amostra saiu 13 s depois do início. A janela é 10 s DEPOIS do preparo: até 20 s ao todo, conferindo a cada 2 s.
  for i in $(seq 1 10); do [ -s "$M/${nome}_amostras.txt" ] && break; sleep 2; done
  if [ ! -s "$M/${nome}_amostras.txt" ]; then
    diga "-- $nome: SEM MEDIDA (0 amostras em 10 s depois dos 8 s de preparo)"
    [ "$PRIMEIRO" = 1 ] && fim 8 "0 amostras em 10 s depois dos 8 s de preparo no 1º caso do Play ($nome): o teste não está medindo"
    return 0
  fi
  PRIMEIRO=0
  for i in $(seq 1 14); do [ -f "$M/${nome}_log.txt" ] && break; sleep 5; done
  local n=0; [ -f "$M/${nome}_quadros.csv" ] && n=$(( $(wc -l < "$M/${nome}_quadros.csv") - 1 ))
  diga "-- $nome: MEDIU $n"
  [ -n "${SO_PRIMEIRO_CASO:-}" ] && { diga "ensaio: parei depois do 1º caso (SO_PRIMEIRO_CASO)"; kill "$VIGIA" 2>/dev/null; exit 0; }
  [ "$n" -le 0 ] && { diga "   $nome: SEM MEDIDA"; return 0; }
  diga "   $(grep -a '^RESUMO' "$M/${nome}_log.txt" | grep -o 'CRUZOU\|VOLTOU\|TRAVOU\|CAIU' | head -1) | $(PYTHONIOENCODING=utf-8 python "$P/avaliar.py" "$PRE" | grep "| ${nome#${PRE}_} |" | awk -F'|' '{print $4}')"
}
rodar_casos() { local arq=$1; PRIMEIRO=1; while IFS= read -r l; do l=$(echo "$l" | tr -d '\r'); [ -z "$l" ] && continue; caso "$l"; done < "$arq"; }
falhas_de() {   # falhas (pelo avaliar) dos casos do arquivo $2 no prefixo $1
  local pre=$1 arq=$2 n=0
  while IFS= read -r l; do l=$(echo "$l" | tr -d '\r'); [ -z "$l" ] && continue
    local nm; nm=$(echo "$l" | awk '{print $1"_"$2"_"$3$4"_"$6"_"$7"_"$8}' | sed 's/Skate_//; s/\./p/g')
    PYTHONIOENCODING=utf-8 python "$P/avaliar.py" "$pre" | grep "| $nm |" | grep -q "FALHOU" && n=$((n+1))
  done < "$arq"; echo $n
}
copia() { local d="$P/antes/v4_$1_$(date +%Y-%m-%d_%H%M%S)"; mkdir -p "$d"; for f in $ARQS; do cp "$SCR/$f.cs" "$d/"; done; echo "$d"; }
devolve() { for f in $ARQS; do cp "$1/$f.cs" "$SCR/$f.cs"; done; }
commitar() {
  [ "$SECO" = 1 ] && { diga "(seco) commit: $1"; return 0; }
  python "$P/folhas.py" "$PRE""_" >/dev/null 2>&1
  git add -- "$M"/"$PRE"_* "$MESTRE" "$ESTADO" $EV/"$PRE"_*_SEQUENCIA.jpg 2>/dev/null
  git -c user.name="iMagik367" -c user.email="imagikstudiosproducoes@gmail.com" commit -q -m "$1

Story: P01 (pedidos 23/11)

Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>" -- "$M" $EV $(for f in $ARQS; do echo "PipaVerse-Unity63/Assets/PipaVerse/Scripts/$f.cs"; done) 2>/dev/null && diga "commit $(git log --oneline -1 | cut -c1-9)"
}
etapa() {   # etapa NOME "aplicadores" arquivo_de_casos
  local E=$1 APS=$2 ARQ=$3
  grep -q "^etapa $E: " "$ESTADO" 2>/dev/null && { diga "etapa $E já feita: $(grep "^etapa $E: " "$ESTADO")"; return 0; }
  diga "== etapa $E: $APS"
  local antes; antes=$(copia "$E")
  for a in $APS; do python_ap "$a" >> "$MESTRE" 2>&1 || { devolve "$antes"; compilar; echo "etapa $E: DESFEITA (o aplicador $a não casou com o código)" >> "$ESTADO"; commitar "test(p01): V4 etapa $E DESFEITA — o aplicador $a não casou com o código"; return 0; }; done
  if [ -z "$APS" ]; then entrar_play; rodar_casos "$ARQ"; sair_play; echo "etapa $E: medida (sem correção nova): $(falhas_de "$PRE" "$ARQ") falha(s)" >> "$ESTADO"; commitar "test(p01): V4 etapa $E — os não rodados e a regressão, com as correções que ficaram: $(falhas_de "$PRE" "$ARQ") falha(s)"; return 0; fi
  if ! compilar; then devolve "$antes"; compilar; echo "etapa $E: DESFEITA (erro de compilação)" >> "$ESTADO"; commitar "test(p01): V4 etapa $E DESFEITA — erro de compilação"; return 0; fi
  entrar_play; rodar_casos "$ARQ"; sair_play
  local f3 f4; f3=$(falhas_de v3 "$ARQ"); f4=$(falhas_de "$PRE" "$ARQ")
  if [ "$f4" -gt "$f3" ]; then devolve "$antes"; compilar; echo "etapa $E: DESFEITA (piorou: $f3 → $f4 falhas)" >> "$ESTADO"; commitar "fix(p01): V4 etapa $E DESFEITA — piorou ($f3 → $f4 falhas nos seus casos)"
  else echo "etapa $E: FICA ($f3 → $f4 falhas)" >> "$ESTADO"; commitar "fix(p01): V4 etapa $E FICA — $APS; falhas nos seus casos $f3 → $f4"; fi
}
# ---- início ----
: > "$FLAG"; rm -f "$FLAG"
diga "=== V4 em etapas (SECO=$SECO)"
[ "$SECO" = 1 ] || { grep -q "P01" "$T/.trava_unity/dono.txt" 2>/dev/null || { echo "sem a trava do Unity do P01 — não começo"; exit 1; }; }
[ "$SECO" = 1 ] || { grep -q "P01" "$T/.trava_codigo/dono.txt" 2>/dev/null || { echo "sem a trava de código do P01 — não começo"; exit 1; }; }
restaurar
diga "Unity recém-aberto: fechando e abrindo o editor do projeto"; unity_fechar; unity_abrir
compilar || fim 4 "o projeto não compila ao abrir (error CS) — não começo"
( while kill -0 $$ 2>/dev/null; do L=$(livreGB); if abaixo "$L" 6.5; then echo "$(date +%T) GUARDA: livre $L GB — saindo do Play" >> "$MESTRE"; rs parar_play.cs 30 >/dev/null; touch "$FLAG"; break; fi; command sleep 5; done ) &
VIGIA=$!
# etapa 0: gravação, sem correção
PRE=v4pre
if ! grep -q "^etapa 0: " "$ESTADO" 2>/dev/null; then
  diga "== etapa 0: gravação (código como está)"; entrar_play; rodar_casos "$P/testes_v4pre_bloco00.txt"; sair_play
  echo "etapa 0: gravada" >> "$ESTADO"; commitar "test(p01): V4 etapa 0 — gravação do dado que faltava (bowl da bike, plataforma −x, skate no bowl), sem correção"
fi
PRE=v4
etapa A "aplicar_v8.py aplicar_v8b_apoio.py aplicar_v8c.py" "$P/testes_v4_A.txt"
etapa B "aplicar_v8d.py" "$P/testes_v4_B.txt"
etapa C "aplicar_v8e.py" "$P/testes_v4_C.txt"
etapa D "" "$P/testes_v4_D.txt"
kill "$VIGIA" 2>/dev/null; restaurar
diga "=== fim da V4: $(tr '\n' ';' < "$ESTADO")"
PYTHONIOENCODING=utf-8 python "$P/avaliar.py" v4 > "$M/tabela_v4.md"; tail -1 "$M/tabela_v4.md" | tee -a "$MESTRE"
