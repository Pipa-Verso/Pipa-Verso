#!/bin/bash
# t17 rodada17 (16/11/2026) — leva ao jogo os clipes corrigidos NO BLENDER (contato/deslize/penetração; arquivo de aprovação
# Animacoes/Blender/clipes_chao_APROVAR_2026-11-16.blend, ações *_CHAO1611). SÓ DEPOIS DO "APROVADO" DO EDUARDO.
# Faz: copia export/genies_<nome>.fbx -> Assets/PipaVerse/Animacoes/Genies (mesmo nome/GUID; o original vai para antes/) e regera o
# .anim de cada um no AVATAR REAL com o gerador tools/ue/rs/t17_clipe_avatar_real12.cs (mesmo padrão do rodada12_clipes/aplicar.sh;
# saída gerador_<nome>.txt AQUI). Cada .anim só é gravado se o gerador passar nos portões; senão o FBX e o .anim voltam ao de antes.
# Só o coordenador roda, COM a trava do Unity (tools/.trava_unity) e o editor FORA do Play.
# Uso:
#   bash aplicar.sh                       os 6 que mudaram (cadeira_sentado ficou igual: pé no ar no Blender, nada a corrigir)
#   bash aplicar.sh gerar <nome> [...]    só os pedidos
#   bash aplicar.sh desfazer [<nome> ...] devolve FBX + .anim(.meta) de antes/
set -u
cd "D:/Pipa Verse/Pipa-Verse/tools" || exit 1
D=agentes_12-11/t17_andar/rodada17_blender
R=../PipaVerse-Unity63/Assets/PipaVerse/Resources/AnimacoesJogadorGenies
GE=../PipaVerse-Unity63/Assets/PipaVerse/Animacoes/Genies
L="$LOCALAPPDATA/Unity/Editor/Editor.log"
declare -A FBX=( [cadeira_sentar]=genies_cadeira_sentar.fbx [cadeira_sentado]=genies_cadeira_sentado.fbx [cadeira_levantar]=genies_cadeira_levantar.fbx
  [pegar_chao]=genies_pegar_chao_genies.fbx [reacao_cambalear]=genies_reacao_cambalear.fbx [reacao_cair]=genies_reacao_cair.fbx
  [reacao_levantar]=genies_reacao_levantar.fbx )
