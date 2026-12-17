#!/bin/bash
# P06 (25/11/2026) — vaga P06_RODAS (≤ 13 min de relógio). "Nada flutua": aplica o assentamento das rodas (aplicar_rodas.py) e a máscara do
# ChaoMundo no chão dos carros (aplicar_chao.py) e mede de novo na Arena (jogador em (430,-115), câmera girando 6°/s, 180° a cada 20 s):
#   tomada A 150 s (essencial: vista ≤ 6, carro × carro) + tomada B 150 s (tudo) = 300 s de observação (duração, não nº de amostras);
#   critérios: vista ≤ 6; colisor × colisor 0; malha × casca 0; gente/poste 0; RODAS ±8 mm, 0 flutuando, 0 enterradas;
#   parado SEM MOTIVO ≤ 6 s na vista (fila de semáforo/PARE, cruzamento cheio e gente na frente são legítimas — o medidor grava o motivo);
#   depois, fotos de PERTO das 4 rodas de 2 carros parados (zoom no contato pneu × asfalto, com a folga de cada roda).
# FICA se passar (commit do TrafegoCidade.cs por caminho); DESFAZ se não (devolve o arquivo, recompila, confere 0 "error CS").
# Regras: Unity fechado para aplicar (o editor abre já compilando o patch, sem .cs gravado em Play); editor recém-aberto; ≥ 9 GB livres antes
# do Play; guarda aos 6,5 GB a cada 5 s; Editor.log "derivados em dia … a cidade virá em pedaços"; conferência ≤ 150 s; save e
# QualitySettings restaurados; ReeloCity.unity conferida por md5; commit SÓ pelos caminhos do P06; Unity fechado no fim.
# Uso: com tools/.trava_unity do P06:  bash rodada_rodas.sh          Ensaio a seco (nada de Unity, nada no Assets):  SECO=1 bash rodada_rodas.sh
set -u
R="D:/Pipa Verse/Pipa-Verse"; T="$R/tools"; D="$T/pedidos_2026-11-23/p06_transito"; ROT=rodas; SECO="${SECO:-0}"
L="$D/rodada_rodas_log.txt"; RES="$D/resumo_rodas.txt"; FLAG="$D/.guarda_rodas"
TCS="$R/PipaVerse-Unity63/Assets/PipaVerse/Scripts/Trafego/TrafegoCidade.cs"; ANTES="$D/antes_rodas/TrafegoCidade_2026-11-25.cs"
SAVE="$(cygpath -m "$USERPROFILE")/AppData/LocalLow/Pipa Verse/Pipa Verse/save/jogador.json"; MD5_SAVE=5e2f9d401ff689a8586e90df1911060b
CENA="$R/PipaVerse-Unity63/Assets/PipaVerse/Cenas/ReeloCity.unity"; LOG_ED="$(cygpath -m "$USERPROFILE")/AppData/Local/Unity/Editor/Editor.log"
TOMA_A="arenaA,430,-115,370,-130,150"; TOMA_B="arenaB,430,-115,370,-130,150"; VIGIA=0; MD5_CENA=""; TPLAY=0; T0=$(date +%s)
cd "$R"
diga(){ echo "$(date +%T) $*" | tee -a "$L"; }
rs(){ timeout $(( ${2:-60} + 40 )) bash "$T/rs.sh" "$1" "${2:-60}" 2>&1 | tr -d '\r' | grep -o '"result":"[^"]*"\|"error":"[^"]*"\|error CS[^"]*' | head -3; }
livreGB(){ powershell -NoProfile -c "[math]::Round((Get-CimInstance Win32_OperatingSystem).FreePhysicalMemory/1MB,2)" | tr -d '\r' | tr ',' '.'; }
abaixo(){ awk -v a="$1" -v b="$2" 'BEGIN{exit !(a < b)}'; }
md5(){ md5sum < "$1" | cut -c1-32; }
linha_log(){ echo $(( $(wc -l < "$LOG_ED") + 1 )); }
unity_fechar(){ powershell -NoProfile -c "\$p=Get-Process Unity -ErrorAction SilentlyContinue | Where-Object { \$_.MainWindowTitle -match 'PipaVerse-Unity63' }; if(\$p){\$p.CloseMainWindow() | Out-Null; \$t=0; while((Get-Process -Id \$p.Id -ErrorAction SilentlyContinue) -and \$t -lt 120){Start-Sleep 3; \$t+=3}}" >/dev/null 2>&1; }
unity_abrir(){ ("C:/Program Files/Unity/Hub/Editor/6000.3.25f1/Editor/Unity.exe" -projectPath "$R/PipaVerse-Unity63" -force-d3d11 > /dev/null 2>&1 &); }
esperar_editor(){ local r=""; for i in $(seq 1 36); do r=$(rs so_play.cs 30); echo "$r" | grep -q "play=False compilando=False" && return 0; sleep 10; done; return 1; }
commitar(){ local msg="$1"; shift; local CAM=( "$@" ); local C2=(); for f in "${CAM[@]}"; do [ -f "$f" ] && C2+=( "$f" ); done
  [ "$SECO" = 1 ] && { diga "(seco) commit de ${#C2[@]} arquivos: $msg"; return 0; }
  git add -- "${C2[@]}" && git -c user.name="$(git log -1 --format=%an)" -c user.email="$(git log -1 --format=%ae)" commit -q -m "$msg" -m "Story: P06 (pedidos 23/11)" -- "${C2[@]}" && diga "commit (sem push, só caminhos do P06): $(git log -1 --format=%h)"; }
