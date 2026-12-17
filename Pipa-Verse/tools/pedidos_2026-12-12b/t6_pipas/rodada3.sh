#!/bin/bash
# T6 rodada 3 (com a trava já pega por quem chama): aplica os 15 .gltf corrigidos, reimporta, e roda as provas no Play.
# Uso: bash rodada3.sh aplicar | play | e4 | fechar
cd "/d/Pipa Verse/Pipa-Verse/tools"
T=pedidos_2026-12-12b/t6_pipas; R="../PipaVerse-Unity63/Assets/PipaVerse/Resources/PipasModelos"
S="/c/Users/Usuário/AppData/LocalLow/Pipa Verse/Pipa Verse/save"
IDS="britt_02 britt_08 britt_09 charuto_01 charuto_02 charuto_06 charuto_07 charuto_10 gt_02 gt_06 gt_10 lapis_02 lapis_05 lapis_08 lapis_10"
run(){ sed "s#@ARG@#$1#" ue/rs/t6_prova.cs > ue/rs/t6_p.cs; bash rs.sh t6_p.cs 90 | grep -o '"result":"[^"]*"\|"error[^}]*' | head -2; }
res(){ bash rs.sh "$1" "${2:-60}" | grep -o '"result":"[^"]*"\|"error[^}]*' | head -1; }
entrar(){
  res sem_gravar.cs; res play_on.cs
  for i in $(seq 1 12); do r=$(bash rs.sh estado.cs 50 | grep -o 'play=[A-Za-z]* compilando=[A-Za-z]*'); [[ "$r" == "play=True compilando=False" ]] && break; sleep 6; done; echo "$r"
  res fundo_on.cs; res continuar_sem_gravar.cs; sleep 3; res fundo_on.cs
  for i in $(seq 1 15); do r=$(res db_entrar_cidade.cs 50); [[ "$r" == *"jogo=True"* ]] && break; sleep 6; done; echo "$r"
  res db_modo_livre.cs
}
case "$1" in
  aplicar)
    r=$(bash rs.sh so_play.cs 50); [[ "$r" == *"play=False"* ]] || { echo "em Play"; exit 1; }
    cp "$T"/novos_v2/Lote2/*.gltf "$R/Lote2/" && res t6_pipas_aplicar.cs 280
    grep -c "error CS" "$LOCALAPPDATA/Unity/Editor/Editor.log" ;;
  play)
    entrar
    for k in $IDS; do run "skin|pipa_p40_$k|-" >/dev/null; done
    # loja: as 15 + 1 antiga do lote 2 (cor lado a lado)
    for k in $IDS; do run "loja|pipa_p40_$k|loja_$k"; sleep 2.5; done
    run "loja|pipa_l2_britt_com_galo_vermelho_31|loja_antiga_lote2_britt_galo"; sleep 2.5
    run "cor|pipa_p40_britt_02,pipa_p40_britt_08,pipa_p40_charuto_02,pipa_p40_gt_06,pipa_p40_lapis_05,pipa_l2_britt_com_galo_vermelho_31,pipa_l2_charuto_anubis_preto_e_dourado_25|-"
    # bag: cartões das 15
    run "bag|pipa_p40_gt_06|bag_colecao"; sleep 2.5; run "empinar|pipa_p40_gt_06|-"
    run "bag|pipa_p40_britt_08|bag_aplicada_gt06"; sleep 2.5
    run "icones||-"
    res cap_t6.cs
    # voo: rua da casa (chão carregado), as 15
    bash tel.sh "ir casa_entrar"; sleep 4
    : > "$T/voo.txt"
    for k in $IDS; do run "skin|pipa_p40_$k|-" >/dev/null; run "voar|pipa_p40_$k|voo_$k" >/dev/null; sleep 10.5; done
    cat "$T/voo.txt" ;;
  e4)
    # E4: save de TESTE com as 15 + 1 aplicada, gravado; sair e voltar; conferir
    for k in $IDS; do run "skin|pipa_p40_$k|-" >/dev/null; done
    run "skin|pipa_p40_lapis_05|-"; run "salvar||-"
    res parar_play.cs; sleep 6
    md5sum "$S/jogador.json"
    entrar
    run "conferir||-" ;;
  fechar)
    res parar_play.cs; sleep 6; bash rs.sh estado.cs 50 | grep -o 'play=[A-Za-z]*'
    cp "$T/save/jogador.json" "$T/save/jogador.json.bak" "$S/"
    cmp "$S/jogador.json" "$T/save/jogador.json" && cmp "$S/jogador.json.bak" "$T/save/jogador.json.bak" && echo "save do Eduardo devolvido byte a byte"
    md5sum "$S/jogador.json"
    res com_gravar.cs
    git -C .. status --short PipaVerse-Unity63/ProjectSettings
    grep -c "error CS" "$LOCALAPPDATA/Unity/Editor/Editor.log" ;;
esac
