#!/bin/bash
# t17 rodada11 — regera clipes Genies (FBX do Blender → Resources/AnimacoesJogadorGenies/<nome>.anim) no AVATAR REAL do jogo
# (EsqueletoAvatar_Humanoide, jogador e moradores), com o gerador parametrizado tools/ue/rs/t17_clipe_avatar_real.cs (o mesmo método que
# consertou o andar_jogador na rodada 9). Animação visível = a aprovada no Blender (mesmas rotações de osso); muda só a conversão
# músculo↔osso. Nada de .cs/cena/FBX. Só o coordenador roda, COM a trava do Unity e o editor FORA do Play.
# Uso:
#   bash aplicar.sh                      regera morador_correr_pipa (a corrida do ladrão com a pipa)
#   bash aplicar.sh gerar <nome> [...]   regera os clipes pedidos (nomes da tabela abaixo)
#   bash aplicar.sh medir [<nome> ...]   SÓ diagnóstico (todos da tabela se nenhum nome): clipe ATUAL no avatar real × Blender × avatar do
#                                        FBX → diag_<nome>.txt e a linha T17_DIAG=DEFEITO|OK. Não grava .anim (só cria e apaga a pasta
#                                        temporária Assets/PipaVerse/Animacoes/Genies/t17_tmp_<nome> com a cópia generic do FBX)
#   bash aplicar.sh desfazer [<nome> ...]  devolve o .anim/.meta de antes/ (padrão: morador_correr_pipa)
# Depois: bash prova.sh (Play da cidade) → T17_CORRER=PASSOU|FALHOU
set -u
cd "D:/Pipa Verse/Pipa-Verse/tools" || exit 1
D=agentes_12-11/t17_andar/rodada11_correr_pipa
R=../PipaVerse-Unity63/Assets/PipaVerse/Resources/AnimacoesJogadorGenies
GE=../PipaVerse-Unity63/Assets/PipaVerse/Animacoes/Genies
L="$LOCALAPPDATA/Unity/Editor/Editor.log"
# nome do .anim = arquivo FBX (ImportarClipesGenies.Fontes + pegar_chao do PrepararAnimacoesGenies)
declare -A FBX=( [morador_correr_pipa]=genies_morador_correr_pipa.fbx [andar]=genies_andar_natural.fbx [pegar_chao]=genies_pegar_chao_genies.fbx
  [pular_correndo]=genies_pular_correndo.fbx [recolher]=genies_recolher_pipa.fbx [boiar]=genies_boiar.fbx [nadar]=genies_nadar.fbx
  [reacao_cambalear]=genies_reacao_cambalear.fbx [reacao_cair]=genies_reacao_cair.fbx [reacao_levantar]=genies_reacao_levantar.fbx
  [cadeira_sentar]=genies_cadeira_sentar.fbx [cadeira_sentado]=genies_cadeira_sentado.fbx [cadeira_levantar]=genies_cadeira_levantar.fbx
  [subir_escada]=genies_cmu_subir_escada.fbx [descer_escada]=genies_cmu_descer_escada.fbx
  [travessia_045]=genies_travessia_045.fbx [travessia_085]=genies_travessia_085.fbx [travessia_135]=genies_travessia_135.fbx [travessia_200]=genies_travessia_200.fbx
  [andar_jogador]=genies_andar_jogador.fbx )