[ "$SECO" = 1 ] && source "$D/seco/falso_rodas.sh"     # troca Unity/rs/livre/Editor.log/TCS por respostas gravadas (nada no Assets)
restaurar(){ [ "$SECO" = 1 ] && return 0
  if [ "$(md5 "$SAVE")" != "$MD5_SAVE" ] && [ -f "$D/save/jogador.json" ] && [ "$(md5 "$D/save/jogador.json")" = "$MD5_SAVE" ]; then cp "$D/save/jogador.json" "$SAVE"; diga "save devolvido"; fi
  [ "$(md5 "$SAVE")" = "$MD5_SAVE" ] && diga "save conferido (md5 $MD5_SAVE)" || diga "ATENÇÃO: save do Eduardo com md5 $(md5 "$SAVE")"
  git checkout -- PipaVerse-Unity63/ProjectSettings/QualitySettings.asset 2>/dev/null; }
desfazer_patch(){ diga "DESFAZENDO o patch: devolvo o TrafegoCidade.cs de antes ($(md5 "$ANTES"))"
  [ "$TPLAY" -gt 0 ] && { rs parar_play.cs 30 >/dev/null; sleep 6; TPLAY=0; }
  cp "$ANTES" "$TCS"
  if rs so_play.cs 20 | grep -q "play="; then local n0; n0=$(linha_log); rs recompilar.cs 60 >/dev/null; sleep 10; esperar_editor
    local e; e=$(tail -n +"$n0" "$LOG_ED" | grep -a -c "error CS"); diga "desfeito: md5 $(md5 "$TCS"), error CS = $e"
  else diga "desfeito com o Unity fechado: md5 $(md5 "$TCS") (compila ao abrir)"; fi; }
fim(){ local cod=$1; shift; diga "PAROU ($cod): $*"; [ -f "$D/andamento_p06.txt" ] && cat "$D/andamento_p06.txt" >> "$L"
  [ "$(md5 "$TCS")" != "$(md5 "$ANTES")" ] && desfazer_patch
  [ -n "$MD5_CENA" ] && [ "$(md5 "$CENA")" != "$MD5_CENA" ] && diga "ATENÇÃO: ReeloCity.unity mudou no disco neste Play"
  rs com_gravar.cs 30 >/dev/null; restaurar; { [ "$VIGIA" -gt 0 ] && kill "$VIGIA" 2>/dev/null; }; rm -f "$T/ue/rs/p06tmp_"*.cs; unity_fechar; diga "Unity fechado; $(( ($(date +%s) - T0) / 60 )) min"
  commitar "test(transito): vaga P06_RODAS parou ($cod) — $*" "$L" "$RES"; exit "$cod"; }
