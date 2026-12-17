#!/bin/bash
# P06 (25/11/2026): REGRESSÃO FINAL do trânsito (pedido 6 do Eduardo), à prova de queda. 1 setor: Arena (enquadramento do vídeo,
# jogador em (430,-115) olhando o semáforo 10). Observação de 5 min (300 s a 10 Hz) com a câmera girando 6°/s e virando 180° a cada 20 s.
# Critérios (pedido 6): no máximo 6 carros na vista ao mesmo tempo; carros sólidos — nenhum carro dentro de outro (malha × casca e
# colisor × colisor), nenhum atravessando jogador/NPC/poste; rodas no chão (±8 mm, ChaoMundo, 0 flutuando, 0 enterrada); parado na
# vista ≤ 6 s (trânsito fluido); fotos de perto de 2 carros e do cruzamento. Cada critério imprime "MEDIU n" antes de julgar.
# Regras de 25/11: editor RECÉM-ABERTO (fecha e abre o editor do projeto, com a trava do P06); Play só com ≥ 10 GB livres medidos com o
# editor aberto; guarda aos 6,5 GB livres a cada 5 s (sai do Play e para); Editor.log tem de dizer "derivados em dia … a cidade virá em
# pedaços" (e não "ReeloCity inteira"); conferência nos primeiros 60–150 s depois do teleporte (setor carregado, TrafegoCidade ativo,
# ≥ 1 carro) que aborta com motivo; teto de 13 min de relógio de Play; save do Eduardo e QualitySettings restaurados no começo e no fim;
# ReeloCity.unity conferida por md5 (não é gravada); commit SÓ pelos caminhos do P06 (sem push).
# Ajuste 25/11 (Premiere aberto, memória apertada): Play com ≥ 9 GB livres; se a guarda cortar, fecha o Unity, reabre e tenta UMA vez
# de novo (retomando o que já mediu); se cortar outra vez, solta a trava, deixa a linha P06 na fila e para avisando. Medida em 2 tomadas:
# arenaA (180 s, só o essencial: carros na vista e carro × carro, mais leve) e arenaB (120 s, tudo: rodas, malha, gente/poste, parado,
# fotos de perto) — juntas são os 5 min de observação; cada tomada vai para o resumo assim que termina.
# Uso (com tools/.trava_unity do P06 e a linha P06 em 1º na fila): bash regressao.sh [rotulo]   (padrão: regr) — RETOMA se já mediu.
# Antes, se for aplicar o chão dos carros pelo ChaoMundo (item 9): python -I aplicar_chao.py <TrafegoCidade.cs> e compilar 0 erros.
set -u
R="D:/Pipa Verse/Pipa-Verse"; T="$R/tools"; D="$T/pedidos_2026-11-23/p06_transito"; ROT=${1:-regr}
L="$D/regressao_$ROT.log"; RES="$D/resumo_$ROT.txt"; FLAG="$D/.guarda_$ROT"
SAVE="$(cygpath -m "$USERPROFILE")/AppData/LocalLow/Pipa Verse/Pipa Verse/save/jogador.json"; MD5_SAVE=5e2f9d401ff689a8586e90df1911060b
CENA="$R/PipaVerse-Unity63/Assets/PipaVerse/Cenas/ReeloCity.unity"; LOG_ED="$(cygpath -m "$USERPROFILE")/AppData/Local/Unity/Editor/Editor.log"
TOMA_A="arenaA,430,-115,370,-130,180"; TOMA_B="arenaB,430,-115,370,-130,120"; SEG=300; CORTES="$D/.cortes_$ROT"; VIGIA=0; MD5_CENA=""; TPLAY=0
cd "$R"
diga(){ echo "$(date +%T) $*" | tee -a "$L"; }
rs(){ timeout $(( ${2:-60} + 40 )) bash "$T/rs.sh" "$1" "${2:-60}" 2>&1 | tr -d '\r' | grep -o '"result":"[^"]*"\|"error":"[^"]*"\|error CS[^"]*' | head -3; }
livreGB(){ powershell -NoProfile -c "[math]::Round((Get-CimInstance Win32_OperatingSystem).FreePhysicalMemory/1MB,2)" | tr -d '\r' | tr ',' '.'; }
abaixo(){ awk -v a="$1" -v b="$2" 'BEGIN{exit !(a < b)}'; }
md5(){ md5sum < "$1" | cut -c1-32; }
linha_log(){ echo $(( $(wc -l < "$LOG_ED") + 1 )); }
unity_fechar(){ powershell -NoProfile -c "\$p=Get-Process Unity -ErrorAction SilentlyContinue | Where-Object { \$_.MainWindowTitle -match 'PipaVerse-Unity63' }; if(\$p){\$p.CloseMainWindow() | Out-Null; \$t=0; while((Get-Process -Id \$p.Id -ErrorAction SilentlyContinue) -and \$t -lt 120){Start-Sleep 3; \$t+=3}}" >/dev/null 2>&1; }
unity_abrir(){ ("C:/Program Files/Unity/Hub/Editor/6000.3.25f1/Editor/Unity.exe" -projectPath "$R/PipaVerse-Unity63" -force-d3d11 > /dev/null 2>&1 &); }
restaurar(){
  if [ "$(md5 "$SAVE")" != "$MD5_SAVE" ] && [ -f "$D/save/jogador.json" ] && [ "$(md5 "$D/save/jogador.json")" = "$MD5_SAVE" ]; then cp "$D/save/jogador.json" "$SAVE"; diga "save devolvido"; fi
  [ "$(md5 "$SAVE")" = "$MD5_SAVE" ] && diga "save conferido (md5 $MD5_SAVE)" || diga "ATENÇÃO: save do Eduardo com md5 $(md5 "$SAVE")"
  git checkout -- PipaVerse-Unity63/ProjectSettings/QualitySettings.asset 2>/dev/null; }
