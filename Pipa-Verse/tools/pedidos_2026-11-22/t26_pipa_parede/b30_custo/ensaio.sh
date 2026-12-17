#!/bin/bash
# T26 b30 — ENSAIO do rodada_b30.sh FORA DO UNITY, com respostas gravadas (rodada_b30.sh --ensaio ARQ): prova que o shell só dá a
# medida por boa (código 0) com "RESTAURADO: sim" + "MEDIU n pares" (n >= 6) + linha final com número. Não abre nem chama o Unity,
# não lê trava/save, não grava nada fora de pastas temporárias e de b30_custo/ensaio_saida.txt.
#   bash ensaio.sh
# Casos (arquivos em b30_custo/ensaio/; os derivados são feitos em pasta temporária a partir do completo_8_pares.txt):
#   1 real_25-11_0744.txt ....... a saída REAL de hoje (1 par, "saiu do Play", linha final com número no formato antigo) -> código 1
#   2 completo_8_pares.txt ...... sintético, 8 pares, RESTAURADO: sim .............................................. -> código 0
#   3 nada ...................... a linha final nunca chega (só "EM ANDAMENTO") ...................... -> código 1 + reserva chamada
#   4 formato novo com 1 par .... "MEDIU 1 pares" + "CUSTO DAS MOLDURAS: NÃO MEDIDO — só 1 pares…" ................. -> código 1
#   5 completo sem RESTAURADO ... 8 pares mas "RESTAURADO: CONFERIR" ................................ -> código 1 + reserva chamada
#   6 5 pares com número ........ "MEDIU 5 pares" e linha final com número (não pode acontecer; o shell recusa assim mesmo) -> código 1
#   7 caso 2 em --unity-aberto-em-play ............................................................................ -> código 0
#   8 caso 1 em --unity-aberto-em-play ............................................................................ -> código 1
AQUI="$(cd "$(dirname "$0")" && pwd)"; E="$AQUI/ensaio"; S="$AQUI/ensaio_saida.txt"; TMP=$(mktemp -d); RUIM=0
sed 's/^MEDIU 8 pares/MEDIU 1 pares/; s/^CUSTO DAS MOLDURAS: .*/CUSTO DAS MOLDURAS: NÃO MEDIDO — só 1 pares válidos de 8 (mínimo 6): saiu do Play no meio da medição (limite 0,3) — INCONCLUSIVO, sem veredito/' "$E/completo_8_pares.txt" > "$TMP/novo_1_par.txt"
sed 's/^RESTAURADO: sim/RESTAURADO: CONFERIR/' "$E/completo_8_pares.txt" > "$TMP/sem_restaurado.txt"
sed 's/^MEDIU 8 pares/MEDIU 5 pares/' "$E/completo_8_pares.txt" > "$TMP/cinco_pares.txt"
: > "$S"
caso() {   # nº, descrição, código esperado, "reserva" ou "-", resto = argumentos do rodada_b30.sh
  local n="$1" d="$2" esp="$3" res="$4"; shift 4; local o c r=0 ok=OK
  o=$(bash "$AQUI/rodada_b30.sh" "$@" 2>&1); c=$?
  echo "$o" | grep -q "RESERVA CHAMADA" && r=1
  [ "$c" = "$esp" ] || ok=FALHOU
  if [ "$res" = reserva ]; then [ $r = 1 ] || ok=FALHOU; else [ $r = 0 ] || ok=FALHOU; fi
  [ $ok = OK ] || RUIM=$(( RUIM + 1 ))
  { echo "== CASO $n — $d: código $c (esperado $esp); reserva chamada: $( [ $r = 1 ] && echo sim || echo não) (esperado $( [ "$res" = reserva ] && echo sim || echo não)) => $ok"
    echo "$o" | grep "custo2:\|MEDIU\|NÃO VALE\|NÃO MEDIDO\|RESERVA\|== RESUMO\|== FECHAR\|saiu do Play:\|(ensaio)" | cut -c1-330 | sed 's/^/     /'; echo; } >> "$S"
  echo "caso $n: código $c (esperado $esp) => $ok"
}
caso 1 "saída REAL de 25/11 07:44 (1 par, saiu do Play)" 1 - --ensaio "$E/real_25-11_0744.txt"
caso 2 "completo, 8 pares, RESTAURADO: sim" 0 - --ensaio "$E/completo_8_pares.txt"
caso 3 "a linha final nunca chega" 1 reserva --ensaio nada
caso 4 "formato novo, MEDIU 1 pares, NÃO MEDIDO" 1 - --ensaio "$TMP/novo_1_par.txt"
caso 5 "8 pares mas RESTAURADO: CONFERIR" 1 reserva --ensaio "$TMP/sem_restaurado.txt"
caso 6 "MEDIU 5 pares com número na linha final" 1 - --ensaio "$TMP/cinco_pares.txt"
caso 7 "completo, chamado com --unity-aberto-em-play" 0 - --unity-aberto-em-play --ensaio "$E/completo_8_pares.txt"
caso 8 "saída real de hoje, com --unity-aberto-em-play" 1 - --unity-aberto-em-play --ensaio "$E/real_25-11_0744.txt"
echo "RESULTADO DO ENSAIO: $( [ $RUIM = 0 ] && echo 'TUDO OK (8 casos)' || echo "$RUIM FALHA(S)")" | tee -a "$S"
rm -rf "$TMP"
[ $RUIM = 0 ]