criterios(){ grep -a "^${ROT}_arena[AB]: " "$RES" | PYTHONIOENCODING=utf-8 python -c "
import sys,re; ls=sys.stdin.read().splitlines(); A=[x for x in ls if '_arenaA: ' in x]; B=[x for x in ls if '_arenaB: ' in x]
if not A or not B: print('SEM MEDIDA (falta a tomada '+('A' if not A else 'B')+')'); sys.exit(2)
a,l=A[0],B[0]
ga=lambda k,t=float: t(re.search(k+r'=(-?[\d.]+)',a).group(1))
g=lambda k,t=float: t(re.search(k+r'=(-?[\d.]+)',l).group(1))
n=ga('amostras',int)+g('amostras',int); dur=ga('duracao_s')+g('duracao_s'); fora=ga('fora_do_ponto',int)+g('fora_do_ponto',int)
v=max(ga('vista_max',int),g('vista_max',int)); p=max(ga('pen_max'),g('pen_max')); sm=max(ga('parado_sem_motivo_max_na_vista'),g('parado_sem_motivo_max_na_vista'))
mp=re.search(r'maior_parado_na_vista=([\d.]+) s \[([^\]]*)\]',l); maior=f'{mp.group(1)} s [{mp.group(2)}]' if mp else '?'
rm=g('rodas_medidas',int); rp=g('roda_pior_cm'); rf=g('rodas_flutuando',int); ren=g('rodas_enterradas',int)
pm=g('pares_malha_medidos',int); sl=g('pecas_sem_leitura',int); mm=g('malha_max_vertices',int); at=g('amostras_atravessa_gente_poste',int); am=g('atravessa_max')
ok=[('MEDIU', dur>=300 and n>=2700, f'{n} amostras em {dur:.0f} s ({n/max(dur,1):.1f} Hz), fora do ponto {fora}'), ('vista<=6', v<=6, f'vista_max={v}'),
    ('colisor x colisor', p<=0.0005, f'pen_max={p:.3f} m'), ('malha x casca', mm==0 and (pm==0 or sl==0), f'pares_proximos={pm} vertices_dentro_max={mm} pecas_sem_leitura={sl}'),
    ('gente/poste', at==0, f'amostras_atravessando={at} max={am:.3f} m'), ('rodas +-8 mm', rm>0 and abs(rp)<=0.8 and rf==0 and ren==0, f'rodas={rm} pior={rp:.1f} cm flutuando={rf} enterradas={ren}'),
    ('parado sem motivo<=6 s', sm<=6.0, f'sem_motivo_max={sm:.1f} s; maior parado na vista {maior}')]
for nome,b,txt in ok: print(f'  {\"PASSA\" if b else \"FALHA\"}  {nome}: {txt}')
tudo=all(b for _,b,_ in ok); rodas=ok[5][1]; print('RODAS: '+('PASSA' if rodas else 'FALHA')); print('RESULTADO: '+('PASSA' if tudo else 'FALHA')); sys.exit(0 if tudo else 1)"; }

diga "=== VAGA P06_RODAS${SECO:+ (seco=$SECO)}"
[ "$SECO" = 1 ] || grep -q "P06" "$T/.trava_unity/dono.txt" 2>/dev/null || { diga "a trava do Unity não é do P06: não começo"; exit 1; }
[ -f "$T/.PARAR_MEMORIA" ] && { diga "PARAR_MEMORIA existe: não abro nada"; exit 2; }
restaurar; rm -f "$RES" "$D/andamento_p06.txt"; mkdir -p "$D/save"; [ "$SECO" = 1 ] || { [ "$(md5 "$SAVE")" = "$MD5_SAVE" ] && cp "$SAVE" "$D/save/jogador.json"; }
# 1) aplicar com o Unity FECHADO (nenhum .cs gravado com editor aberto/Play); cópia de antes conferida por md5
diga "fechando o Unity para aplicar"; unity_fechar; sleep 3
[ "$(md5 "$TCS")" = "$(md5 "$ANTES")" ] || fim 11 "o TrafegoCidade.cs do disco ($(md5 "$TCS")) não é o da cópia de antes ($(md5 "$ANTES")): alguém mexeu — não aplico"
mkdir "$T/.trava_codigo" 2>/dev/null && echo "P06 — rodas — $(date +%H:%M)" > "$T/.trava_codigo/dono.txt"
python -I "$D/aplicar_rodas.py" "$TCS" | tee -a "$L"; python -I "$D/aplicar_chao.py" "$TCS" | tee -a "$L"
rm -f "$T/.trava_codigo/dono.txt"; rmdir "$T/.trava_codigo" 2>/dev/null
diga "aplicado: TrafegoCidade.cs $(md5 "$ANTES") → $(md5 "$TCS")"
# 2) editor recém-aberto já compilando o patch: 0 "error CS"
N0=$(linha_log); unity_abrir; sleep 60; esperar_editor || fim 7 "o editor não respondeu em 6 min depois de aberto"
E=$(tail -n +"$N0" "$LOG_ED" | grep -a -c "error CS"); diga "editor aberto e compilado: error CS = $E"; [ "$E" = 0 ] || fim 12 "o patch não compilou ($E error CS)"
LV=$(livreGB); abaixo "$LV" 9 && fim 3 "livre ${LV} GB < 9 GB com o editor recém-aberto"; diga "livre ${LV} GB"
rm -f "$FLAG"; if [ "$SECO" != 1 ]; then ( while :; do l=$(livreGB); if [ -f "$T/.PARAR_MEMORIA" ] || abaixo "$l" 6.5; then echo "$(date +%T) livre=$l GB" > "$FLAG"; timeout 90 bash "$T/rs.sh" parar_play.cs 60 >/dev/null 2>&1; break; fi; sleep 5; done ) & VIGIA=$!; fi
guarda(){ [ -f "$FLAG" ] && fim 5 "guarda de memória: $(cat "$FLAG") — saí do Play"; [ $(( $(date +%s) - T0 )) -gt 760 ] && fim 6 "passou de 12,7 min de relógio"; return 0; }
# 3) Play por setores, conferência
MD5_CENA=$(md5 "$CENA"); N0=$(linha_log)
rs sem_gravar.cs 30 >/dev/null; rs play_on.cs 60 >/dev/null; sleep 25
r=""; for i in $(seq 1 20); do r=$(rs so_play.cs 20); echo "$r" | grep -q "play=True" && break; sleep 5; done
echo "$r" | grep -q "play=True" || fim 7 "Play não começou ($r)"; TPLAY=$(date +%s); diga "Play começou"
tail -n +"$N0" "$LOG_ED" | grep -a -q "ReeloCity inteira" && fim 9 "Editor.log: ReeloCity inteira — não medi"
for i in $(seq 1 12); do tail -n +"$N0" "$LOG_ED" | grep -a -q "virá em pedaços.*derivados em dia\|derivados em dia.*pedaços" && break; guarda; sleep 5; done
tail -n +"$N0" "$LOG_ED" | grep -a -q "virá em pedaços.*derivados em dia\|derivados em dia.*pedaços" || fim 9 "Editor.log sem 'derivados em dia … pedaços'"
rs fundo_on.cs 30 >/dev/null; rs continuar_sem_gravar.cs 40 >/dev/null; rs fundo_on.cs 30 >/dev/null
for i in $(seq 1 12); do guarda; r=$(rs db_entrar_cidade.cs 40); echo "$r" | grep -q "jogo=True" && break; sleep 10; done
echo "$r" | grep -q "jogo=True" || fim 7 "a cidade não entrou ($r)"
sleep 15; guarda; cp "$D/p06_leve.cs" "$T/ue/rs/p06tmp_leve.cs"; diga "$(rs p06tmp_leve.cs 30)"; rs db_modo_livre.cs 40 >/dev/null; rs fechar_dialogo.cs 30 >/dev/null
sed "s#@ARG@#ir#g" "$D/p06_confere.cs" > "$T/ue/rs/p06tmp_ir.cs"; sed "s#@ARG@#conferir#g" "$D/p06_confere.cs" > "$T/ue/rs/p06tmp_conf.cs"
diga "$(rs p06tmp_ir.cs 40)"; TP=$(date +%s)
while :; do guarda; sleep 5; c=$(rs p06tmp_conf.cs 40)
  if echo "$c" | grep -q "SETOR=ok" && echo "$c" | grep -q "TRAFEGO=sim" && ! echo "$c" | grep -q "CARROS=0 "; then diga "conferência ok em $(( $(date +%s) - TP )) s: $(echo "$c" | cut -c1-110)"; break; fi
  [ $(( $(date +%s) - TP )) -ge 150 ] && fim 8 "conferência falhou em 150 s: $c"; done
# 4) medida 150 + 150 s e fotos das rodas
sed "s#@ARG@#$ROT;300;$TOMA_A|$TOMA_B#g" "$D/p06_medir_regr.cs" > "$T/ue/rs/p06tmp_regr.cs"; diga "$(rs p06tmp_regr.cs 60)"
while :; do guarda; sleep 10; grep -q "^fim" "$D/andamento_p06.txt" 2>/dev/null && break; done
cat "$D/andamento_p06.txt" >> "$L"; grep -a "^${ROT}_arena[AB]: " "$D/andamento_p06.txt" > "$RES"
N=0; for t in arenaA arenaB; do [ -f "$D/medida_${ROT}_$t.csv" ] && N=$(( N + $(wc -l < "$D/medida_${ROT}_$t.csv") - 1 )); done
diga "MEDIU $N amostras em $(( $(date +%s) - TPLAY )) s de Play"
rs parar_play.cs 30 >/dev/null; sleep 6; TPLAY=0; { [ "$VIGIA" -gt 0 ] && kill "$VIGIA" 2>/dev/null; }
[ "$(md5 "$CENA")" = "$MD5_CENA" ] && diga "ReeloCity.unity não mudou (md5)" || diga "ATENÇÃO: ReeloCity.unity mudou no disco"
rs com_gravar.cs 30 >/dev/null; restaurar; rm -f "$T/ue/rs/p06tmp_"*.cs
C=$(criterios); RC=$?; echo "$C" | tee -a "$L"
# 5) fica se passar; desfaz se não
EVID=( "$L" "$RES" "$D/medida_${ROT}_arenaA.csv" "$D/medida_${ROT}_arenaB.csv" ); for f in "$R"/production/qa/evidence/pedidos_2026-11-23/p06_transito/${ROT}_*.png; do EVID+=( "$f" ); done
if [ "$RC" = 0 ]; then diga "FICA: todos os critérios passaram"; unity_fechar; diga "Unity fechado; $(( ($(date +%s) - T0) / 60 )) min"
  commitar "fix(transito): rodas do trânsito no chão (±8 mm) — CaminhaoBau/Furgao92/Hatch95 tinham a traseira esquerda 0,9–1,3 cm mais alta no modelo; chão pela máscara do ChaoMundo" "$TCS" "${EVID[@]}"
else desfazer_patch; unity_fechar; diga "DESFEITO e Unity fechado; $(( ($(date +%s) - T0) / 60 )) min"
  commitar "test(transito): vaga P06_RODAS — critérios não passaram, patch desfeito" "${EVID[@]}"; fi
diga "=== FIM (código $RC)"; exit $RC
