# Ensaio a seco da vaga P06_RODAS: troca Unity, rs, memória, Editor.log, TrafegoCidade.cs, cena e save por respostas gravadas.
# Nada toca o Assets nem o Unity. CENARIO=passa (padrão) | rodas_falha | compila_falha | conf_falha
SD="$D/seco"; CENARIO="${CENARIO:-passa}"; mkdir -p "$SD/ev"
TCS="$SD/TrafegoCidade.cs"; cp "$ANTES" "$TCS"; LOG_ED="$SD/Editor.log"; : > "$LOG_ED"; CENA="$SD/cena.unity"; echo cena > "$CENA"
SAVE="$SD/save.json"; echo save > "$SAVE"; MD5_SAVE=$(md5sum < "$SAVE" | cut -c1-32); L="$SD/log.txt"; RES="$SD/resumo.txt"; : > "$L"
PLAY=0
unity_fechar(){ echo "(seco) unity fechado" >> "$L"; }
unity_abrir(){ echo "(seco) unity aberto" >> "$L"; if [ "$CENARIO" = compila_falha ]; then echo "Assets/x.cs(1,1): error CS1002: ; esperado" >> "$LOG_ED"; fi; }
livreGB(){ echo 12.0; }
sleep(){ :; }
rs(){ local n; n=$(basename "$1" .cs)
  case "$n" in
    so_play) echo "\"result\":\"play=$([ $PLAY = 1 ] && echo True || echo False) compilando=False\"";;
    play_on) PLAY=1; echo "[Cidade] Play pela cena aberta; a cidade virá em pedaços pelo Addressables — derivados em dia (seco)" >> "$LOG_ED"; echo '"result":"play"';;
    parar_play) PLAY=0; echo '"result":"stop"';;
    db_entrar_cidade) echo '"result":"jogo=True"';;
    p06tmp_conf) [ "$CENARIO" = conf_falha ] && echo '"result":"JOGADOR=sim SETOR=nao TRAFEGO=sim CARROS=0 "' || echo '"result":"JOGADOR=sim SETOR=ok celula=8_-3 faltam=0 TRAFEGO=sim CARROS=3 total=28"';;
    p06tmp_regr)
      local rp=0.4 rf=0; [ "$CENARIO" = rodas_falha ] && { rp=1.3; rf=200; }
      for t in arenaA arenaB; do { echo "t;vista"; for i in $(seq 1 1500); do echo "$i;2"; done; } > "$D/medida_rodas_$t.csv"; done
      { echo "inicio seco"
        echo "rodas_arenaA: quadro_medio_ms=40 amostras=1500 (150 s) vista_max=5 vista_media=1.9 amostras>6=0 hist[1:2] folga_min=0.4 m () amostras_pen>1cm=0 pen_max=0.000 m () parado_max_na_vista=8.0 s amostras_com_parado>10s_na_vista=0 reciclagens=3 orc: x parado_sem_motivo_max_na_vista=0.0 s maior_parado_na_vista=8.0 s [Trafego_Kia_05 Regra(legítima) em (370,-120)] fora_do_ponto=0 duracao_s=150 rodas_medidas=0 roda_pior_cm=0.0 () rodas_flutuando=0 rodas_enterradas=0 pares_malha_medidos=0 pecas_sem_leitura=0 amostras_malha_dentro=0 malha_max_vertices=0 () amostras_atravessa_gente_poste=0 atravessa_max=0.000 m ()"
        echo "rodas_arenaB: quadro_medio_ms=40 amostras=1500 (150 s) vista_max=6 vista_media=1.9 amostras>6=0 hist[1:2] folga_min=0.4 m () amostras_pen>1cm=0 pen_max=0.000 m () parado_max_na_vista=9.0 s amostras_com_parado>10s_na_vista=0 reciclagens=3 orc: x parado_sem_motivo_max_na_vista=2.0 s maior_parado_na_vista=9.0 s [Trafego_Fusca_03 Regra(legítima) em (610,-130)] fora_do_ponto=0 duracao_s=150 rodas_medidas=5000 roda_pior_cm=$rp (x) rodas_flutuando=$rf rodas_enterradas=0 pares_malha_medidos=3 pecas_sem_leitura=0 amostras_malha_dentro=0 malha_max_vertices=0 () amostras_atravessa_gente_poste=0 atravessa_max=0.000 m ()"
        echo "fim"; } > "$D/andamento_p06.txt"; echo '"result":"indo 2 tomadas"';;
    *) echo "\"result\":\"(seco) $n\"";;
  esac; }
restaurar(){ :; }
