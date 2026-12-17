# P01 25/11 — ENSAIO A SECO da rodada_v4_etapas.sh: troca o Unity, a memória e o git por respostas GRAVADAS das rodadas anteriores.
# Carregado pela rodada quando SECO=1. Cenário em CENARIO=feliz | congelado | congelado_preso | nao_montou | corta1 | corta2 | real_1006 | sem_setor | real_0952 | preparo_lento | sem_jogador | sem_amostras | reelo_inteira | memoria | memoria_guarda |
#   compila_erro | aplicador_quebrado | gravou_cena.  Nada toca o Assets, o Editor.log de verdade, o save de verdade nem o git.
Q="$P/seco_rodada"; CENARIO="${CENARIO:-feliz}"
SECO_DIR="$Q/run_$CENARIO"; rm -rf "$SECO_DIR"; mkdir -p "$SECO_DIR/medidas" "$SECO_DIR/scripts" "$SECO_DIR/antes" "$SECO_DIR/rs"
M="$SECO_DIR/medidas"; MESTRE="$M/rodada_v4_mestre.txt"; FLAG="$M/.v4_guarda"; ESTADO="$M/v4_etapas.txt"
export AVALIAR_DIR="$(cygpath -w "$M")"
for f in $ARQS; do cp "$SCR/$f.cs" "$SECO_DIR/scripts/"; done; SCR="$SECO_DIR/scripts"     # os aplicadores mexem na cópia
cp "$P/medidas"/v3_*_log.txt "$P/medidas"/v3_*_quadros.csv "$M/" 2>/dev/null                   # a V3 de verdade, para comparar
LOG_ED="$SECO_DIR/Editor.log"; echo "[seco] Editor.log falso" > "$LOG_ED"
SAVE="$SECO_DIR/jogador.json"; cp "$P/save/jogador_eduardo.json" "$SAVE"
CENA="$SECO_DIR/ReeloCity.unity"; echo "cena" > "$CENA"
RSD_REAL="$RSD"; RSD="$SECO_DIR/rs"; cp "$RSD_REAL/p01_pista_teste.cs" "$RSD/"
ESTADO_PLAY="$SECO_DIR/play"; echo False > "$ESTADO_PLAY"; ETAPAS_APLICADAS="$SECO_DIR/aplicadas"; : > "$ETAPAS_APLICADAS"
[ "$CENARIO" = real_0952 ] || sleep() {                   # o ensaio não espera de verdade (no real_0952 espera, com o relógio de verdade); no "preparo_lento" a 1ª amostra só sai na 6ª espera (como no jogo: 8 s de preparo + ~5 s)
  [ -f "$SECO_DIR/pendente" ] || return 0
  local n; n=$(( $(cat "$SECO_DIR/pendente") + 1 )); echo $n > "$SECO_DIR/pendente"
  [ "$n" -ge 6 ] && { mv "$SECO_DIR/pendente_amostras" "$(cat "$SECO_DIR/pendente_alvo")"; rm -f "$SECO_DIR/pendente"; }; return 0; }
