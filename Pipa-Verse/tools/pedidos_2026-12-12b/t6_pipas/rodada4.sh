#!/bin/bash
# T6 rodada 4 (as 40 — decisão do Eduardo). Chamado por quem já pegou a trava. Cada Play ≤10 min.
# Uso: bash rodada4.sh aplicar | loja | voo <de> <ate> | e4 | fechar
#  vez 1: aplicar + loja + fechar      vez 2: voo 1 20 + fechar      vez 3: voo 21 40 + e4 + fechar
cd "/d/Pipa Verse/Pipa-Verse/tools"
T=pedidos_2026-12-12b/t6_pipas; R="../PipaVerse-Unity63/Assets/PipaVerse/Resources/PipasModelos"
S="/c/Users/Usuário/AppData/LocalLow/Pipa Verse/Pipa Verse/save"
ANTIGAS="britt_02 britt_08 britt_09 charuto_01 charuto_02 charuto_06 charuto_07 charuto_10 gt_02 gt_06 gt_10 lapis_02 lapis_05 lapis_08 lapis_10"
NOVAS="britt_01 britt_03 britt_04 britt_05 britt_06 britt_07 britt_10 charuto_03 charuto_04 charuto_05 charuto_08 charuto_09 gt_01 gt_03 gt_04 gt_05 gt_07 gt_08 gt_09 lapis_01 lapis_03 lapis_04 lapis_06 lapis_07 lapis_09"
IDS="$ANTIGAS $NOVAS"
run(){ sed "s#@ARG@#$1#" ue/rs/t6_prova.cs > ue/rs/t6_p.cs; bash rs.sh t6_p.cs 90 | grep -o '"result":"[^"]*"\|"error[^}]*' | head -2; }
res(){ bash rs.sh "$1" "${2:-60}" | grep -o '"result":"[^"]*"\|"error[^}]*' | head -1; }
entrar(){
  res sem_gravar.cs; res play_on.cs
  for i in $(seq 1 12); do r=$(bash rs.sh estado.cs 50 | grep -o 'play=[A-Za-z]* compilando=[A-Za-z]*'); [[ "$r" == "play=True compilando=False" ]] && break; sleep 6; done; echo "$r"
  # 13/12 (aviso do coordenador): o jogo começa na cena Abertura (lobby da T3), sem o objeto Jogo. Caminho novo:
  # sem_gravar -> play_on -> Continuar da TelaAbertura (db_entrar_cidade = TelaAbertura.Ir(Continuar, ReeloCity), o mesmo
  # Continuar do PercursoContinuar, com destino na cidade, setor do teste) -> espera o Jogo da cidade. Sem continuar_sem_gravar
  # (ele procura o Jogo, que não existe na Abertura).
  res fundo_on.cs
  for i in $(seq 1 15); do r=$(res db_entrar_cidade.cs 50); [[ "$r" == *"jogo=True"* ]] && break; sleep 6; done; echo "$r"
  [[ "$r" == *"jogo=True"* ]] || { echo "SEM o Jogo da cidade: aborta e fecha"; return 1; }
  # 13/12 (vez 3): o Continuar da cidade roda com a barra de carga (ComCarregamento -> ContinuarExplorando, que aplica o
  # equipamento); esperar o mundo livre antes de qualquer prova (na vez 3 o E4 leu cedo demais: ModeloAtual=quadrada_fina)
  for i in $(seq 1 15); do r=$(res db_modo_livre.cs 50); [[ "$r" == *"livre=True"* ]] && break; sleep 4; done; echo "$r"
}
case "$1" in
  aplicar)
    r=$(bash rs.sh so_play.cs 50); [[ "$r" == *"play=False"* ]] || { echo "em Play"; exit 1; }
    [ -e pedidos_2026-12-12b/travas/catalogo.json ] && { echo "catalogo.json travado por outro"; exit 1; }
    cp "$T"/novos_v2/Lote2/* "$R/Lote2/" && cp "$T/novos_v2/catalogo.json" "$R/catalogo.json"
    cmp "$T/novos_v2/catalogo.json" "$R/catalogo.json" && echo "catálogo 321 copiado"
    res t6_pipas_aplicar.cs 400
    (cd online/servidor/modulo && node testes/copiar_dados.js >/dev/null && cmp build/dados/pipas_modelos.json "../../../../PipaVerse-Unity63/Assets/PipaVerse/Resources/PipasModelos/catalogo.json" && echo "servidor local = cliente")
    awk '/\[ScriptCompilation\] Requested/{n=0} /error CS/{n++} END{print "error CS após a última compilação:", n+0}' "$LOCALAPPDATA/Unity/Editor/Editor.log" ;;
  loja|loja_sem_entrar)
    [ "$1" = loja ] && { entrar; res t6_moedas.cs; res t6_moedas.cs; res t6_moedas.cs; }
    for k in $ANTIGAS; do run "skin|pipa_p40_$k|-" >/dev/null; done
    : > "$T/loja_compra.txt"
    for k in $IDS; do
      run "loja|pipa_p40_$k|loja_$k" >> "$T/loja_compra.txt"; sleep 2.5
      [[ " $NOVAS " == *" $k "* ]] && run "comprar|pipa_p40_$k|-" >> "$T/loja_compra.txt"
    done
    run "loja|pipa_l2_britt_com_galo_vermelho_31|loja_antiga_lote2_britt_galo" >> "$T/loja_compra.txt"; sleep 2.5
    run "cor|pipa_p40_britt_02,pipa_p40_britt_05,pipa_p40_charuto_02,pipa_p40_charuto_08,pipa_p40_gt_06,pipa_p40_gt_09,pipa_p40_lapis_05,pipa_p40_lapis_07,pipa_l2_britt_com_galo_vermelho_31,pipa_l2_charuto_anubis_preto_e_dourado_25|-" > "$T/cor.txt"
    run "bag|pipa_p40_gt_06|bag_colecao" > "$T/bag.txt"; sleep 2.5; run "empinar|pipa_p40_gt_06|-" >> "$T/bag.txt"
    run "bag|pipa_p40_lapis_07|bag_aplicada_gt06" >> "$T/bag.txt"; sleep 2.5
    run "icones||-" > "$T/icones.txt"
    grep -c '"result":"loja' "$T/loja_compra.txt"; grep -c 'comprar ' "$T/loja_compra.txt"; cat "$T/cor.txt" "$T/bag.txt"; head -c 300 "$T/icones.txt"; echo ;;
  voo)
    entrar || { bash "/d/Pipa Verse/Pipa-Verse/tools/$T/rodada4.sh" fechar; exit 1; }
    bash tel.sh "ir casa_entrar"; sleep 4
    [ "$2" = 1 ] && : > "$T/voo.txt"
    i=0; for k in $IDS; do i=$((i+1)); [ $i -lt $2 ] || [ $i -gt $3 ] && continue
      run "skin|pipa_p40_$k|-" >/dev/null; run "voar|pipa_p40_$k|voo_$k" >/dev/null; sleep 10.5; done
    wc -l < "$T/voo.txt" ;;
  e4)
    # save de TESTE com as 40 + 1 aplicada (já em Play), gravado; sair e voltar; conferir
    for k in $IDS; do run "skin|pipa_p40_$k|-" >/dev/null; done
    run "skin|pipa_p40_lapis_07|-"; run "salvar||-"
    res parar_play.cs; sleep 6
    md5sum "$S/jogador.json"
    entrar || { bash "/d/Pipa Verse/Pipa-Verse/tools/$T/rodada4.sh" fechar; exit 1; }
    run "conferir||-" | tee "$T/e4.txt" ;;
  e4b)
    # E4b nunca usa o snapshot historico de 12/12. O snapshot imediato e restaurado pelo trap.
    set -Eeuo pipefail
    E4B_SNAPSHOT=""
    E4B_RESTORED_MARKER="$T/e4b_save_restaurado.pending"
    e4b_confirmar_livre(){
      local estado=""
      for _ in $(seq 1 15); do
        estado=$(res db_modo_livre.cs 50) || true
        [[ "$estado" == *"livre=True"* ]] && { echo "$estado"; return 0; }
        sleep 4
      done
      echo "ABORTADO: nao foi possivel confirmar cidade livre=True (ultimo estado: ${estado:-sem resposta})" >&2
      return 1
    }
    e4b_snapshot_imediato(){
      local base="" tentativa=0 original hash_copia
      for original in "$S/jogador.json" "$S/jogador.json.bak"; do
        [[ -f "$original" && ! -L "$original" ]] || { echo "ABORTADO: save ausente, nao regular ou link simbolico: $original" >&2; return 1; }
      done
      while :; do
        base="$T/save/e4b_snapshot_$(date +%Y%m%d_%H%M%S)_$$_$tentativa"
        if mkdir -- "$base" 2>/dev/null; then break; fi
        tentativa=$((tentativa + 1))
        [[ $tentativa -lt 100 ]] || { echo "ABORTADO: nao foi possivel criar diretorio de snapshot unico" >&2; return 1; }
      done
      E4B_SNAPSHOT="$base"
      cp -- "$S/jogador.json" "$base/jogador.json" || return 1
      cp -- "$S/jogador.json.bak" "$base/jogador.json.bak" || return 1
      (cd "$base" && sha256sum jogador.json jogador.json.bak > SHA256SUMS) || return 1
      for original in jogador.json jogador.json.bak; do
        hash_copia=$(sha256sum "$base/$original") || return 1
        [[ "$hash_copia" == "$(sha256sum "$S/$original")" ]] || { echo "ABORTADO: save mudou durante o snapshot: $original" >&2; return 1; }
      done
      printf 'snapshot=%s\n' "$base" > "$E4B_RESTORED_MARKER"
      echo "Snapshot E4b imediato dos dois saves criado e verificado: $base"
    }
    e4b_parar_e_restaurar(){
      local codigo=${1:-0} motivo=${2:-EXIT} estado=""
      trap - EXIT ERR INT TERM HUP
      set +e
      if [[ -n "$E4B_SNAPSHOT" && -d "$E4B_SNAPSHOT" ]]; then
        res parar_play.cs 2>&1
        sleep 6
        estado=$(bash rs.sh estado.cs 50 2>/dev/null | grep -o 'play=[A-Za-z]*' | head -1)
        if [[ "$estado" != "play=False" ]]; then
          echo "FALHA DE SEGURANCA ($motivo): nao confirmei Play parado; saves ativos preservados. Snapshot: $E4B_SNAPSHOT" >&2
          exit 1
        fi
        if (cd "$E4B_SNAPSHOT" && sha256sum -c SHA256SUMS) >/dev/null 2>&1; then
          cp -- "$E4B_SNAPSHOT/jogador.json" "$S/jogador.json" &&
          cp -- "$E4B_SNAPSHOT/jogador.json.bak" "$S/jogador.json.bak" &&
          cmp -s "$E4B_SNAPSHOT/jogador.json" "$S/jogador.json" &&
          cmp -s "$E4B_SNAPSHOT/jogador.json.bak" "$S/jogador.json.bak" &&
          [[ "$(sha256sum "$E4B_SNAPSHOT/jogador.json" "$S/jogador.json")" == *"$E4B_SNAPSHOT/jogador.json"* ]] &&
          [[ "$(sha256sum "$E4B_SNAPSHOT/jogador.json.bak" "$S/jogador.json.bak")" == *"$S/jogador.json.bak"* ]]
          if [[ $? -eq 0 ]]; then
            echo "Saves E4b restaurados e verificados byte a byte por SHA-256. Snapshot preservado: $E4B_SNAPSHOT"
          else
            echo "FALHA: restauracao/verificacao dos saves; snapshot preservado em $E4B_SNAPSHOT" >&2
            exit 1
          fi
        else
          echo "FALHA: SHA-256 do snapshot nao confere; saves ativos preservados. Snapshot: $E4B_SNAPSHOT" >&2
          exit 1
        fi
      fi
      exit "$codigo"
    }
    trap 'e4b_parar_e_restaurar $?' EXIT
    trap 'e4b_parar_e_restaurar 1 ERR' ERR
    trap 'e4b_parar_e_restaurar 130 INT' INT
    trap 'e4b_parar_e_restaurar 143 TERM' TERM
    trap 'e4b_parar_e_restaurar 129 HUP' HUP

    entrar || exit 1
    e4b_confirmar_livre
    for k in $IDS; do run "skin|pipa_p40_$k|-" >/dev/null; done
    run "skin|pipa_p40_lapis_07|-"
    # O ponto de snapshot fica imediatamente antes da primeira gravacao E4.
    e4b_snapshot_imediato
    run "salvar||-"
    res parar_play.cs; sleep 6
    [[ "$(bash rs.sh estado.cs 50 | grep -o 'play=[A-Za-z]*' | head -1)" == "play=False" ]] || { echo "ABORTADO: nao confirmou Play parado apos salvar" >&2; exit 1; }
    entrar || exit 1
    e4b_confirmar_livre
    run "conferir||-" | tee "$T/e4.txt"
    bash tel.sh "ir casa_entrar"; sleep 4
    run "voar|pipa_p40_lapis_07|voo_e4_lapis_07_recarregada" >/dev/null; sleep 10.5
    run "skin|pipa_p40_charuto_03|-" >/dev/null; run "voar|pipa_p40_charuto_03|voo_charuto_03" >/dev/null; sleep 10.5
    tail -2 "$T/voo.txt" ;;
  fechar)
    res parar_play.cs; sleep 6; bash rs.sh estado.cs 50 | grep -o 'play=[A-Za-z]*'
    if [ -f "$T/e4b_save_restaurado.pending" ]; then
      echo "E4b ja restaurou os saves ativos; snapshot historico de 12/12 NAO sera aplicado."
      res com_gravar.cs
      git -C .. status --short PipaVerse-Unity63/ProjectSettings
      awk '/\[ScriptCompilation\] Requested/{n=0} /error CS/{n++} END{print "error CS apos a ultima compilacao:", n+0}' "$LOCALAPPDATA/Unity/Editor/Editor.log"
      exit 0
    fi
    cp "$T/save/jogador.json" "$T/save/jogador.json.bak" "$S/"
    cmp "$S/jogador.json" "$T/save/jogador.json" && cmp "$S/jogador.json.bak" "$T/save/jogador.json.bak" && echo "save do Eduardo devolvido byte a byte"
    md5sum "$S/jogador.json"
    res com_gravar.cs
    git -C .. status --short PipaVerse-Unity63/ProjectSettings
    awk '/\[ScriptCompilation\] Requested/{n=0} /error CS/{n++} END{print "error CS após a última compilação:", n+0}' "$LOCALAPPDATA/Unity/Editor/Editor.log" ;;
esac
