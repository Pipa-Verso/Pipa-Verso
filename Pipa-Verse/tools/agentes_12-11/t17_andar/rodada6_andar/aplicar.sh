#!/bin/bash
# t17 rodada6 — APLICAR no Unity o andar NOVO do jogador (2,6 m/s). SÓ DEPOIS DO "APROVADO" DO EDUARDO e do exportar_andar.py
# (Blender) ter gerado export/genies_andar_jogador.fbx. Só o coordenador roda, COM a trava do Unity (.trava_unity + fila).
# Uso: bash aplicar.sh (de qualquer pasta).   Desfazer: bash aplicar.sh desfazer
# Mexe em:
#   + Assets/PipaVerse/Animacoes/Genies/genies_andar_jogador.fbx            (novo)
#   + Assets/PipaVerse/Resources/AnimacoesJogadorGenies/andar_jogador.anim   (novo, via ue/rs/t17_andar_importar.cs)
#   ~ Assets/PipaVerse/Scripts/Jogador.cs   (aplicar_cs.py: o jogador toca "andar_jogador" a speed/2,6; edição mínima)
# NÃO mexe no andar.anim antigo (é o dos moradores).
set -u
cd "D:/Pipa Verse/Pipa-Verse/tools" || exit 1
D=agentes_12-11/t17_andar/rodada6_andar
A=../PipaVerse-Unity63/Assets/PipaVerse
FBX=$A/Animacoes/Genies/genies_andar_jogador.fbx
ANIM=$A/Resources/AnimacoesJogadorGenies/andar_jogador.anim
CS=$A/Scripts/Jogador.cs
L="$LOCALAPPDATA/Unity/Editor/Editor.log"
r=$(bash rs.sh so_play.cs 50); echo "$r" | grep -o 'play=[A-Za-z]* compilando=[A-Za-z]*'
[[ "$r" == *"play=False compilando=False"* ]] || { echo "NAO: editor em Play/compilando — nada feito"; exit 1; }
esperar() { for i in $(seq 1 45); do s=$(bash rs.sh so_play.cs 50 | grep -o 'compilando=[A-Za-z]*'); [[ "$s" == "compilando=False" ]] && [ $i -gt 1 ] && return 0; sleep 4; done; return 1; }
compilar() {   # Refresh + espera + conta error CS desde n0
  n0=$(wc -l < "$L"); bash rs.sh estado.cs 120 | grep -o 'play=[A-Za-z]* compilando=[A-Za-z]*'; esperar || echo "AVISO: compilação demorou"
  ERR=$(tail -n +$n0 "$L" | grep "error CS" | sort -u); echo "erros CS: $(echo -n "$ERR" | grep -c 'error CS')"; [ -z "$ERR" ] || { echo "$ERR" | head -10; return 1; }
}
if [ "${1:-}" = "desfazer" ]; then
  [ -f "$D/antes/Jogador.cs" ] || { echo "sem antes/Jogador.cs"; exit 1; }
  cp "$D/antes/Jogador.cs" "$CS"
  rm -f "$FBX" "$FBX.meta" "$ANIM" "$ANIM.meta"
  compilar; git -C .. status --short PipaVerse-Unity63/ProjectSettings; echo "DESFEITO"; exit 0
fi
[ -f "$D/export/genies_andar_jogador.fbx" ] || { echo "falta $D/export/genies_andar_jogador.fbx (rodar exportar_andar.py no Blender depois do aprovado)"; exit 1; }
python "$D/aplicar_cs.py" testar || { echo "Jogador.cs mudou: texto não bate — merge manual, nada feito"; exit 3; }
mkdir -p "$D/antes"; cp "$CS" "$D/antes/Jogador.cs"            # cópia do antes (agora, para desfazer exatamente o que estava)
mkdir -p agentes_12-11/travas; mkdir agentes_12-11/travas/Jogador.cs 2>/dev/null || { echo "trava do Jogador.cs ocupada (agentes_12-11/travas/Jogador.cs) — nada feito"; exit 4; }
trap 'rmdir agentes_12-11/travas/Jogador.cs 2>/dev/null' EXIT
# 1) FBX + .anim (sem mexer em .cs ainda)
cp "$D/export/genies_andar_jogador.fbx" "$FBX"; cmp -s "$D/export/genies_andar_jogador.fbx" "$FBX" && echo "ok FBX copiado" || { echo "FALHOU cópia FBX"; exit 1; }
cp "$D/t17_andar_importar.cs" ue/rs/t17_andar_importar.cs
bash rs.sh t17_andar_importar.cs 300; cat "$D/unity_importar.txt" 2>/dev/null; echo
grep -q "IMPORTADO.*humanMotion=True.*loop=True" "$D/unity_importar.txt" 2>/dev/null || { echo "importação falhou — desfazendo FBX/anim"; rm -f "$FBX" "$FBX.meta" "$ANIM" "$ANIM.meta"; bash rs.sh estado.cs 120 >/dev/null; exit 5; }
# 2) Jogador.cs (edição mínima) + compilar; quebrou = desfaz na hora
python "$D/aplicar_cs.py" || exit 6
if ! compilar; then
  echo "ERRO DE COMPILAÇÃO — devolvendo o Jogador.cs de antes"; cp "$D/antes/Jogador.cs" "$CS"; compilar; exit 7
fi
git -C .. status --short PipaVerse-Unity63/ProjectSettings
echo "APLICADO: andar_jogador.anim + Jogador.cs (0 error CS). Prova no Play: andar 2,6 m/s, pé parado no apoio (rodada5/prova.sh mede)."