unity_fechar() { echo "[seco] fecha o editor" >> "$LOG_ED"; }
unity_abrir() { echo "[seco] abre o editor" >> "$LOG_ED"; rm -f "$SECO_DIR/corte_ativo"; }   # editor reaberto = memória limpa
livreGB() { [ -f "$SECO_DIR/corte_ativo" ] && { echo 6.0; return; }; case "$CENARIO" in memoria) echo 8.5;; memoria_ok) echo 9.2;; memoria_guarda) [ -f "$SECO_DIR/caso1" ] && echo 6.0 || echo 14.0;; *) echo 14.2;; esac; }
python_ap() {
  [ "$CENARIO" = aplicador_quebrado ] && [ "$1" = aplicar_v8d.py ] && { echo "ERRO RampaSuperficie.cs: 0x (simulado)"; return 1; }
  echo "$1" >> "$ETAPAS_APLICADAS"; PYTHONIOENCODING=utf-8 python "$P/$1" "$(cygpath -w "$SCR")" "$(cygpath -w "$SECO_DIR/antes")"
}
commitar() { diga "(seco) commit: $(echo "$1" | head -1)"; }
cong() { case "$CENARIO" in congelado|congelado_preso) [ -f "$SECO_DIR/livre" ] && echo nao || echo sim;; *) echo nao;; esac; }
cong_por() { [ "$(cong)" = sim ] && echo "dialogo=sim,emCena=False,emMissao=True" || echo "dialogo=nao,emCena=False,emMissao=False"; }
rs() {
  local s=$1
  case "$s" in
    so_play.cs) echo "\"result\":\"play=$(cat "$ESTADO_PLAY") compilando=False\"";;
    db_modo_livre.cs) [ "$CENARIO" = congelado_preso ] || touch "$SECO_DIR/livre"   # a resposta real dos outros roteiros de hoje
      echo '"result":"antes emPrologo=False EmMissao=True EmCena=False dialogo=True | depois livre=True caes=True fase=Livre"';;
    fechar_dialogo.cs) echo '"result":"aberto=False"';;
    sem_gravar.cs|fundo_on.cs|continuar_sem_gravar.cs) echo '"result":"ok"';;
    play_on.cs) echo True > "$ESTADO_PLAY"
      if [ "$CENARIO" = reelo_inteira ]; then echo "[Carga] ReeloCity inteira (editor: ...)" >> "$LOG_ED"
      else echo "[Cidade] Play pela cena aberta; a cidade virá em pedaços pelo Addressables — derivados em dia (gerados 23/11/2026 16:57, 1085 cenas)" >> "$LOG_ED"; fi
      [ "$CENARIO" = gravou_cena ] && echo "gravada" >> "$CENA"
      echo '"result":"play (pela fila)"';;
    parar_play.cs) echo False > "$ESTADO_PLAY"; echo '"result":"stop"';;
    recompilar.cs) [ "$CENARIO" = compila_erro ] && grep -q aplicar_v8d "$ETAPAS_APLICADAS" && ! grep -q "erro-dado" "$SECO_DIR/aplicadas" && { echo "Assets/PipaVerse/Scripts/RampaSuperficie.cs(1,1): error CS1002: ; expected" >> "$LOG_ED"; echo erro-dado >> "$ETAPAS_APLICADAS"; }
      echo '"result":"ok"';;
    db_entrar_cidade.cs) echo '"result":"jogo=True"';;
    p01_ir_pista.cs) local k; k=$(( $(cat "$SECO_DIR/ir" 2>/dev/null || echo 0) + 1 )); echo $k > "$SECO_DIR/ir"
      [ "$CENARIO" = mudo ] && return 0
      if { [ "$CENARIO" = real_1006 ] && [ $k -lt 8 ]; } || [ "$CENARIO" = sem_setor ]; then echo '"result":"pista ok; nivel=0; desligados=1; reservado=3397 MB; vila=AINDA; perto=Perto_-1_0,Perto_0_0,Perto_0_1"'
      else echo '"result":"pista ok; nivel=0; desligados=0; reservado=5003 MB; vila=fora; perto=Perto_13_1,Perto_13_2,Perto_12_1"'; fi;;
    p01_confere_inicio.cs) local k2; k2=$(cat "$SECO_DIR/ir" 2>/dev/null || echo 0); local jg=sim
      [ "$CENARIO" = sem_jogador ] && jg=nao
      if { [ "$CENARIO" = real_1006 ] && [ $k2 -lt 8 ]; } || [ "$CENARIO" = sem_setor ]; then echo "\"result\":\"PISTA=ausente CHAO=Terreno_0_0 JOGADOR=$jg SKATE=$jg PEDALAR=$jg CONGELADO=$(cong) POR=$(cong_por) CARGA=fechada CENA=- PECAS=0\""
      else echo "\"result\":\"PISTA=ok CHAO=Skate_deck JOGADOR=$jg SKATE=$jg PEDALAR=$jg CONGELADO=$(cong) POR=$(cong_por) CARGA=fechada CENA=Perto_13_1 PECAS=10\""; fi;;
    p01tmp_teste.cs)
      local arg nome base src; arg=$(grep -o 'const string ARG = "[^"]*"' "$RSD/p01tmp_teste.cs" | sed 's/.*= "//; s/"$//'); nome=${arg%% *}
      touch "$SECO_DIR/caso1"; local nc; nc=$(( $(cat "$SECO_DIR/ncasos" 2>/dev/null || echo 0) + 1 )); echo $nc > "$SECO_DIR/ncasos"
      # corta1: a guarda corta UMA vez (no 5º caso, etapa A); corta2: corta a etapa B nas duas tentativas
      [ "$CENARIO" = corta1 ] && [ "$nc" = 5 ] && [ ! -f "$SECO_DIR/cortou1" ] && { touch "$SECO_DIR/corte_ativo" "$SECO_DIR/cortou1"; }
      # corta2: a guarda corta NO MEIO de todo caso da etapa B (as duas tentativas): amostra sai, o log não, a guarda acende
      if [ "$CENARIO" = corta2 ] && { [ "$nome" = v4_bike_quarter_sul_zn_W_4_lado ] || [ "$nome" = v4_bike_bowl_xp_WSP_3_lado ]; }; then
        touch "$SECO_DIR/corte_ativo" "$FLAG"; echo 1 > "$M/${nome}_amostras.txt"; echo '"result":"teste iniciado"'; return 0; fi
      base=${nome#v4pre_}; base=${base#v4_}; base=${base#p01s_}; base=${base#p01s2_}; base=${base#p01s3_}; base=${base#p01s4_}
      src=""; for c in "$P/medidas/v3_${base}" "$P/medidas/v3_V6_falhas/v3_${base}" "$P/medidas/v2_${base}" "$P/medidas/final8_${base}"; do [ -f "${c}_log.txt" ] && { src=$c; break; }; done
      if [ -z "$src" ]; then local g; g=$(ls "$P/medidas"/v3_"${base%_*}"_*_log.txt "$P/medidas"/v2_"${base%_*}"_*_log.txt "$P/medidas"/final8_"${base%_*}"_*_log.txt 2>/dev/null | head -1); [ -n "$g" ] && src=${g%_log.txt}; fi   # mesma corrida com outra câmera
      if [ "$CENARIO" = nao_montou ]; then   # a resposta REAL da vaga de 12:30 (log do caso, sem amostra)
        sed "s/RESUMO [^:]*:/RESUMO ${nome}:/" "$P/medidas/p01s_abortada_1230/p01s_skate_funbox_xp_W_10_lado_log.txt" > "$M/${nome}_log.txt"
        cp "$P/medidas/p01s_abortada_1230/p01s_skate_funbox_xp_W_10_lado_quadros.csv" "$M/${nome}_quadros.csv"; echo '"result":"teste iniciado"'; return 0; fi
      if [ "$CENARIO" != sem_amostras ] && [ -n "$src" ]; then
        [ "$CENARIO" = real_0952 ] || { cp "${src}_quadros.csv" "$M/${nome}_quadros.csv"; sed "s/RESUMO [^:]*:/RESUMO ${nome}:/" "${src}_log.txt" > "$M/${nome}_log.txt"; }
        if [ "$CENARIO" = real_0952 ]; then   # a vaga de 09:51: a 1ª amostra saiu 13 s depois do teste iniciado (8 s de preparo + ~5 s); o log ~30 s depois
          ( command sleep 13; echo 1 > "$M/${nome}_amostras.txt"; command sleep 17; cp "${src}_quadros.csv" "$M/${nome}_quadros.csv"; sed "s/RESUMO [^:]*:/RESUMO ${nome}:/" "${src}_log.txt" > "$M/${nome}_log.txt" ) &
        elif [ "$CENARIO" = preparo_lento ]; then echo $(( $(wc -l < "${src}_quadros.csv") - 1 )) > "$SECO_DIR/pendente_amostras"; echo "$M/${nome}_amostras.txt" > "$SECO_DIR/pendente_alvo"; echo 0 > "$SECO_DIR/pendente"
        else echo $(( $(wc -l < "${src}_quadros.csv") - 1 )) > "$M/${nome}_amostras.txt"; fi
      fi
      echo '"result":"teste iniciado"';;
    *) echo '"result":"ok"';;
  esac
}