guardar_tomadas(){ [ -f "$D/andamento_p06.txt" ] || return 0; for t in arenaA arenaB; do grep -q "^${ROT}_$t: " "$RES" 2>/dev/null || grep -a "^${ROT}_$t: " "$D/andamento_p06.txt" >> "$RES"; done; }
fim(){ local cod=$1; shift; diga "PAROU ($cod): $*"; guardar_tomadas; [ "$TPLAY" -gt 0 ] && { rs parar_play.cs 30 >/dev/null; sleep 5; }
  [ -n "$MD5_CENA" ] && [ "$(md5 "$CENA")" != "$MD5_CENA" ] && diga "ATENÇÃO: ReeloCity.unity mudou no disco neste Play"
  rs com_gravar.cs 30 >/dev/null; restaurar; { [ "$VIGIA" -gt 0 ] && kill "$VIGIA" 2>/dev/null; }; rm -f "$T/ue/rs/p06tmp_"*.cs
  if [ "$cod" = 5 ]; then local n; n=$(( $(cat "$CORTES" 2>/dev/null || echo 0) + 1 )); echo $n > "$CORTES"
    if [ "$n" -lt 2 ]; then diga "guarda cortou (1ª vez): fecho o Unity, reabro e tento UMA vez de novo (retomando)"; unity_fechar; P06_RETRY=1 exec bash "$D/regressao.sh" "$ROT"; fi
    rm -f "$T/.trava_unity/dono.txt"; rmdir "$T/.trava_unity" 2>/dev/null
    diga "guarda cortou de novo (2ª vez): SOLTEI a trava do Unity, a linha P06 continua na fila — AVISAR O COORDENADOR"; fi
  exit "$cod"; }