MODO="${1:-gerar}"; [ $# -gt 0 ] && shift
NOMES=("$@")
if [ ${#NOMES[@]} -eq 0 ]; then
  if [ "$MODO" = "medir" ]; then NOMES=(morador_correr_pipa andar pegar_chao pular_correndo recolher boiar nadar reacao_cambalear reacao_cair reacao_levantar \
    cadeira_sentar cadeira_sentado cadeira_levantar subir_escada descer_escada travessia_045 travessia_085 travessia_135 travessia_200 andar_jogador)
  else NOMES=(morador_correr_pipa); fi
fi
for n in "${NOMES[@]}"; do [ -n "${FBX[$n]:-}" ] || { echo "NAO: clipe desconhecido '$n'"; exit 1; }; done

[ -d .trava_unity ] || { echo "NAO: pegue a trava do Unity (tools/.trava_unity) antes — nada feito"; exit 1; }
r=$(bash rs.sh so_play.cs 50); echo "$r" | grep -o 'play=[A-Za-z]* compilando=[A-Za-z]*'
[[ "$r" == *"play=False compilando=False"* ]] || { echo "NAO: editor em Play/compilando — nada feito"; exit 1; }
esperar() { for i in $(seq 1 45); do s=$(bash rs.sh so_play.cs 50 | grep -o 'compilando=[A-Za-z]*'); [[ "$s" == "compilando=False" ]] && [ $i -gt 1 ] && return 0; sleep 4; done; return 1; }
conferir() {   # Refresh + 0 error CS no Editor.log desde n0
  bash rs.sh estado.cs 120 | grep -o 'play=[A-Za-z]* compilando=[A-Za-z]*'; esperar || echo "AVISO: compilação demorou"
  ERR=$(tail -n +$n0 "$L" | grep "error CS" | sort -u); echo "erros CS: $(echo -n "$ERR" | grep -c 'error CS')"; [ -z "$ERR" ] || { echo "$ERR" | head -10; return 1; }
}
devolver() { cp "$D/antes/$1.anim" "$R/$1.anim"; cp "$D/antes/$1.anim.meta" "$R/$1.anim.meta"; cmp -s "$D/antes/$1.anim" "$R/$1.anim" && echo "$1.anim = antes/ (cmp igual)"; }
script_de() {   # gera tools/ue/rs/t17_clipe_<nome>.cs a partir do modelo
  sed -e "s#\"@FBX@\"#\"${FBX[$1]}\"#" -e "s#\"@NOME@\"#\"$1\"#" -e "s#\"@MODO@\"#\"$2\"#" ue/rs/t17_clipe_avatar_real.cs > "ue/rs/t17_clipe_$1.cs"
}
n0=$(wc -l < "$L")
mkdir -p "$D/antes"

if [ "$MODO" = "desfazer" ]; then
  for n in "${NOMES[@]}"; do [ -f "$D/antes/$n.anim" ] || { echo "sem $D/antes/$n.anim"; continue; }; devolver "$n"; done
  conferir; echo "DESFEITO: ${NOMES[*]}"; exit 0
fi

if [ "$MODO" = "medir" ]; then
  for n in "${NOMES[@]}"; do
    [ -f "$GE/${FBX[$n]}" ] || { echo "$n: sem $GE/${FBX[$n]}"; continue; }
    cp "$R/$n.anim" "$D/antes/_medir_$n.anim.tmp"
    script_de "$n" medir; bash rs.sh "t17_clipe_$n.cs" 400 | grep -o "T17_DIAG=[A-Z]*.*" | head -1
    cmp -s "$D/antes/_medir_$n.anim.tmp" "$R/$n.anim" || { echo "ERRO: medir mexeu no $n.anim — devolvendo"; cp "$D/antes/_medir_$n.anim.tmp" "$R/$n.anim"; }
    rm -f "$D/antes/_medir_$n.anim.tmp"
  done
  ls -d "$GE"/t17_tmp_* 2>/dev/null && echo "AVISO: sobrou pasta temporária (apague com AssetDatabase.DeleteAsset)"
  conferir
  echo "DIAGNÓSTICO (resumo):"; for n in "${NOMES[@]}"; do tail -1 "$D/diag_$n.txt" 2>/dev/null; done | tee "$D/diag_resumo.txt"
  git -C .. status --short PipaVerse-Unity63/ProjectSettings
  exit 0
fi

# gerar
falhou=0
for n in "${NOMES[@]}"; do
  if [ ! -f "$D/antes/$n.anim" ]; then cp "$R/$n.anim" "$R/$n.anim.meta" "$D/antes/"; echo "cópia de antes: $D/antes/$n.anim(.meta)"
  else echo "antes/ já tem a cópia ORIGINAL de $n (não sobrescrevo)"; fi
  rm -f "$D/gerador_$n.txt"
  script_de "$n" gerar; out=$(bash rs.sh "t17_clipe_$n.cs" 600); echo "$out" | tail -3
  cat "$D/gerador_$n.txt" 2>/dev/null
  if ! grep -q "^T17_GERADOR=OK" "$D/gerador_$n.txt" 2>/dev/null; then
    echo "GERADOR NÃO DEU OK para $n"
    cmp -s "$D/antes/$n.anim" "$R/$n.anim" && echo "nada aplicado ($n.anim igual ao antes)" || { echo "o .anim mudou — devolvendo o de antes"; devolver "$n"; }
    falhou=1
  fi
done
ls -d "$GE"/t17_tmp_* 2>/dev/null && echo "AVISO: sobrou pasta temporária (apague com AssetDatabase.DeleteAsset)"
if ! conferir; then echo "ERRO CS — devolvendo os .anim de antes"; for n in "${NOMES[@]}"; do devolver "$n"; done; conferir; exit 6; fi
git -C .. status --short PipaVerse-Unity63/ProjectSettings
[ $falhou -eq 0 ] || { echo "PARCIAL/NADA: ver gerador_<nome>.txt"; exit 5; }
echo "APLICADO t17 rodada11 $(date +%H:%M): ${NOMES[*]} regerado(s) no avatar real. Prova (Play da cidade): bash $D/prova.sh"
echo "Desfazer: bash $D/aplicar.sh desfazer ${NOMES[*]}"
