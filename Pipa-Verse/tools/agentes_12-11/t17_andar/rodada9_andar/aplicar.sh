#!/bin/bash
# t17 rodada9 — regera o andar_jogador.anim no AVATAR REAL do jogo (EsqueletoAvatar_Humanoide) a partir do FBX aprovado.
# Animação visível = a aprovada (mesmas rotações de osso do Blender); muda só a conversão músculo↔osso. Nada de .cs/cena/FBX.
# Só o coordenador roda, COM a trava do Unity (tools/.trava_unity) e o editor FORA do Play.
# Uso: bash aplicar.sh          Desfazer: bash aplicar.sh desfazer
set -u
cd "D:/Pipa Verse/Pipa-Verse/tools" || exit 1
D=agentes_12-11/t17_andar/rodada9_andar
A=../PipaVerse-Unity63/Assets/PipaVerse/Resources/AnimacoesJogadorGenies/andar_jogador.anim
TMP=../PipaVerse-Unity63/Assets/PipaVerse/Animacoes/Genies/t17_tmp
L="$LOCALAPPDATA/Unity/Editor/Editor.log"
[ -d .trava_unity ] || { echo "NAO: pegue a trava do Unity (tools/.trava_unity) antes — nada feito"; exit 1; }
r=$(bash rs.sh so_play.cs 50); echo "$r" | grep -o 'play=[A-Za-z]* compilando=[A-Za-z]*'
[[ "$r" == *"play=False compilando=False"* ]] || { echo "NAO: editor em Play/compilando — nada feito"; exit 1; }
esperar() { for i in $(seq 1 45); do s=$(bash rs.sh so_play.cs 50 | grep -o 'compilando=[A-Za-z]*'); [[ "$s" == "compilando=False" ]] && [ $i -gt 1 ] && return 0; sleep 4; done; return 1; }
conferir() {   # Refresh + 0 error CS no Editor.log desde n0
  bash rs.sh estado.cs 120 | grep -o 'play=[A-Za-z]* compilando=[A-Za-z]*'; esperar || echo "AVISO: compilação demorou"
  ERR=$(tail -n +$n0 "$L" | grep "error CS" | sort -u); echo "erros CS: $(echo -n "$ERR" | grep -c 'error CS')"; [ -z "$ERR" ] || { echo "$ERR" | head -10; return 1; }
}
devolver() { cp "$D/antes/andar_jogador.anim" "$A"; cp "$D/antes/andar_jogador.anim.meta" "$A.meta"; conferir; cmp -s "$D/antes/andar_jogador.anim" "$A" && echo "andar_jogador.anim = antes/ (cmp igual)"; }
n0=$(wc -l < "$L")
if [ "${1:-}" = "desfazer" ]; then
  [ -f "$D/antes/andar_jogador.anim" ] || { echo "sem $D/antes/andar_jogador.anim"; exit 1; }
  devolver; echo "DESFEITO"; exit 0
fi
mkdir -p "$D/antes"
if [ ! -f "$D/antes/andar_jogador.anim" ]; then cp "$A" "$A.meta" "$D/antes/"; echo "cópia de antes: $D/antes/andar_jogador.anim(.meta)"
else echo "antes/ já tem a cópia ORIGINAL (não sobrescrevo)"; fi
out=$(bash rs.sh t17_andar_avatar_real.cs 300); echo "$out" | tail -5
cat "$D/gerador9.txt" 2>/dev/null
[ -d "$TMP" ] && echo "AVISO: sobrou $TMP (apague com AssetDatabase.DeleteAsset)"
if ! grep -q "^T17_GERADOR=OK" "$D/gerador9.txt" 2>/dev/null; then
  echo "GERADOR NÃO DEU OK — conferindo se o .anim mudou"
  if cmp -s "$D/antes/andar_jogador.anim" "$A"; then conferir; echo "nada aplicado (andar_jogador.anim igual ao antes)"; exit 5
  else echo "o .anim mudou — devolvendo o de antes"; devolver; exit 5; fi
fi
if ! conferir; then echo "ERRO CS — devolvendo o .anim de antes"; devolver; exit 6; fi
git -C .. status --short PipaVerse-Unity63/ProjectSettings
echo "APLICADO t17 rodada9 $(date +%H:%M): andar_jogador.anim regerado no avatar real. Prova (Play da cidade): bash $D/prova.sh"
