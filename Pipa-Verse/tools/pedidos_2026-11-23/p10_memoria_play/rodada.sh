#!/bin/bash
# 24/11/2026 (P10 memória do Play). NUNCA RODOU. Rodadas curtas de medida (≤ 10 min, 1 setor = onde o save põe o jogador: Vila,
# célula 0_1), com guarda pela memória LIVRE do PC (sai do Play a 6,5 GB livres ou com tools/.PARAR_MEMORIA), tudo gravado em disco
# a cada amostra (medidas/<rotulo>_serie.csv) e retomada (medidas/feito.txt: etapa já feita é pulada; apagar a linha para refazer).
# Quem chama já tem a trava (tools/.trava_unity/dono.txt com P10) e o Unity aberto FORA do Play, recém-reiniciado.
# Uso:
#   bash rodada.sh base         editor parado 30 s (antes de qualquer Play)                        -> editor_parado
#   bash rodada.sh A            UM Play: 240 s com a limpeza por tempo desligada + 240 s ligada     -> vila_A_antes, vila_A_depois
#                               (precisa do patch A aplicado: python aplicar.py --aplicar --partes A)
#   bash rodada.sh B antes      Play com raio 0 (cria todos), 120 s depois da entrada               -> entrada_B_antes
#   bash rodada.sh B depois     Play com raio 150 m (patch B aplicado), 120 s                       -> entrada_B_depois
#   bash rodada.sh C            Play com o diagnóstico ligado ANTES de entrar na cidade (patch C)   -> linhas "[Setores] carga LONGE" em medidas/C_cargas_longe.txt
#   bash rodada.sh sair         sai do Play e confere o save
# Entre uma rodada e outra: sair do Play e REINICIAR o editor (ele não devolve a memória). Comparar: medidas/<rotulo>_resumo.txt.
T="D:/Pipa Verse/Pipa-Verse/tools"; RS="$T/ue/rs"; W="$T/pedidos_2026-11-23/p10_memoria_play"; M="$W/medidas"
SAVE="$(cygpath -m "$USERPROFILE")/AppData/LocalLow/Pipa Verse/Pipa Verse/save/jogador.json"; MD5_EDUARDO=5e2f9d401ff689a8586e90df1911060b
LIVRE_MIN=6.5
mkdir -p "$M" "$W/save"; cd "$T" || exit 1
rs() { timeout $(( ${2:-60} + 40 )) bash rs.sh "$1" "${2:-60}" 2>&1 | grep -o '"result":"[^"]*"\|"error":"[^"]*"\|error CS[^"]*' | head -3; }
arg() { sed "s#@ARG@#$2#g" "$RS/$1" > "$RS/p10tmp_${1}"; rs "p10tmp_${1}" "${3:-60}"; }   # arg <script.cs> "<ARG>" [timeout]
livre() { powershell -NoProfile -Command "[math]::Round((Get-CimInstance Win32_OperatingSystem).FreePhysicalMemory/1MB,1).ToString([cultureinfo]::InvariantCulture)" | tr -d '\r'; }
pode() {   # 0 = pode seguir
  [ -e "$T/.PARAR_MEMORIA" ] && { echo "PARAR_MEMORIA presente"; return 1; }
  l=$(livre); awk -v l="$l" -v m="$LIVRE_MIN" 'BEGIN{exit !(l+0 > m+0)}' || { echo "memória livre $l GB <= $LIVRE_MIN GB"; return 1; }
  return 0
}
sair() { rs parar_play.cs 30; sleep 10; echo "save: $(md5sum "$SAVE" | cut -c1-32) (do Eduardo: $MD5_EDUARDO)"; }
guarda() {   # guarda <segundos>: espera conferindo a memória a cada 5 s; estourou = sai do Play e encerra (o que foi medido já está no disco)
  fim=$(( $(date +%s) + $1 ))
  while [ "$(date +%s)" -lt "$fim" ]; do
    mot=$(pode) || { echo "$(date +%H:%M:%S) GUARDA: $mot — saindo do Play" | tee -a "$M/guarda.txt"; sair; exit 9; }
    sleep 5
  done
}
feito() { grep -qx "$1" "$M/feito.txt" 2>/dev/null; }
marca() { echo "$1" >> "$M/feito.txt"; }
exige() {
  grep -q "P10" "$T/.trava_unity/dono.txt" 2>/dev/null || { echo "RECUSADO: a trava do Unity não é do P10"; exit 3; }
  mot=$(pode) || { echo "RECUSADO: $mot"; exit 3; }
}
entrar() {   # entrar [diag]: Play pela cena aberta, cidade por setores, sem gravar, mundo livre (mesma sequência do P09)
  cp "$SAVE" "$W/save/jogador_$(date +%H%M%S).json"; echo "save antes: $(md5sum "$SAVE" | cut -c1-32)"
  r=$(rs so_play.cs 20)
  if ! echo "$r" | grep -q "play=True"; then
    rs sem_gravar.cs 30; rs play_on.cs 30; guarda 25
    for i in $(seq 1 20); do r=$(rs so_play.cs 20); echo "$r" | grep -q "play=True" && break; guarda 5; done; echo "play: $r"
    rs fundo_on.cs 30; guarda 3
    [ "$1" = diag ] && echo "diag: $(arg p10_leve.cs '||1' 30)"
    for i in $(seq 1 30); do r=$(rs db_entrar_cidade.cs 40); echo "$r" | grep -q "jogo=True" && break; guarda 8; done; echo "cidade: $r"
    guarda 15; rs continuar_sem_gravar.cs 40; guarda 25; rs fundo_on.cs 30; rs db_modo_livre.cs 40; guarda 8; rs db_modo_livre.cs 40
  fi
}
medir() {   # medir <rotulo> <segundos> [modo]
  feito "$1" && { echo "$1: já feito (medidas/feito.txt) — pulado"; return; }
  echo "$(date +%H:%M:%S) $1: $(arg p10_mem.cs "$1|$2|5|${3:-play}" 60)"; guarda $(( $2 + 20 ))
  echo "$(arg p10_mem.cs ler 30)" | sed 's/\\n/\n/g' | head -20; [ -f "$M/$1_resumo.txt" ] && marca "$1"
}
case "$1" in
  base)  exige; medir editor_parado 30 editor;;
  A)     exige; feito vila_A_depois && { echo "A: já feita"; exit 0; }
         entrar; guarda 20
         echo "patch A desligado: $(arg p10_leve.cs '|0|' 30)";  medir vila_A_antes 240
         echo "patch A ligado:    $(arg p10_leve.cs '|60|' 30)"; medir vila_A_depois 240
         echo "estado: $(arg p10_leve.cs ver 30)"; sair;;
  B)     exige; rot="entrada_B_$2"; [ "$2" = antes ] && raio=0 || raio=150
         feito "$rot" && { echo "$rot: já feita"; exit 0; }
         echo "raio: $(arg p10_leve.cs "$raio||" 30)"
         entrar; medir "$rot" 120; echo "estado: $(arg p10_leve.cs ver 30)"; arg p10_leve.cs '0||' 30 >/dev/null; sair;;
  C)     exige; feito C_cargas_longe && { echo "C: já feita"; exit 0; }
         entrar diag; guarda 40
         grep -a "\[Setores\] carga LONGE" "$LOCALAPPDATA/Unity/Editor/Editor.log" | cut -c1-600 > "$M/C_cargas_longe.txt"
         echo "$(wc -l < "$M/C_cargas_longe.txt") cargas a mais de 150 m do jogador -> medidas/C_cargas_longe.txt"; marca C_cargas_longe; sair;;
  sair)  sair;;
  *)     sed -n 2,17p "$0"; exit 2;;
esac
