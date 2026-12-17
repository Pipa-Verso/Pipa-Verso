#!/bin/bash
# 24/11/2026 17:30 (P02, ORDEM_24-11_1720: rodada À PROVA DE QUEDA). Com a trava do Unity na mão (quem chama pega e solta).
# Uso: rodada7.sh [grupos...]   grupos: praca | longe | vila | laje | centro   (padrão: os 5, nesta ordem)
#  - UM setor (grupo) por Play; editor REINICIADO entre grupos; cada grupo ≤ 10 min (3 tintas × vistas do grupo).
#  - RETOMADA: grupo com medidas/it_<g>.txt contendo "fim: ok" é pulado; o log parcial (it_<g>.parcial.txt) é gravado a cada vista.
#  - GUARDA (REGRAS.md): memória LIVRE do PC medida a cada 5 s; abaixo de 6,5 GB (ou tools/.PARAR_MEMORIA) sai do Play e para.
#  - Save do Eduardo (md5 5e2f…) e QualitySettings restaurados no INÍCIO (se a rodada anterior morreu no meio) e no FIM de cada grupo.
#  - Commit por caminho (sem push) ao fim de cada grupo: o log e as fotos do grupo.
#  - MODO LEVE dentro do p02_tinta_iter.cs: streaming nível 0 e sem multidão/trânsito; ABORTA se o perfil mínimo estiver ativo.
R="D:/Pipa Verse/Pipa-Verse"; T="$R/tools"; RS="$T/ue/rs"; P="$T/pedidos_2026-11-23/p02b_intertravado"; PP="$T/pedidos_2026-11-23/p02_pista_concreto"; MC="$PP/medidas"
EV="production/qa/evidence/pedidos_2026-11-23/p02_pista_concreto"
SAVE="$(cygpath -m "$USERPROFILE")/AppData/LocalLow/Pipa Verse/Pipa Verse/save"; REF="$PP/save/jogador_5e2f.json"; MD5=5e2f9d401ff689a8586e90df1911060b
cd "$T"
source <(sed -n '/^rs()/,/^sair()/p' "$P/rodada.sh")
livre() { powershell -NoProfile "[math]::Round((Get-CimInstance Win32_OperatingSystem).FreePhysicalMemory/1MB,2)" | tr -d '\r' | tr , .; }
abaixo() { awk "BEGIN{exit !($(livre) < $1)}"; }
restaurar() {   # save + QualitySettings
  [ "$(md5sum "$SAVE/jogador.json" | cut -c1-32)" = "$MD5" ] || { cp -p "$REF" "$SAVE/jogador.json"; echo "save restaurado da cópia 5e2f"; }
  cmp -s "$SAVE/jogador.json" "$REF" && echo "save OK (5e2f)" || echo "ATENÇÃO: save diferente da cópia 5e2f"
  (cd "$R" && git diff --quiet -- PipaVerse-Unity63/ProjectSettings/QualitySettings.asset || { git checkout -- PipaVerse-Unity63/ProjectSettings/QualitySettings.asset; echo "QualitySettings restaurado"; }); }
reiniciar() { local p=$(powershell -NoProfile "(Get-Process Unity -ErrorAction SilentlyContinue | Sort-Object WS -Desc | Select-Object -First 1).Id" | tr -d '\r')
  [ -n "$p" ] && { powershell -NoProfile "(Get-Process -Id $p).CloseMainWindow()" >/dev/null; for i in $(seq 1 36); do powershell -NoProfile "Get-Process -Id $p -ErrorAction SilentlyContinue" >/dev/null 2>&1 || break; sleep 5; done; }
  powershell -NoProfile "Start-Process 'C:/Program Files/Unity/Hub/Editor/6000.3.25f1/Editor/Unity.exe' -ArgumentList '-projectPath','\"D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63\"'"
  for i in $(seq 1 60); do r=$(rs so_play.cs 30); echo "$r" | grep -q "compilando=False" && break; sleep 15; done; echo "editor reiniciado ($r)"; }
commitar() {   # $1 = grupo; só os resultados do grupo (log + fotos)
  (cd "$R" && N=$(git log -1 --format=%an) && E=$(git log -1 --format=%ae) && git add -- "tools/pedidos_2026-11-23/p02_pista_concreto/medidas/it_$1.txt" $EV/it_$1_t*.png 2>/dev/null &&
   git -c user.name="$N" -c user.email="$E" commit -q -m "test(pista): medida de cor da pista de concreto, grupo $1 (P02)" -m "Task: pedidos-2026-11-23 P02" -m "Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>" -- "tools/pedidos_2026-11-23/p02_pista_concreto/medidas/it_$1.txt" $EV/it_$1_t*.png && git log --oneline -1) || echo "commit do grupo $1: nada a commitar"; }
echo "== $(date +%T) rodada9 (final P02) $* | livre $(livre) GB"; restaurar
GRUPOS="${*:-praca longe centro laje}"
# cantoneira/coping de metal fosco com a compensação do concreto (fora do Play), antes de medir
parar; [ -z "$(powershell -NoProfile "Get-Process Unity -ErrorAction SilentlyContinue | Select-Object -First 1 -ExpandProperty Id" | tr -d '')" ] && reiniciar
echo "-- metal: $(rs p02_metal_fix.cs 120)"
for g in $GRUPOS; do
  if grep -q "^fim: ok" "$MC/fn_$g.txt" 2>/dev/null; then echo "-- $g: já medido (retomada), pulo"; continue; fi
  parar; abaixo 8 && { echo "livre $(livre) GB < 8: não começo o grupo $g"; break; }
  reiniciar; echo "== $(date +%T) grupo $g | livre $(livre) GB"
  entrar
  sed "s#@ARG@#$g $g#g" "$RS/p02_final.cs" > "$RS/p02tmp_iter.cs"; rm -f "$MC/fn_$g.txt"
  echo "-- $g: $(rs p02tmp_iter.cs 60)"
  corte=""; for i in $(seq 1 120); do sleep 5   # ≤ 10 min
    [ -f "$MC/fn_$g.txt" ] && break
    [ -f "$T/.PARAR_MEMORIA" ] && { corte="PARAR_MEMORIA"; break; }
    abaixo 6.5 && { corte="livre $(livre) GB < 6,5"; break; }
  done
  [ -n "$corte" ] && echo "!! corte: $corte — saio do Play (log parcial em it_$g.parcial.txt)"
  cat "$MC/fn_$g.txt" 2>/dev/null || tail -30 "$MC/it_$g.parcial.txt" 2>/dev/null
  sair; restaurar
  [ -n "$corte" ] && break
  true
done
echo "== fim $(date +%T)"