criterios(){ grep -a "^${ROT}_arena[AB]: " "$RES" | PYTHONIOENCODING=utf-8 python -c "
import sys,re; ls=sys.stdin.read().splitlines(); A=[x for x in ls if '_arenaA: ' in x]; B=[x for x in ls if '_arenaB: ' in x]
if not A or not B: print('SEM MEDIDA (falta a tomada '+('A' if not A else 'B')+')'); sys.exit(2)
a,l=A[0],B[0]
ga=lambda k,t=float: t(re.search(k+r'=(-?[\d.]+)',a).group(1))
g=lambda k,t=float: t(re.search(k+r'=(-?[\d.]+)',l).group(1))
n=ga('amostras',int)+g('amostras',int); v=max(ga('vista_max',int),g('vista_max',int)); p=max(ga('pen_max'),g('pen_max')); pa0=ga('parado_max_na_vista'); pa=max(pa0,g('parado_max_na_vista')); rm=g('rodas_medidas',int); rp=g('roda_pior_cm'); rf=g('rodas_flutuando',int); ren=g('rodas_enterradas',int)
pm=g('pares_malha_medidos',int); sl=g('pecas_sem_leitura',int); mm=g('malha_max_vertices',int); at=g('amostras_atravessa_gente_poste',int); am=g('atravessa_max')
seg=n/10.0
ok=[('MEDIU', n>=2900, f'{n} amostras ({seg:.0f} s de 5 min)'), ('vista<=6', v<=6, f'vista_max={v}'), ('colisor x colisor', p<=0.0005, f'pen_max={p:.3f} m'),
    ('malha x casca', mm==0 and (pm==0 or sl==0), f'pares_proximos={pm} vertices_dentro_max={mm} pecas_sem_leitura={sl}'),
    ('gente/poste', at==0, f'amostras_atravessando={at} max={am:.3f} m'), ('rodas +-8 mm', rm>0 and abs(rp)<=0.8 and rf==0 and ren==0, f'rodas={rm} pior={rp:.1f} cm flutuando={rf} enterradas={ren}'),
    ('parado<=6 s', pa<=6.0, f'parado_max={pa:.1f} s')]
for nome,b,txt in ok: print(f'  {\"PASSA\" if b else \"FALHA\"}  {nome}: {txt}')
tudo=all(b for _,b,_ in ok); print('RESULTADO: '+('PASSA' if tudo else 'FALHA')); sys.exit(0 if tudo else 1)"; }
commitar(){ local msg="$1"; local CAM=( "tools/pedidos_2026-11-23/p06_transito/regressao_$ROT.log" "tools/pedidos_2026-11-23/p06_transito/resumo_$ROT.txt" "tools/pedidos_2026-11-23/p06_transito/medida_${ROT}_arenaA.csv" "tools/pedidos_2026-11-23/p06_transito/medida_${ROT}_arenaB.csv" )
  for f in production/qa/evidence/pedidos_2026-11-23/p06_transito/${ROT}_*.png; do [ -f "$f" ] && CAM+=( "$f" ); done
  local C2=(); for f in "${CAM[@]}"; do [ -f "$f" ] && C2+=( "$f" ); done; CAM=( "${C2[@]}" )
  git add -- "${CAM[@]}" 2>/dev/null
  git -c user.name="$(git log -1 --format=%an)" -c user.email="$(git log -1 --format=%ae)" commit -q -m "test(transito): regressão final do pedido 6 na Arena — $msg" -m "Story: P06 (pedidos 23/11)" -- "${CAM[@]}" && diga "commit (sem push, só caminhos do P06): $(git log -1 --format=%h)"; }

diga "=== REGRESSÃO P06 ($ROT)${P06_RETRY:+ — 2ª tentativa depois do corte da guarda}"; [ -z "${P06_RETRY:-}" ] && rm -f "$CORTES"
grep -q "P06" "$T/.trava_unity/dono.txt" 2>/dev/null || { diga "a trava do Unity não é do P06: não começo"; exit 1; }
[ -f "$T/.PARAR_MEMORIA" ] && { diga "PARAR_MEMORIA existe: não abro nada"; exit 2; }
restaurar   # rodada anterior morta no meio
if grep -q "^${ROT}_arenaA: " "$RES" 2>/dev/null && grep -q "^${ROT}_arenaB: " "$RES" 2>/dev/null; then diga "RETOMADA: medida já gravada — só julgo"; C=$(criterios); echo "$C" | tee -a "$L"; commitar "$(echo "$C" | tail -1)"; exit 0; fi
mkdir -p "$D/save"; [ "$(md5 "$SAVE")" = "$MD5_SAVE" ] && cp "$SAVE" "$D/save/jogador.json"
# editor recém-aberto
diga "fechando e abrindo o editor do projeto (editor recém-aberto)"; unity_fechar; sleep 5; unity_abrir; sleep 60
r=""; for i in $(seq 1 30); do r=$(rs so_play.cs 30); echo "$r" | grep -q "play=False compilando=False" && break; sleep 10; done
echo "$r" | grep -q "play=False compilando=False" || fim 7 "o editor não respondeu em 6 min depois de aberto ($r)"
LV=$(livreGB); abaixo "$LV" 9 && fim 3 "livre ${LV} GB < 9 GB com o editor recém-aberto: Play não começa"; diga "livre ${LV} GB com o editor recém-aberto"
# guarda de memória (5 s)
rm -f "$FLAG"; ( while :; do l=$(livreGB); if [ -f "$T/.PARAR_MEMORIA" ] || abaixo "$l" 6.5; then echo "$(date +%T) livre=$l GB" > "$FLAG"; timeout 90 bash "$T/rs.sh" parar_play.cs 60 >/dev/null 2>&1; break; fi; sleep 5; done ) & VIGIA=$!
guarda(){ [ -f "$FLAG" ] && fim 5 "guarda de memória: $(cat "$FLAG") — saí do Play"; [ "$TPLAY" -gt 0 ] && [ $(( $(date +%s) - TPLAY )) -gt 780 ] && fim 6 "passou de 13 min de Play"; return 0; }
MD5_CENA=$(md5 "$CENA"); N0=$(linha_log)
rs sem_gravar.cs 30 >/dev/null; rs play_on.cs 60 >/dev/null; sleep 25
for i in $(seq 1 20); do r=$(rs so_play.cs 20); echo "$r" | grep -q "play=True" && break; sleep 5; done
echo "$r" | grep -q "play=True" || fim 7 "Play não começou ($r)"; TPLAY=$(date +%s); diga "Play começou"
tail -n +"$N0" "$LOG_ED" | grep -a -q "ReeloCity inteira" && fim 9 "Editor.log: ReeloCity inteira no Play (derivados desatualizados) — não medi"
for i in $(seq 1 12); do tail -n +"$N0" "$LOG_ED" | grep -a -q "virá em pedaços.*derivados em dia\|derivados em dia.*pedaços" && break; guarda; sleep 5; done
tail -n +"$N0" "$LOG_ED" | grep -a -q "virá em pedaços.*derivados em dia\|derivados em dia.*pedaços" || fim 9 "Editor.log sem 'derivados em dia … a cidade virá em pedaços' — não medi"
diga "Editor.log: $(tail -n +"$N0" "$LOG_ED" | grep -a -o 'cidade virá em pedaços[^"]*' | head -1)"
rs fundo_on.cs 30 >/dev/null; rs continuar_sem_gravar.cs 40 >/dev/null; rs fundo_on.cs 30 >/dev/null
for i in $(seq 1 12); do guarda; r=$(rs db_entrar_cidade.cs 40); echo "$r" | grep -q "jogo=True" && break; sleep 10; done
echo "$r" | grep -q "jogo=True" || fim 7 "a cidade não entrou ($r)"
sleep 20; guarda; diga "$(rs "$D/p06_leve.cs" 30)"; rs db_modo_livre.cs 40 >/dev/null; rs fechar_dialogo.cs 30 >/dev/null
# conferência: 60–150 s depois do teleporte
sed "s#@ARG@#ir#g" "$D/p06_confere.cs" > "$T/ue/rs/p06tmp_ir.cs"; sed "s#@ARG@#conferir#g" "$D/p06_confere.cs" > "$T/ue/rs/p06tmp_conf.cs"
diga "$(rs p06tmp_ir.cs 40)"; TP=$(date +%s)
while :; do guarda; sleep 5; c=$(rs p06tmp_conf.cs 40)
  if echo "$c" | grep -q "SETOR=ok" && echo "$c" | grep -q "TRAFEGO=sim" && ! echo "$c" | grep -q "CARROS=0 "; then diga "conferência ok em $(( $(date +%s) - TP )) s: $c"; break; fi
  [ $(( $(date +%s) - TP )) -ge 150 ] && fim 8 "conferência falhou em 150 s: $c"