MODO="${1:-gerar}"; [ $# -gt 0 ] && shift
NOMES=("$@")
[ ${#NOMES[@]} -eq 0 ] && NOMES=(cadeira_sentar cadeira_levantar pegar_chao reacao_cambalear reacao_cair reacao_levantar)
for n in "${NOMES[@]}"; do [ -n "${FBX[$n]:-}" ] || { echo "NAO: clipe desconhecido '$n'"; exit 1; }; done

[ -d .trava_unity ] || { echo "NAO: pegue a trava do Unity (tools/.trava_unity) antes — nada feito"; exit 1; }
r=$(bash rs.sh so_play.cs 50); echo "$r" | grep -o 'play=[A-Za-z]* compilando=[A-Za-z]*'
[[ "$r" == *"play=False compilando=False"* ]] || { echo "NAO: editor em Play/compilando — nada feito"; exit 1; }
esperar() { for i in $(seq 1 45); do s=$(bash rs.sh so_play.cs 50 | grep -o 'compilando=[A-Za-z]*'); [[ "$s" == "compilando=False" ]] && [ $i -gt 1 ] && return 0; sleep 4; done; return 1; }
conferir() {   # Refresh + 0 error CS no Editor.log desde n0
  bash rs.sh estado.cs 120 | grep -o 'play=[A-Za-z]* compilando=[A-Za-z]*'; esperar || echo "AVISO: compilação demorou"
  ERR=$(tail -n +$n0 "$L" | grep "error CS" | sort -u); echo "erros CS: $(echo -n "$ERR" | grep -c 'error CS')"; [ -z "$ERR" ] || { echo "$ERR" | head -10; return 1; }
}
devolver() {
  cp "$D/antes/${FBX[$1]}" "$GE/${FBX[$1]}"; cp "$D/antes/$1.anim" "$R/$1.anim"; cp "$D/antes/$1.anim.meta" "$R/$1.anim.meta"
  cmp -s "$D/antes/${FBX[$1]}" "$GE/${FBX[$1]}" && cmp -s "$D/antes/$1.anim" "$R/$1.anim" && echo "$1: FBX e .anim = antes/ (cmp igual)"
}
script_de() {   # tools/ue/rs/t17_clipe17_<nome>.cs a partir do gerador da rodada 12 (saída nesta pasta)
  sed -e "s#\"@FBX@\"#\"${FBX[$1]}\"#" -e "s#\"@NOME@\"#\"$1\"#" -e "s#\"@MODO@\"#\"$2\"#" \
      -e "s#t17_andar/rodada12_clipes/\"#t17_andar/rodada17_blender/\"#" ue/rs/t17_clipe_avatar_real12.cs > "ue/rs/t17_clipe17_$1.cs"
  grep -q 'rodada17_blender/";' "ue/rs/t17_clipe17_$1.cs" || { echo "ERRO: PASTA do gerador não trocada"; return 1; }
}
n0=$(wc -l < "$L")
mkdir -p "$D/antes"

if [ "$MODO" = "desfazer" ]; then
  for n in "${NOMES[@]}"; do [ -f "$D/antes/$n.anim" ] || { echo "sem $D/antes/$n.anim"; continue; }; devolver "$n"; done
  conferir; echo "DESFEITO: ${NOMES[*]}"; exit 0
fi

falhou=0
for n in "${NOMES[@]}"; do
  [ -f "$D/export/${FBX[$n]}" ] || { echo "$n: falta $D/export/${FBX[$n]}"; falhou=1; continue; }
  if [ ! -f "$D/antes/$n.anim" ]; then cp "$GE/${FBX[$n]}" "$D/antes/"; cp "$R/$n.anim" "$R/$n.anim.meta" "$D/antes/"; echo "cópia de antes: $n (FBX + .anim/.meta)"
  else echo "antes/ já tem a cópia ORIGINAL de $n (não sobrescrevo)"; fi
  cp "$D/export/${FBX[$n]}" "$GE/${FBX[$n]}"
done
conferir || { echo "ERRO CS depois de copiar os FBX — devolvendo"; for n in "${NOMES[@]}"; do devolver "$n"; done; conferir; exit 6; }
for n in "${NOMES[@]}"; do
  [ -f "$D/export/${FBX[$n]}" ] || continue
  rm -f "$D/gerador_$n.txt"
  script_de "$n" gerar || { falhou=1; devolver "$n"; continue; }
  out=$(bash rs.sh "t17_clipe17_$n.cs" 900); echo "$out" | tail -3
  cat "$D/gerador_$n.txt" 2>/dev/null | tail -4
  if ! grep -q "^T17_GERADOR=OK" "$D/gerador_$n.txt" 2>/dev/null; then
    echo "GERADOR NÃO DEU OK para $n — devolvendo FBX e .anim de antes"; devolver "$n"; falhou=1
  fi
done
ls -d "$GE"/t17_tmp_* 2>/dev/null && echo "AVISO: sobrou pasta temporária (apague com AssetDatabase.DeleteAsset)"
if ! conferir; then echo "ERRO CS — devolvendo tudo"; for n in "${NOMES[@]}"; do devolver "$n"; done; conferir; exit 6; fi
git -C .. status --short PipaVerse-Unity63/ProjectSettings
[ $falhou -eq 0 ] || { echo "PARCIAL: ver gerador_<nome>.txt"; exit 5; }
echo "APLICADO t17 rodada17 $(date +%H:%M): ${NOMES[*]} (FBX do Blender corrigido + .anim regerado no avatar real)."
echo "Prova no Play (como a rodada 16): bash agentes_12-11/t17_andar/rodada16/prova.sh   |  Desfazer: bash $D/aplicar.sh desfazer ${NOMES[*]}"
