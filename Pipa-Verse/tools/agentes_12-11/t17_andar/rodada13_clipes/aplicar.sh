#!/bin/bash
# t17 rodada13 — clipes (só o coordenador, COM a trava do Unity e o editor FORA do Play). Nada de .cs em Assets.
# Uso:
#   bash aplicar.sh               (= comparar + apoio):
#       comparar: copia os .anim de ANTES da rodada 11 (rodada11_correr_pipa/antes/, os originais) dos 8 clipes da comparação para
#                 Assets/PipaVerse/Animacoes/t17_comparar/<nome>_antes.anim (SÓ o .anim, sem .meta → GUID novo; nada do jogo usa essa
#                 pasta; apague com "limpar" depois da prova)
#       apoio:    tools/ue/rs/t17_correr_apoio13.cs gravar → troca SÓ o correrPipaApoio do Resources/perseguicao_pipa.json pela janela
#                 em que a ponta do pé direito fica apoiada no clipe REGERADO (a de hoje, 0–0,2, era do clipe antigo: passada medida
#                 2,62 m × 2,30 m do Blender → pé escorregando 34–43 cm por apoio). Cópia do json em antes/.
#   bash aplicar.sh limpar                  apaga Assets/PipaVerse/Animacoes/t17_comparar (depois da prova)
#   bash aplicar.sh desfazer <nome> [...]   devolve o .anim/.meta de ANTES da rodada 11 (para os que a prova der "(b) NOVO PIOR")
#   bash aplicar.sh desfazer_apoio          devolve o perseguicao_pipa.json de antes/
set -u
cd "D:/Pipa Verse/Pipa-Verse/tools" || exit 1
D=agentes_12-11/t17_andar/rodada13_clipes; A11=agentes_12-11/t17_andar/rodada11_correr_pipa/antes
RES=../PipaVerse-Unity63/Assets/PipaVerse/Resources; R=$RES/AnimacoesJogadorGenies; CMP=../PipaVerse-Unity63/Assets/PipaVerse/Animacoes/t17_comparar
L="$LOCALAPPDATA/Unity/Editor/Editor.log"
CLIPES=(recolher cadeira_sentar cadeira_sentado cadeira_levantar reacao_cambalear reacao_cair reacao_levantar pegar_chao)
[ -d .trava_unity ] || { echo "NAO: pegue a trava do Unity (tools/.trava_unity) antes — nada feito"; exit 1; }
r=$(bash rs.sh so_play.cs 50); echo "$r" | grep -o 'play=[A-Za-z]* compilando=[A-Za-z]*'
[[ "$r" == *"play=False compilando=False"* ]] || { echo "NAO: editor em Play/compilando — nada feito"; exit 1; }
esperar() { for i in $(seq 1 45); do s=$(bash rs.sh so_play.cs 50 | grep -o 'compilando=[A-Za-z]*'); [[ "$s" == "compilando=False" ]] && [ $i -gt 1 ] && return 0; sleep 4; done; return 1; }
conferir() {
  bash rs.sh estado.cs 120 | grep -o 'play=[A-Za-z]* compilando=[A-Za-z]*'; esperar || echo "AVISO: demorou"
  ERR=$(tail -n +$n0 "$L" | grep "error CS" | sort -u); echo "erros CS: $(echo -n "$ERR" | grep -c 'error CS')"; [ -z "$ERR" ] || { echo "$ERR" | head; return 1; }
}
n0=$(wc -l < "$L"); mkdir -p "$D/antes"
MODO="${1:-padrao}"; [ $# -gt 0 ] && shift
case "$MODO" in
  limpar)
    rm -rf "$CMP" "$CMP.meta"; conferir
    if [ -d "$CMP" ]; then echo "AVISO: $CMP ainda existe"; else echo "LIMPO: t17_comparar apagada"; fi
    exit 0 ;;
  desfazer)
    [ $# -gt 0 ] || { echo "diga quais: bash aplicar.sh desfazer cadeira_sentar ..."; exit 1; }
    for n in "$@"; do
      [ -f "$A11/$n.anim" ] || { echo "sem $A11/$n.anim"; continue; }
      cp "$R/$n.anim" "$D/antes/${n}_rodada11.anim"; cp "$A11/$n.anim" "$R/$n.anim"; cp "$A11/$n.anim.meta" "$R/$n.anim.meta"
      cmp -s "$A11/$n.anim" "$R/$n.anim" && echo "$n.anim = o de antes da rodada 11 (o regerado ficou em $D/antes/${n}_rodada11.anim)"
    done
    conferir; exit 0 ;;
  desfazer_apoio)
    [ -f "$D/antes/perseguicao_pipa.json" ] || { echo "sem $D/antes/perseguicao_pipa.json"; exit 1; }
    cp "$D/antes/perseguicao_pipa.json" "$RES/perseguicao_pipa.json"; conferir; echo "DESFEITO o correrPipaApoio"; exit 0 ;;
  padrao)
    mkdir -p "$CMP"
    for n in "${CLIPES[@]}"; do
      [ -f "$A11/$n.anim" ] || { echo "AVISO: sem $A11/$n.anim"; continue; }
      cp "$A11/$n.anim" "$CMP/${n}_antes.anim"
    done
    echo "comparar: $(ls "$CMP"/*_antes.anim | wc -l) cópias em $CMP"
    [ -f "$D/antes/perseguicao_pipa.json" ] || cp "$RES/perseguicao_pipa.json" "$D/antes/perseguicao_pipa.json"
    conferir || { echo "ERRO CS — apagando a pasta de comparação"; rm -rf "$CMP" "$CMP.meta"; conferir; exit 6; }
    sed -e 's#"@MODO@"#"gravar"#' ue/rs/t17_correr_apoio13.cs > ue/rs/t17_correr_apoio13_gravar.cs
    bash rs.sh t17_correr_apoio13_gravar.cs 200 | grep -o "T17_APOIO=.*" | head -1
    cat "$D/correr_apoio.txt"
    grep -q "^T17_APOIO=OK gravado" "$D/correr_apoio.txt" || echo "AVISO: correrPipaApoio NÃO gravado (ver correr_apoio.txt)"
    git -C .. status --short PipaVerse-Unity63/ProjectSettings
    echo "APLICADO t17 rodada13 $(date +%H:%M): comparação preparada + correrPipaApoio. Prova: bash $D/prova.sh; depois: bash $D/aplicar.sh limpar"
    exit 0 ;;
  *) echo "modo desconhecido: $MODO"; exit 1 ;;
esac