done
# medida: 300 s a 10 Hz + fotos de perto
PTS="$TOMA_A|$TOMA_B"; grep -q "^${ROT}_arenaA: " "$RES" 2>/dev/null && { PTS="$TOMA_B"; diga "retomada: a tomada A já está medida, meço só a B"; }
rm -f "$D/andamento_p06.txt"; sed "s#@ARG@#$ROT;$SEG;$PTS#g" "$D/p06_medir_regr.cs" > "$T/ue/rs/p06tmp_regr.cs"
diga "$(rs p06tmp_regr.cs 60)"
while :; do guarda; sleep 10; grep -q "^fim" "$D/andamento_p06.txt" 2>/dev/null && break
  [ $(( $(date +%s) - TPLAY )) -gt 770 ] && fim 6 "a medida não terminou antes dos 13 min de Play"; done
cat "$D/andamento_p06.txt" >> "$L"; guardar_tomadas; rm -f "$CORTES"
N=0; for t in arenaA arenaB; do [ -f "$D/medida_${ROT}_$t.csv" ] && N=$(( N + $(wc -l < "$D/medida_${ROT}_$t.csv") - 1 )); done; diga "MEDIU $N amostras (CSV, tomadas A+B) em $(( $(date +%s) - TPLAY )) s de Play"
rs parar_play.cs 30 >/dev/null; sleep 6; TPLAY=0; { [ "$VIGIA" -gt 0 ] && kill "$VIGIA" 2>/dev/null; }
[ "$(md5 "$CENA")" = "$MD5_CENA" ] && diga "ReeloCity.unity não mudou (md5)" || diga "ATENÇÃO: ReeloCity.unity mudou no disco neste Play"
rs com_gravar.cs 30 >/dev/null; restaurar; rm -f "$T/ue/rs/p06tmp_"*.cs
C=$(criterios); RC=$?; echo "$C" | tee -a "$L"
[ "$RC" -le 1 ] && commitar "$(echo "$C" | tail -1)"
diga "=== FIM (código $RC)"; exit $RC
