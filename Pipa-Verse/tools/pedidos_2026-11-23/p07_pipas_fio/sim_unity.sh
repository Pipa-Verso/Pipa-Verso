#!/bin/bash
# Simulador das respostas do Unity (rs.sh) para testar os roteiros de vaga A SECO. Usa respostas gravadas das vagas B8/B9/B10
# (medidas/sim/*.txt: resumos reais do p07_medir; corpos.txt real do p07_corpos). Uso: bash sim_unity.sh <script.cs> <timeout>
# (LACO_bom.txt/FORA.txt = o LACO9 real da B10 com a volta em 95 s em vez de 132 s, para o caminho feliz; laco_lento usa o real)
# SIM_FALHA: laco_lento | nome_vazio (p07_corpos sem ninguém) | corpo (ninguém com corpo montado) | voando (ninguém voando) | zero (medidor com
#            0 quadros) | laco_sem_crianca (p07_laco não acha) | braco_zero (CRU/BASE/PUX com 0 quadros) | cr (nome com CR = não compila)
#            | carretel_inativo (CRU9P real da B14: criança sem pipa no ar, carretel inativo, 0 quadros)
# Caso real da B14 (teto curto: laço/fora/pegada não cabem): TETO_S=200 → têm de sair "NÃO RODOU … não montado" sem chamar p07_laco/p07_fora_malha.
P="D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-11-23/p07_pipas_fio"; R="D:/Pipa Verse/Pipa-Verse/tools/ue/rs"
S="$P/medidas/sim"; O="$P/medidas/sim_saida"; mkdir -p "$O"; EST="$O/.estado_play"
ok() { printf '{"success":true,"result":"%s"}\n' "$1"; }
case "$1" in
  p07_compilar.cs) ok "compilando=False play=$(cat "$EST" 2>/dev/null || echo False) Desenroscando=True erros_console=0 falhou=False";;
  play_on.cs) echo True > "$EST"; ok "play (pela fila)";;
  so_play.cs) ok "play=$(cat "$EST" 2>/dev/null || echo False) compilando=False";;
  parar_play.cs) echo False > "$EST"; ok "parando";;
  db_entrar_cidade.cs) ok "jogo=True";;
  p07_estado.cs) ok "total=150 voando=20";;
  db_modo_livre.cs) ok "livre=True";;
  p07_play_leve.cs) ok "PLAY LEVE";;
  p07_corpos.cs)
    case "$SIM_FALHA" in
      nome_vazio) : > "$O/corpos.txt";;
      corpo) sed -E 's/^([^|]*)\|[^|]*\|/\1|(corpo não montado)|/' "$S/corpos.txt" > "$O/corpos.txt";;
      voando) sed -E 's/\|Voando\|/|Guardada|/' "$S/corpos.txt" > "$O/corpos.txt";;
      *) cp "$S/corpos.txt" "$O/corpos.txt";;
    esac; ok "corpos: $(grep -c . "$O/corpos.txt") linhas";;
  p07_medir_r.cs)
    A=$(grep -o 'var a = "[^"]*"' "$R/p07_medir_r.cs" | head -1 | sed 's/var a = "//; s/"$//')
    if grep -q $'\r' "$R/p07_medir_r.cs" || [ "$SIM_FALHA" = cr ]; then echo '{"success":false,"error":"Compilation Failed","message":"Invalid expression term |"}'; exit 0; fi
    IFS='|' read -r ROT DUR BX PT NOME VIG <<< "$A"
    case "$ROT" in CONF9_tp) F="";; CONF9*|BASE9*) F=BASE;; CRU9P*) F=CRUP; [ "$SIM_FALHA" = carretel_inativo ] && F=CRUP_inativo;; CRU9*) F=CRU;; PUX9*) F=PUX;; LACO9*) F=LACO_bom; [ "$SIM_FALHA" = laco_lento ] && F=LACO;; FORA9*) F=FORA;; *) F="";; esac
    if [ -n "$F" ]; then
      ORIG=$(grep -m1 -o "CORPO [^:]*" "$S/$F.txt" | sed 's/CORPO //')
      ZERO=0; [ "$SIM_FALHA" = zero ] && [[ "$ROT" == CONF9* || "$ROT" == BASE9C* ]] && ZERO=1
      [ "$SIM_FALHA" = braco_zero ] && [[ "$ROT" == CRU9_* || "$ROT" == BASE9_* || "$ROT" == PUX9* ]] && ZERO=1
      if [ $ZERO = 1 ]; then
        grep -v "PELE voltas" "$S/$F.txt" | sed "s/${ORIG:-@@}/$NOME/g; s/@NOME@/$NOME/g" > "$O/${ROT}_resumo.txt"
      else sed "s/${ORIG:-@@}/$NOME/g; s/@NOME@/$NOME/g" "$S/$F.txt" > "$O/${ROT}_resumo.txt"; fi
      # o corpo da criança é o do corpos.txt (as respostas gravadas são de 1 criança só)
      CP=$(grep "^$NOME|" "$O/corpos.txt" 2>/dev/null | head -1 | cut -d'|' -f2); [ -n "$CP" ] && sed -i "s/CORPO $NOME: .*/CORPO $NOME: $CP/" "$O/${ROT}_resumo.txt"
    else echo "== $ROT (simulado)" > "$O/${ROT}_resumo.txt"; fi
    ok "rodando '$ROT' por $DUR s";;
  p07_provocar_r.cs) N=$(grep -o '"[^"]*"\.Split' "$R/p07_provocar_r.cs" | head -1 | cut -d'|' -f2 | tr -d '".Split'); ok "$N: enroscou de propósito no cabo (simulado)";;
  p07_laco_r.cs) echo laco >> "$O/.montados"; [ "$SIM_FALHA" = laco_sem_crianca ] && ok "criança Arthur não achada" || ok "Arthur posto em (-27.9, 6.0, -12.1); posta a 6,0 m do gancho (simulado)";;
  p07_fora_malha_r.cs) echo fora >> "$O/.montados"; ok "posta FORA da malha (simulado)";;
  p07_npc_clipes_r.cs) ok "ClipesPipaNpc.Ativo=$(grep -o '"[01]" == "1"' "$R/p07_npc_clipes_r.cs" | head -c 3 | tr -d '"')";;
  p07_pegada_r.cs) ok "AjustePegadaNpc=(simulado)";;
  *) ok "(simulado: $1)";;
esac
