#!/bin/bash
# 25/11/2026 (P02_V3). Com a trava do Unity na mão (quem chama pega e solta). Base: rodada9.sh (guarda de memória, save 5e2f, QualitySettings).
# Uso: rodada_v3.sh aplicar T S          → p02_v3_aplicar.cs fora do Play (cópia dos .mat em copia_v3/; "reverter" desfaz)
#      rodada_v3.sh medir GRUPO [CANDS]   → um Play só com o grupo (praca | laje | centro | longe | juntas); CANDS = "t:s,t:s"
# Roteiro da vaga (teto 25 min):
#   1) aplicar 0 0.45                         (obstáculos na escala do piso, Laje com material próprio, lisura da calçada)
#   2) medir praca "0:0.45,0.2:0.45,0.1:0.35"  → escolher o 1º candidato com (b) e (c) dentro em TODAS as vistas, às 12h e às 07:00
#   3) aplicar T S  (o escolhido)  → medir laje "0.3:S,0.15:S"  → medir centro → medir longe → medir juntas
#   4) se algum grupo reprovar: corrigir e repetir SÓ esse grupo até o teto
R="D:/Pipa Verse/Pipa-Verse"; T="$R/tools"; RS="$T/ue/rs"; P="$T/pedidos_2026-11-23/p02b_intertravado"; PP="$T/pedidos_2026-11-23/p02_pista_concreto"; MC="$PP/medidas"
SAVE="$(cygpath -m "$USERPROFILE")/AppData/LocalLow/Pipa Verse/Pipa Verse/save"; REF="$PP/save/jogador_5e2f.json"; MD5=5e2f9d401ff689a8586e90df1911060b
cd "$T"
source <(sed -n '/^rs()/,/^sair()/p' "$P/rodada.sh")
source <(sed -n '/^livre()/,/^  for i in \$(seq 1 60)/p' "$PP/rodada9.sh");
reiniciar() { local p=$(powershell -NoProfile "(Get-Process Unity -ErrorAction SilentlyContinue | Sort-Object WS -Desc | Select-Object -First 1).Id" | tr -d '\r')
  [ -n "$p" ] && { powershell -NoProfile "(Get-Process -Id $p).CloseMainWindow()" >/dev/null; for i in $(seq 1 36); do powershell -NoProfile "Get-Process -Id $p -ErrorAction SilentlyContinue" >/dev/null 2>&1 || break; sleep 5; done; }
  powershell -NoProfile "Start-Process 'C:/Program Files/Unity/Hub/Editor/6000.3.25f1/Editor/Unity.exe' -ArgumentList '-projectPath','\"D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63\"'"
  for i in $(seq 1 60); do r=$(rs so_play.cs 30); echo "$r" | grep -q "compilando=False" && break; sleep 15; done; echo "editor reiniciado ($r)"; }
semUnity() { [ -z "$(powershell -NoProfile "Get-Process Unity -ErrorAction SilentlyContinue | Select-Object -First 1 -ExpandProperty Id" | tr -d '\r')" ]; }
[ -f "$T/.PARAR_MEMORIA" ] && { echo "PARAR_MEMORIA presente: não começo"; exit 1; }
echo "== $(date +%T) rodada_v3 $* | livre $(livre) GB"; restaurar
case "$1" in
  aplicar)
    parar; semUnity && reiniciar
    sed "s#@ARG@#aplicar $2 $3#g" "$RS/p02_v3_aplicar.cs" > "$RS/p02tmp_v3a.cs"; echo "-- aplicar: $(rs p02tmp_v3a.cs 300)";;
  instalar)   # P02_V4: preenchimento da sombra (classe estática, sem MonoBehaviour); FORA do Play, com a trava; espera compilar
    parar; cp "$PP/PistaPreenchimento.cs" "$R/PipaVerse-Unity63/Assets/PipaVerse/Scripts/Mundo/PistaPreenchimento.cs"
    semUnity && reiniciar
    for i in $(seq 1 40); do sleep 6; r=$(rs so_play.cs 30); echo "$r" | grep -q "compilando=False" && break; done
    echo "-- instalado: $r"; grep -a "PistaPreenchimento.cs.*error" "$LOCALAPPDATA/Unity/Editor/Editor.log" | tail -3;;
  reverter)
    parar; semUnity && reiniciar
    sed "s#@ARG@#reverter#g" "$RS/p02_v3_aplicar.cs" > "$RS/p02tmp_v3a.cs"; echo "-- reverter: $(rs p02tmp_v3a.cs 300)";;
  medir)
    g="$2"; c="${3:-}"; pre="${g}_$(date +%H%M)"
    parar
    # V9: Unity FECHADO antes de medir a memória livre (na V8 o editor do setor anterior ainda estava aberto: 9,3 GB livres)
    p0=$(powershell -NoProfile "(Get-Process Unity -ErrorAction SilentlyContinue | Sort-Object WS -Desc | Select-Object -First 1).Id" | tr -d '
')
    [ -n "$p0" ] && { powershell -NoProfile "(Get-Process -Id $p0).CloseMainWindow()" >/dev/null; for i in $(seq 1 36); do powershell -NoProfile "Get-Process -Id $p0 -ErrorAction SilentlyContinue" >/dev/null 2>&1 || break; sleep 5; done; sleep 3; }
    # V9 (coordenador 25/11): entra no Play só com ≥ 10 GB livres medidos com o editor RECÉM-ABERTO; no Play, guarda aos 6,5 GB livres a cada 5 s
    reiniciar; echo "== $(date +%T) grupo $g candidatos [$c] | livre $(livre) GB (editor recém-aberto)"
    abaixo 10 && { echo "livre $(livre) GB < 10 com o editor recém-aberto: não começo o grupo $g"; exit 1; }
    entrar
    sed "s#@ARG@#$pre $g $c#g" "$RS/p02_v3_medir.cs" > "$RS/p02tmp_v3m.cs"
    r=$(rs p02tmp_v3m.cs 60); echo "-- $g: $r"
    # V8: o medidor não iniciou (ex.: Runtime Error da Laje na V7) → para na hora, sem esperar 15 min
    echo "$r" | grep -q '"result":"v3 iniciado' || { echo "!! $g: medidor NÃO iniciou — abortado (veja o Editor.log)"; sair; restaurar; rm -f "$RS"/p02tmp_v3*.cs; exit 1; }
    corte=""; for i in $(seq 1 180); do sleep 5   # ≤ 15 min (o 1º quadro espera o chão até 120 s)
      [ -f "$MC/v3_$pre.txt" ] && break
      [ -f "$T/.PARAR_MEMORIA" ] && { corte="PARAR_MEMORIA"; break; }
      abaixo 6.5 && { corte="livre $(livre) GB < 6,5"; break; }
    done
    [ -n "$corte" ] && echo "!! corte: $corte — saio do Play (parcial em v3_$pre.parcial.txt)"
    cat "$MC/v3_$pre.txt" 2>/dev/null || tail -40 "$MC/v3_$pre.parcial.txt" 2>/dev/null
    sair; restaurar;;
esac
rm -f "$RS"/p02tmp_v3*.cs
echo "== fim $(date +%T)"
